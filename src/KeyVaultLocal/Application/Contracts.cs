using KeyVaultLocal.Domain;

namespace KeyVaultLocal.Application;

public interface IVaultRegistry
{
    Task<IReadOnlyList<VaultProfile>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<VaultProfile?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VaultConnection?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VaultProfile> SaveAsync(VaultConnection connection, CancellationToken cancellationToken = default);
}

public interface ISecretVaultClient
{
    Task DeleteAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default);
    Task ValidateAccessAsync(VaultConnection connection, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SecretSummary>> ListAsync(VaultConnection connection, CancellationToken cancellationToken = default);
    Task<RevealedSecret> RevealAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default);
    Task<SecretSummary> SetAsync(VaultConnection connection, string name, string value, string? contentType, CancellationToken cancellationToken = default);
}

public sealed class KeyVaultOperationException(string message, Exception? innerException = null)
    : Exception(message, innerException);
