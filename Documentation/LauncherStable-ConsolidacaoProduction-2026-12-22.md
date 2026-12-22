# Launcher Stable e build Production — consolidacao 22/12/2026

## Estado verificado

- HEAD local/remoto: `941d5c4`; Render health retorna `ok`; Neon Production foi reconfirmado por `npm.cmd run neon:check`: 16 migrations aplicadas, zero pendentes.
- O ambiente de distribuicao Stable continua sem uma raiz HTTPS recuperavel. `Launcher/App/origin.txt` esta vazio e a historia Git tem apenas essa entrada vazia. A origem de QA e local/temporaria e nao deve ser reaproveitada.
- `Launcher/App/public.pem` e um arquivo local preexistente, nao rastreado, com 55 bytes; o Publisher rejeita seu conteudo como chave publica. Foi preservado sem alteracao e nao foi incorporado ao Git. Nenhuma chave privada Stable correspondente foi encontrada no repositorio, User Secrets ou diretorios locais comuns de publicacao.
- `Launcher/Build-Stable.ps1` incorpora origem e chave publica no Launcher; `Launcher/App/Artigo33.Launcher.csproj` usa esses recursos embutidos. Nao substituir a chave confiada nem desabilitar verificacao RSA-PSS/SHA-256.
- O deploy manual do Render foi informado pelo proprietario. O health e a rota de Storage estao acessiveis; o SHA Live exato ainda requer confirmacao no Dashboard, pois `render.yaml` deixa `autoDeployTrigger: off` e o endpoint de health nao publica commit.

## Build direta local

- Criada a entrada `ARTIGO33 > Build > Production Windows x64 1.0.34` em `Assets/Artigo33/Editor/ProductionBuild.cs`. Ela exige a API configurada exatamente como `https://artigo33.onrender.com`, usa todas as cenas habilitadas, Windows x64, `FullScreenWindow`, resolucao nativa e nao inclui `BuildOptions.Development`.
- Saida prevista: `Builds/Production/UnityProduction-1.0.34/Artigo33.exe` (fora do Git). A build ainda nao foi executada nem validada.
- O processo Unity original esta ativo em Play Mode e sem janela de topo acessivel ao processo desta automacao (`CloseMainWindow` retornou false). Nenhuma segunda instancia do projeto foi aberta; nao encerrar o processo a forca. Fechar o Editor normalmente depois de salvar qualquer alteracao e entao executar o menu de build. A build local nao precisa de assinatura do Launcher, mas tambem nao pode atualizar/instalar pelo Launcher.

## Para liberar a distribuicao oficial

1. No cofre seguro do proprietario, localizar a chave RSA privada Stable usada para gerar a chave publica confiada pelo Launcher 1.1.2. Nao usar a chave QA nem o arquivo local invalido; nao enviar segredo por chat.
2. Informar ao Publisher, localmente, o caminho da chave privada e a senha pelo prompt seguro. Validar que a chave publica correspondente e byte a byte a publica confiada pelo Launcher existente.
3. Recuperar a raiz HTTPS permanente do armazenamento Stable independente do Render e configurar `Launcher/App/origin.txt` com essa raiz, barra final, sem credenciais. Verificar TLS e HTTP Range.
4. Depois da build 1.0.34, assinar e verificar manifesto, assinatura RSA-PSS/SHA-256 e todos os hashes. Somente entao publicar blobs/releases e atualizar atomicamente `stable/game.json`.

Nenhum artefato Stable foi publicado, nenhuma chave foi criada/substituida e nenhuma build Development/QA foi promovida.
