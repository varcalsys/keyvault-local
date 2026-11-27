using KeyVaultLocal.Application;
using KeyVaultLocal.Domain;

namespace KeyVaultLocal.Tests;

public sealed class KeyVaultWorkspaceTests
{
    [Fact]
    public async Task SaveVaultAsync_RequiresClientSecretForNewRegistration()
    {
        var workspace = new KeyVaultWorkspace(new InMemoryVaultRegistry(), new RecordingSecretVaultClient());
        var input = ValidInput();
        input.ClientSecret = string.Empty;

        var exception = await Assert.ThrowsAsync<KeyVaultOperationException>(() => workspace.SaveVaultAsync(input));

        Assert.Equal("Informe o Client Secret no primeiro cadastro.", exception.Message);
    }

    [Fact]
    public async Task SaveVaultAsync_ValidatesAccessBeforePersisting()
    {
        var sequence = new List<string>();
        var workspace = new KeyVaultWorkspace(new InMemoryVaultRegistry(sequence), new RecordingSecretVaultClient(sequence));

        var saved = await workspace.SaveVaultAsync(ValidInput());

        Assert.Equal(["validate", "save"], sequence);
        Assert.Equal("Meu vault", saved.Name);
        Assert.Equal("https://example.vault.azure.net/", saved.VaultUri.AbsoluteUri);
    }

    [Fact]
    public async Task SaveVaultAsync_KeepsExistingSecretWhenEditLeavesItBlank()
    {
        var registry = new InMemoryVaultRegistry();
        var existing = CreateConnection("segredo-existente");
        await registry.SaveAsync(existing);
        var client = new RecordingSecretVaultClient();
        var workspace = new KeyVaultWorkspace(registry, client);
        var input = ValidInput();
        input.Id = existing.Profile.Id;
        input.ClientSecret = string.Empty;

        await workspace.SaveVaultAsync(input);

        Assert.Equal("segredo-existente", client.LastValidatedConnection?.ClientSecret);
    }

    private static VaultRegistrationInput ValidInput() => new()
    {
        Name = " Meu vault ",
        VaultUrl = "https://example.vault.azure.net/secrets",
        TenantId = " tenant ",
        ClientId = " client ",
        ClientSecret = "secret"
    };

    private static VaultConnection CreateConnection(string secret)
    {
        var now = DateTimeOffset.UtcNow;
        return new VaultConnection(new VaultProfile(Guid.NewGuid(), "Original", new Uri("https://original.vault.azure.net/"), "tenant", "client", now, now), secret);
    }

    private sealed class InMemoryVaultRegistry(List<string>? sequence = null) : IVaultRegistry
    {
        private readonly Dictionary<Guid, VaultConnection> connections = [];
        public Task<IReadOnlyList<VaultProfile>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<VaultProfile>>(connections.Values.Select(x => x.Profile).ToArray());
        public Task<VaultProfile?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(connections.GetValueOrDefault(id)?.Profile);
        public Task<VaultConnection?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(connections.GetValueOrDefault(id));
        public Task<VaultProfile> SaveAsync(VaultConnection connection, CancellationToken cancellationToken = default) { sequence?.Add("save"); connections[connection.Profile.Id] = connection; return Task.FromResult(connection.Profile); }
    }

    private sealed class RecordingSecretVaultClient(List<string>? sequence = null) : ISecretVaultClient
    {
        public Task DeleteAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public VaultConnection? LastValidatedConnection { get; private set; }
        public Task ValidateAccessAsync(VaultConnection connection, CancellationToken cancellationToken = default) { sequence?.Add("validate"); LastValidatedConnection = connection; return Task.CompletedTask; }
        public Task<IReadOnlyList<SecretSummary>> ListAsync(VaultConnection connection, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SecretSummary>>([]);
        public Task<RevealedSecret> RevealAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SecretSummary> SetAsync(VaultConnection connection, string name, string value, string? contentType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
