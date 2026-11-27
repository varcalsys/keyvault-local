# KeyVault Local

Cliente local para Windows que permite operar Secrets de Azure Key Vaults conhecidos usando `Tenant ID`, `Client ID`, `Client Secret` e a URL do vault.

## Escopo do MVP

- cadastrar e editar conexões de Key Vault;
- validar as credenciais antes de salvar;
- listar Secrets sem carregar seus valores;
- revelar um valor somente sob ação explícita;
- criar um Secret;
- atualizar um Secret por meio de uma nova versão;
- excluir um Secret do Azure após confirmar seu nome;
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

O service principal precisa conseguir listar e obter Secrets para consulta, definir Secrets para criação de novas versões e excluir Secrets (`secrets/delete`) para exclusão. Em Azure RBAC, isso normalmente significa uma atribuição compatível com `Key Vault Secrets Officer`; regras de firewall, DNS e private endpoint continuam sendo aplicadas pelo Azure Key Vault.

## Excluir um Secret

Abra o vault, selecione **Excluir** na linha do Secret e digite seu nome exato antes de **Confirmar exclusão**. **Cancelar exclusão** fecha a confirmação sem enviar uma operação ao Azure. A exclusão afeta todas as versões do Secret; o aplicativo não executa expurgo. A recuperação e o prazo de retenção seguem a política de exclusão temporária do Azure Key Vault e devem ser administrados no Azure. A conexão local permanece cadastrada.

## Verificação local

```powershell
dotnet test .\KeyVaultLocal.sln
```

Os testes de exclusão usam dados e clientes sintéticos, sem excluir Secrets reais no Azure.
