using KeyVaultLocal.Infrastructure.Security;

namespace KeyVaultLocal.Tests;

public sealed class DpapiCredentialProtectorTests
{
    [Fact]
    public void Protect_RoundTripsForCurrentWindowsUserWithoutKeepingPlainText()
    {
        const string credential = "client-secret-de-teste";
        var protector = new DpapiCredentialProtector();

        var protectedCredential = protector.Protect(credential);
        var recoveredCredential = protector.Unprotect(protectedCredential);

        Assert.NotEqual(credential, protectedCredential);
        Assert.DoesNotContain(credential, protectedCredential, StringComparison.Ordinal);
        Assert.Equal(credential, recoveredCredential);
    }
}
