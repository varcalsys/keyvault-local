using System.Security.Cryptography;
using System.Text;
using KeyVaultLocal.Application;

namespace KeyVaultLocal.Infrastructure.Security;

public sealed class DpapiCredentialProtector : ICredentialProtector
{
    private static readonly byte[] Entropy = SHA256.HashData(Encoding.UTF8.GetBytes("Varcalsys.KeyVaultLocal.ClientSecret.v1"));

    public string Protect(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var bytes = Encoding.UTF8.GetBytes(value);
        try
        {
            return Convert.ToBase64String(ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public string Unprotect(string protectedValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedValue);
        try
        {
            var protectedBytes = Convert.FromBase64String(protectedValue);
            var clearBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            try
            {
                return Encoding.UTF8.GetString(clearBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(clearBytes);
            }
        }
        catch (CryptographicException exception)
        {
            throw new KeyVaultOperationException("Não foi possível abrir a credencial protegida. Use o mesmo usuário do Windows que criou o cadastro.", exception);
        }
        catch (FormatException exception)
        {
            throw new KeyVaultOperationException("O cadastro contém uma credencial protegida inválida.", exception);
        }
    }
}
