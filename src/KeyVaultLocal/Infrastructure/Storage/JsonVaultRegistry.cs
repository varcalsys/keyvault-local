using System.Text.Json;
using KeyVaultLocal.Application;
using KeyVaultLocal.Domain;
using KeyVaultLocal.Infrastructure.Security;

namespace KeyVaultLocal.Infrastructure.Storage;

public sealed class JsonVaultRegistry(IAppDataPathProvider pathProvider, ICredentialProtector credentialProtector) : IVaultRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<IReadOnlyList<VaultProfile>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            return (await LoadAsync(cancellationToken)).Select(ToProfile).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        finally { gate.Release(); }
    }

    public async Task<VaultProfile?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var record = (await LoadAsync(cancellationToken)).SingleOrDefault(x => x.Id == id);
            return record is null ? null : ToProfile(record);
        }
        finally { gate.Release(); }
    }

    public async Task<VaultConnection?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var record = (await LoadAsync(cancellationToken)).SingleOrDefault(x => x.Id == id);
            return record is null ? null : new VaultConnection(ToProfile(record), credentialProtector.Unprotect(record.ProtectedClientSecret));
        }
        finally { gate.Release(); }
    }

    public async Task<VaultProfile> SaveAsync(VaultConnection connection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var records = await LoadAsync(cancellationToken);
            var record = new StoredVault(
                connection.Profile.Id,
                connection.Profile.Name,
                connection.Profile.VaultUri.AbsoluteUri,
                connection.Profile.TenantId,
                connection.Profile.ClientId,
                credentialProtector.Protect(connection.ClientSecret),
                connection.Profile.CreatedAt,
                connection.Profile.UpdatedAt);

            var index = records.FindIndex(x => x.Id == connection.Profile.Id);
            if (index >= 0) records[index] = record; else records.Add(record);

            await PersistAsync(records, cancellationToken);
            return ToProfile(record);
        }
        finally { gate.Release(); }
    }

    private async Task<List<StoredVault>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(pathProvider.VaultRegistryPath)) return [];
        await using var stream = File.OpenRead(pathProvider.VaultRegistryPath);
        return await JsonSerializer.DeserializeAsync<List<StoredVault>>(stream, JsonOptions, cancellationToken) ?? [];
    }

    private async Task PersistAsync(List<StoredVault> records, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(pathProvider.VaultRegistryPath)
            ?? throw new InvalidOperationException("O caminho do cadastro local é inválido.");
        Directory.CreateDirectory(directory);
        var temporaryPath = pathProvider.VaultRegistryPath + ".tmp";
        await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
        {
            await JsonSerializer.SerializeAsync(stream, records, JsonOptions, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        File.Move(temporaryPath, pathProvider.VaultRegistryPath, true);
    }

    private static VaultProfile ToProfile(StoredVault record) => new(
        record.Id, record.Name, new Uri(record.VaultUrl, UriKind.Absolute), record.TenantId, record.ClientId, record.CreatedAt, record.UpdatedAt);

    private sealed record StoredVault(
        Guid Id, string Name, string VaultUrl, string TenantId, string ClientId, string ProtectedClientSecret, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
}
