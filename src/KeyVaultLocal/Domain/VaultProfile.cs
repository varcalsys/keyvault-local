namespace KeyVaultLocal.Domain;

public sealed record VaultProfile(
    Guid Id,
    string Name,
    Uri VaultUri,
    string TenantId,
    string ClientId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record VaultConnection(VaultProfile Profile, string ClientSecret);

public sealed record SecretSummary(
    string Name,
    bool Enabled,
    string? ContentType,
    DateTimeOffset? UpdatedOn,
    DateTimeOffset? ExpiresOn);

public sealed record RevealedSecret(
    string Name,
    string Value,
    string Version,
    string? ContentType,
    DateTimeOffset? UpdatedOn);
