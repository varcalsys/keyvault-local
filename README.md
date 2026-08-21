# KeyVault Local

Cliente local para Windows que permite operar Secrets de Azure Key Vaults conhecidos usando `Tenant ID`, `Client ID`, `Client Secret` e a URL do vault.

## Escopo do MVP

- cadastrar e editar conexões de Key Vault;
- validar as credenciais antes de salvar;
- listar Secrets sem carregar seus valores;
- revelar um valor somente sob ação explícita;
- criar um Secret;
- atualizar um Secret por meio de uma nova versão;
- manter o Client Secret protegido entre execuções.

## Executar

```powershell
dotnet run --project .\src\KeyVaultLocal\KeyVaultLocal.csproj
```

A aplicação abre em `http://127.0.0.1:5187` e não escuta interfaces externas.

## Segurança local

Os cadastros ficam em `%LOCALAPPDATA%\Varcalsys\KeyVaultLocal\vaults.json`. O `Client Secret` é protegido pela DPAPI com escopo do usuário atual do Windows; URL, Tenant ID e Client ID permanecem legíveis. O arquivo não deve ser copiado como mecanismo de backup de credenciais, pois outro usuário não conseguirá descriptografá-lo.

Os valores dos Secrets do Azure não são persistidos localmente. Eles são buscados somente quando o usuário seleciona **Revelar** e são removidos da tela ao selecionar **Ocultar** ou sair da página.

## Permissões no Azure

O service principal precisa conseguir listar e obter Secrets para consulta e definir Secrets para criação de novas versões. Em Azure RBAC, isso normalmente significa uma atribuição compatível com `Key Vault Secrets Officer`; regras de firewall, DNS e private endpoint continuam sendo aplicadas pelo Azure Key Vault.
