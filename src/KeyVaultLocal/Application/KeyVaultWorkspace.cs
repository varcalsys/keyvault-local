using KeyVaultLocal.Domain;

namespace KeyVaultLocal.Application;

public sealed class KeyVaultWorkspace(
    IVaultRegistry vaultRegistry,
    ISecretVaultClient secretVaultClient,
    TimeProvider timeProvider)
{
    public KeyVaultWorkspace(IVaultRegistry vaultRegistry, ISecretVaultClient secretVaultClient)
        : this(vaultRegistry, secretVaultClient, TimeProvider.System)
    {
    }

    public Task<IReadOnlyList<VaultProfile>> GetVaultsAsync(CancellationToken cancellationToken = default) =>
        vaultRegistry.GetAllAsync(cancellationToken);

    public Task<VaultProfile?> GetVaultAsync(Guid id, CancellationToken cancellationToken = default) =>
        vaultRegistry.GetAsync(id, cancellationToken);

    public async Task<VaultProfile> SaveVaultAsync(VaultRegistrationInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var existingConnection = input.Id.HasValue
            ? await vaultRegistry.GetConnectionAsync(input.Id.Value, cancellationToken)
            : null;

        if (input.Id.HasValue && existingConnection is null)
        {
            throw new KeyVaultOperationException("O cadastro do Key Vault não foi encontrado.");
        }

        var clientSecret = string.IsNullOrWhiteSpace(input.ClientSecret)
            ? existingConnection?.ClientSecret
            : input.ClientSecret;

        if (string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new KeyVaultOperationException("Informe o Client Secret no primeiro cadastro.");
        }

        var now = timeProvider.GetUtcNow();
        var profile = new VaultProfile(
            input.Id ?? Guid.NewGuid(),
            input.Name.Trim(),
            ParseVaultUri(input.VaultUrl),
            input.TenantId.Trim(),
            input.ClientId.Trim(),
            existingConnection?.Profile.CreatedAt ?? now,
            now);
        var connection = new VaultConnection(profile, clientSecret);

        await secretVaultClient.ValidateAccessAsync(connection, cancellationToken);
        return await vaultRegistry.SaveAsync(connection, cancellationToken);
    }

    public async Task<IReadOnlyList<SecretSummary>> GetSecretsAsync(Guid vaultId, CancellationToken cancellationToken = default)
    {
        var connection = await GetRequiredConnectionAsync(vaultId, cancellationToken);
        return await secretVaultClient.ListAsync(connection, cancellationToken);
    }

    public async Task<RevealedSecret> RevealSecretAsync(Guid vaultId, string name, CancellationToken cancellationToken = default)
    {
        var connection = await GetRequiredConnectionAsync(vaultId, cancellationToken);
        return await secretVaultClient.RevealAsync(connection, name, cancellationToken);
    }

    public async Task<SecretSummary> SetSecretAsync(Guid vaultId, SecretRegistrationInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var connection = await GetRequiredConnectionAsync(vaultId, cancellationToken);
        return await secretVaultClient.SetAsync(
            connection,
            input.Name.Trim(),
            input.Value,
            string.IsNullOrWhiteSpace(input.ContentType) ? null : input.ContentType.Trim(),
            cancellationToken);
    }

    public async Task DeleteSecretAsync(Guid vaultId, string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 127 || name.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
        {
            throw new KeyVaultOperationException("Informe um nome de Secret válido, com até 127 letras, números ou hífens.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await GetRequiredConnectionAsync(vaultId, cancellationToken);
        await secretVaultClient.DeleteAsync(connection, name, cancellationToken);
    }

    private async Task<VaultConnection> GetRequiredConnectionAsync(Guid id, CancellationToken cancellationToken) =>
        await vaultRegistry.GetConnectionAsync(id, cancellationToken)
        ?? throw new KeyVaultOperationException("O cadastro do Key Vault não foi encontrado.");

    private static Uri ParseVaultUri(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new KeyVaultOperationException("A URL do Key Vault deve ser uma URL HTTPS válida.");
        }

        return new UriBuilder(uri) { Path = string.Empty, Query = string.Empty, Fragment = string.Empty }.Uri;
    }
}
