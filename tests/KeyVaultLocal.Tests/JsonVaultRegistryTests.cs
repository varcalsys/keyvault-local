using KeyVaultLocal.Domain;
using KeyVaultLocal.Infrastructure.Security;
using KeyVaultLocal.Infrastructure.Storage;

namespace KeyVaultLocal.Tests;

public sealed class JsonVaultRegistryTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "KeyVaultLocal.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SaveAsync_ProtectsClientSecretBeforePersisting()
    {
        var paths = new TestPathProvider(Path.Combine(directory, "vaults.json"));
        var registry = new JsonVaultRegistry(paths, new TestCredentialProtector());

        await registry.SaveAsync(CreateConnection("segredo-muito-sensivel"));

        var json = await File.ReadAllTextAsync(paths.VaultRegistryPath);
        Assert.DoesNotContain("segredo-muito-sensivel", json, StringComparison.Ordinal);
        Assert.Contains("PROTECTED:", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConnectionAsync_RecoversCredentialAcrossInstances()
    {
        var paths = new TestPathProvider(Path.Combine(directory, "vaults.json"));
        var protector = new TestCredentialProtector();
        var connection = CreateConnection("credencial-original");
        await new JsonVaultRegistry(paths, protector).SaveAsync(connection);

        var recovered = await new JsonVaultRegistry(paths, protector).GetConnectionAsync(connection.Profile.Id);

        Assert.NotNull(recovered);
        Assert.Equal("credencial-original", recovered.ClientSecret);
        Assert.Equal(connection.Profile, recovered.Profile);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsProfilesOrderedByName()
    {
        var registry = new JsonVaultRegistry(new TestPathProvider(Path.Combine(directory, "vaults.json")), new TestCredentialProtector());
        await registry.SaveAsync(CreateConnection("secret-b", "Zulu"));
        await registry.SaveAsync(CreateConnection("secret-a", "Alpha"));

        var profiles = await registry.GetAllAsync();

        Assert.Equal(["Alpha", "Zulu"], profiles.Select(x => x.Name));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    private static VaultConnection CreateConnection(string clientSecret, string name = "Produção")
    {
        var now = DateTimeOffset.Parse("2026-08-21T12:00:00Z");
        return new VaultConnection(
            new VaultProfile(Guid.NewGuid(), name, new Uri("https://vault-example.vault.azure.net/"), "tenant-id", "client-id", now, now),
            clientSecret);
    }

    private sealed class TestPathProvider(string path) : IAppDataPathProvider
    {
        public string VaultRegistryPath { get; } = path;
    }

    private sealed class TestCredentialProtector : ICredentialProtector
    {
        public string Protect(string value) => $"PROTECTED:{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value))}";
        public string Unprotect(string value) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(value["PROTECTED:".Length..]));
    }
}
