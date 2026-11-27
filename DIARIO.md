# Diário do KeyVaultLocal

## 2026-11-27 — Exclusão de Secret no Azure

Origem: solicitação do usuário, esclarecida como exclusão de Secret no Azure, sem excluir a conexão local. Responsável pelo aceite: usuário. Estado: pronta para validação; aceite humano pendente.

Baseline: branch `main`, HEAD `bced1899311f9e0fc49de6121e2688eb6ed2d291`, árvore inicialmente limpa. Fontes: `README.md`, `PRODUCT.md`, contratos de aplicação, adaptador Azure e página `VaultDetails.razor`. Coordenação conforme o perfil VSOS do workspace; PO refinou o objeto, Arquiteto definiu o contrato e QA planejou cenários independentes.

Escopo autorizado: implementar a ação localmente, atualizar documentação e verificar com dados sintéticos. Confirmação pelo nome exato, cancelamento sem chamada, exclusão de todas as versões conforme API Azure, sem purge, atualização da lista, ocultação de valores e bloqueio de operações concorrentes. Falhas devem preservar o item e apresentar mensagem acionável. A recuperação depende da política do Azure Key Vault.

Contrato consultado pelo Arquiteto: [SecretClient.StartDeleteSecretAsync](https://learn.microsoft.com/en-us/dotnet/api/azure.security.keyvault.secrets.secretclient.startdeletesecretasync?view=azure-dotnet). Exclusão exige permissão `secrets/delete`; o fluxo não aguarda operações de recuperação/purge.

Resultado: contratos, workspace, adaptador Azure e tela receberam exclusão com confirmação pelo nome exato, cancelamento, bloqueio de operações concorrentes e remoção apenas do alvo após sucesso. README atualizado. Testes de componente usam bUnit 2.15.2; testes do adaptador usam cliente sintético. Revisão técnica do Arquiteto aprovada sem impedimentos; QA independente aprovado no recorte local sintético.

Verificação do Desenvolvedor: `dotnet test KeyVaultLocal.sln --no-restore --disable-build-servers`, 24 aprovados, nenhuma falha ou teste ignorado. QA: `dotnet test tests/KeyVaultLocal.Tests/KeyVaultLocal.Tests.csproj --no-restore --no-build --verbosity minimal`, 24 aprovados, nenhuma falha ou teste ignorado, 522 ms. SDK 11.0.100, alvo net10.0-windows. Execução QA fora do sandbox após bloqueio de registry/runner; tentativas sem contagem não foram usadas como evidência. `git diff --check` limpo.

Conteúdo revisado: README, contratos, workspace, `VaultDetails.razor`, adaptador Azure, CSS, projeto de testes, double existente e `SecretDeletionTests.cs`. Hashes SHA-256 de referência: tela `96F35B8F06F8299FA0319EED6FFF4FBC26A6A18AB18E23C432B3F37D6542042B`, adaptador `00340BE2B0246E578C008601A2E247A8DC3F07A8549781935D2E5F07B255DAC3`, testes novos `D9DA2D25B4C1EE91C3674D3F1287BE9BD8B67332960E13FAEF0AE76CBCC16A7D`. QA confirmou estabilidade dos nove arquivos técnicos/documentais antes/depois. Este diário foi fechado pelo coordenador após os pareceres.

Limites: sem operação Azure real, acesso a credenciais reais, alteração de registros locais reais, stage, commit, push, release ou publicação. Testes de componente não comprovam layout em navegador real; cliente simulado não homologa autenticação, permissões ou exclusão remota. Próxima ação: reiniciar a aplicação local com a alteração e validar a interface; qualquer exclusão real exige seleção e confirmação explícita do usuário no vault desejado.
