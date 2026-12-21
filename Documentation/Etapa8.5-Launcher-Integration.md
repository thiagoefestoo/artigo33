# Artigo33 - Etapa 8.5: integracao local do Launcher Stable

## Escopo e isolamento

A build de validacao e Development, compilada no clone isolado `Builds/LauncherStable/Test/UnityProject` e publicada pelo Publisher somente no catalogo HTTPS de loopback. O Unity seleciona `Artigo33ApiDevelopment` em Development; o recurso aponta para `http://127.0.0.1:3000`. O backend local de teste usa PostgreSQL embarcado em `127.0.0.1:55433`. Nao incorporar credenciais no cliente. Builds/Etapa8/Unity e o projeto principal nao foram sobrescritos.

## Resultado observado em 2026-12-20

- Build Unity local: `Builds/LauncherStable/Test/UnityLocal/Artigo33.exe`, versao do catalogo 1.0.6.
- Launcher de teste: `Builds/LauncherStable/Test/LauncherLocal/Artigo33.Launcher.exe`; versao atualizada pelo fluxo assinado para 1.1.2.
- O health do Launcher consultou o backend local real. Download, integridade, instalacao e inicio pelo botao Jogar foram observados; cliente chegou a login, personagem e WorldScene.
- Duas contas de teste foram autenticadas/criadas e chegaram a WorldScene no banco isolado. Um observador WebSocket viu o personagem do cliente 2. A primeira instancia nao permaneceu conectada ao backend; movimento sincronizado entre clientes Unity, reconexao do jogo e persistencia apos reconexao seguem sem aprovacao.
- As duas builds Development registraram `NullReferenceException` em `PhoneInventoryTest.Start()` (linha 249) e aviso de vetor nulo em `MeasureDisplay()` (linha 407). Nenhum componente de gameplay foi alterado.
- Rollback de inicializacao do jogo nao foi exercitado nesta etapa. Testes de assinatura, download incremental, reparacao, retomada e rollback do Launcher da etapa 8.4 continuam sendo evidencia separada.

## Execucao manual local

1. Execute `Builds/LauncherStable/Test/Iniciar-Ambiente-Integrado.ps1` no Windows PowerShell. O script reusa servicos saudaveis e inicia somente o backend local se a porta estiver livre.
2. No Launcher, selecione `Instalar/Verificar atualizacao` e depois `Jogar`. O perfil fica em `Builds/LauncherStable/Test/profile`.
3. Para o segundo cliente, execute `Builds/LauncherStable/Test/UnityLocalPlayer2/Artigo33Player2.exe`. Use as credenciais de teste locais guardadas em `%TEMP%\Artigo33LauncherTestSecrets`; esses arquivos contem senhas e nao devem ser compartilhados.
4. Confirme que ambas as janelas mantem conexao local e que os snapshots `/world` incluem os dois IDs enquanto um jogador se movimenta. Se a conexao da primeira instancia cair, capture `Player.log` e o log local do backend antes de encerrar.
5. Execute `Builds/LauncherStable/Test/Encerrar-Launcher-Teste.ps1` ao finalizar. Ele encerra apenas executaveis de teste por caminho e processos iniciados/registrados pelos scripts; remove o certificado temporario pelo thumbprint exato nos stores CurrentUser Root/My.

## Pendencias antes de distribuicao oficial

Repetir a validacao Unity multiplayer depois de investigar a primeira conexao e a excecao `PhoneInventoryTest`; comprovar movimento, desconexao e reconexao; testar rollback da inicializacao com versao descartavel; validar Docker; preparar instalador Windows; escolher hospedagem HTTPS oficial e configurar chaves de producao. Uma credencial de conexao foi exposta numa saida de ferramenta anterior e deve ser rotacionada antes de publicacao. Nenhuma alteracao foi feita no Neon ou Render nesta etapa.
