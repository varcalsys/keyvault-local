using Azure;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using KeyVaultLocal.Application;
using KeyVaultLocal.Domain;

namespace KeyVaultLocal.Infrastructure.Azure;

public sealed class AzureSecretVaultClient : ISecretVaultClient
{
    private readonly Func<VaultConnection, SecretClient> clientFactory;

    public AzureSecretVaultClient() : this(CreateClient) { }

    public AzureSecretVaultClient(Func<VaultConnection, SecretClient> clientFactory)
    {
        this.clientFactory = clientFactory;
    }

    public async Task DeleteAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default)
    {
        try
        {
            await clientFactory(connection).StartDeleteSecretAsync(name, cancellationToken);
        }
        catch (Exception exception) when (CanTranslate(exception))
        {
            throw Translate(exception);
        }
    }

    public async Task ValidateAccessAsync(VaultConnection connection, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var enumerator = CreateClient(connection)
                .GetPropertiesOfSecretsAsync(cancellationToken)
                .GetAsyncEnumerator(cancellationToken);
            await enumerator.MoveNextAsync();
        }
        catch (Exception exception) when (CanTranslate(exception))
        {
            throw Translate(exception);
        }
    }

    public async Task<IReadOnlyList<SecretSummary>> ListAsync(VaultConnection connection, CancellationToken cancellationToken = default)
    {
        try
        {
            var secrets = new List<SecretSummary>();
            await foreach (var properties in CreateClient(connection).GetPropertiesOfSecretsAsync(cancellationToken))
            {
                secrets.Add(ToSummary(properties));
            }

            return secrets.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception exception) when (CanTranslate(exception))
        {
            throw Translate(exception);
        }
    }

    public async Task<RevealedSecret> RevealAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default)
    {
        try
        {
            var secret = (await CreateClient(connection).GetSecretAsync(name, cancellationToken: cancellationToken)).Value;
            return new RevealedSecret(
                secret.Name,
                secret.Value,
                secret.Properties.Version ?? string.Empty,
                secret.Properties.ContentType,
                secret.Properties.UpdatedOn);
        }
        catch (Exception exception) when (CanTranslate(exception))
        {
            throw Translate(exception);
        }
    }

    public async Task<SecretSummary> SetAsync(
        VaultConnection connection,
        string name,
        string value,
        string? contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var secret = new KeyVaultSecret(name, value);
            secret.Properties.ContentType = contentType;
            var response = await CreateClient(connection).SetSecretAsync(secret, cancellationToken);
            return ToSummary(response.Value.Properties);
        }
        catch (Exception exception) when (CanTranslate(exception))
        {
            throw Translate(exception);
        }
    }

    private static SecretClient CreateClient(VaultConnection connection)
    {
        var credential = new ClientSecretCredential(
            connection.Profile.TenantId,
            connection.Profile.ClientId,
            connection.ClientSecret,
            new ClientSecretCredentialOptions { Diagnostics = { IsLoggingContentEnabled = false } });

        return new SecretClient(
            connection.Profile.VaultUri,
            credential,
            new SecretClientOptions { Diagnostics = { IsLoggingContentEnabled = false } });
    }

    private static SecretSummary ToSummary(SecretProperties properties) => new(
        properties.Name,
        properties.Enabled != false,
        properties.ContentType,
        properties.UpdatedOn,
        properties.ExpiresOn);

    private static bool CanTranslate(Exception exception) => exception is AuthenticationFailedException or RequestFailedException;

    private static KeyVaultOperationException Translate(Exception exception) => exception switch
    {
        AuthenticationFailedException => new KeyVaultOperationException(
            "As credenciais não foram aceitas pelo Microsoft Entra ID. Confira Tenant ID, Client ID e Client Secret.", exception),
        RequestFailedException { Status: 403 } => new KeyVaultOperationException(
            "O service principal autenticou, mas não possui permissão suficiente sobre os Secrets deste vault.", exception),
        RequestFailedException { Status: 404 } => new KeyVaultOperationException(
            "O Key Vault ou o Secret não foi encontrado. Confira a URL e o nome informado.", exception),
        RequestFailedException { Status: 429 } => new KeyVaultOperationException(
            "O Azure Key Vault limitou temporariamente as requisições. Aguarde alguns segundos e tente novamente.", exception),
        RequestFailedException { Status: 0 } => new KeyVaultOperationException(
            "Não foi possível alcançar o Key Vault. Verifique rede, DNS, firewall e private endpoint.", exception),
        RequestFailedException requestFailed => new KeyVaultOperationException(
            $"O Azure Key Vault recusou a operação (HTTP {requestFailed.Status}).", exception),
        _ => new KeyVaultOperationException("Não foi possível concluir a operação no Azure Key Vault.", exception)
    };
}
