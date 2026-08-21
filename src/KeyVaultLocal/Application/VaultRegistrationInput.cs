using System.ComponentModel.DataAnnotations;

namespace KeyVaultLocal.Application;

public sealed class VaultRegistrationInput
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe um nome para identificar o vault.")]
    [StringLength(80, ErrorMessage = "Use no máximo 80 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a URL do Key Vault.")]
    [Url(ErrorMessage = "Informe uma URL HTTPS válida.")]
    public string VaultUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o Tenant ID.")]
    public string TenantId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o Client ID.")]
    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;
}

public sealed class SecretRegistrationInput
{
    [Required(ErrorMessage = "Informe o nome do Secret.")]
    [RegularExpression("^[0-9A-Za-z-]{1,127}$", ErrorMessage = "Use de 1 a 127 letras, números ou hífens.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o valor do Secret.")]
    public string Value { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Use no máximo 255 caracteres.")]
    public string? ContentType { get; set; }
}
