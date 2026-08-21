namespace KeyVaultLocal.Infrastructure.Storage;

public interface IAppDataPathProvider
{
    string VaultRegistryPath { get; }
}

public sealed class WindowsAppDataPathProvider : IAppDataPathProvider
{
    public string VaultRegistryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Varcalsys",
        "KeyVaultLocal",
        "vaults.json");
}
