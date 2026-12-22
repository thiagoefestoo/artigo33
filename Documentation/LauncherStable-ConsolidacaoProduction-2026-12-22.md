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

## Resultado da build local Production 1.0.34 (22/12/2026)

- O projeto original Unity 6000.6.1f1 executou `ProductionBuild.BuildWindowsX64`; o build terminou com sucesso, 5 cenas e 141,925,769 bytes, sem `BuildOptions.Development`. O primeiro scene habilitado e `LoginScene`.
- Para manter QA isolado, `Artigo33ApiDevelopment.asset` foi movido temporariamente para fora de `Resources` durante o BuildPipeline e restaurado ao terminar. A verificacao do pacote nao encontrou os endpoints QA/local conhecidos. O helper validou o recurso `Artigo33ApiProduction` exatamente como `https://artigo33.onrender.com`.
- Caminho: `Builds/Production/UnityProduction-1.0.34/Artigo33.exe`. SHA-256 do exe: `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`; `UnityPlayer.dll`: `2E66078BF2D21DEB55CA53B96144884FC98F209949C3F99C845F16EF05B42AD5`. `LOCAL-SHA256SUMS.txt` validou 181 arquivos de distribuicao. A pasta `DefaultCompany` gerada em runtime foi excluida do checksum local; nao deve ser enviada ao Publisher.
- O exe foi iniciado em primeiro plano, sem credenciais. A janela responde e sua area corresponde a 1920x1080, igual ao monitor; captura de tela nao foi possivel nesta sessao. Login, selecao de personagem e WorldScene ainda aguardam teste manual do proprietario.
- O build e direto/local, nao um release Stable publicado. Launcher continua 1.1.2; a assinatura Stable e a origem HTTPS oficial seguem bloqueadas pelos itens acima. Nenhum arquivo foi enviado ao armazenamento.
## Verificacao runtime e integridade (22/12/2026)

- O executavel Release foi iniciado diretamente. PID inicial `44804`, nome da janela `Artigo33`, sem Development Build. A geometria obtida por `GetWindowRect` foi 1920x1080, igual ao monitor primario. A primeira cena habilitada no build e LoginScene. Nenhuma autenticacao foi enviada.
- O Editor original foi iniciado pelo script de ambiente Production. O `Editor.log` confirma carregamento de `Assets/Artigo33/Scenes/LoginScene.unity` e endpoint `https://artigo33.onrender.com`; nao houve login automatico. O processo/game continua aberto para o proprietario.
- A primeira compilacao incluiu o asset Development, embora nao fosse selecionado; a compilacao final retirou-o temporariamente de `Resources`. A verificacao final nao encontrou `http://127.0.0.1:3000` nem `qa-urban-profile` nos arquivos entregaveis. O asset original foi restaurado no projeto.
- Hashes: 181 arquivos de distribuicao rechecados, todos validos. Exe `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`; UnityPlayer `2E66078BF2D21DEB55CA53B96144884FC98F209949C3F99C845F16EF05B42AD5`. Lista local: `Builds/Production/UnityProduction-1.0.34/LOCAL-SHA256SUMS.txt`. Dados/logs gerados em runtime sob `DefaultCompany` foram excluidos da lista e nao devem entrar em upload.
- Captura visual de tela nao foi obtida: PrintWindow nao captura o framebuffer D3D12 neste desktop isolado. Logo, fullscreen foi validado por dimensoes da janela e nao por evidencia de imagem; revisao visual, autenticacao, selecao de personagem e carregamento da cidade aguardam o teste manual do proprietario.
### Estrategia de troca da chave se a chave Stable original for irrecuperavel

- Primeiro, tentar recuperar do cofre/backup do responsavel a chave privada RSA-PSS criptografada que corresponda exatamente a chave publica confiada pelo Launcher 1.1.2. A chave deve permanecer fora do Git e ser usada pelo prompt seguro do Publisher.
- Se confirmada a perda, nao ha rotacao invisivel compativel com o Launcher 1.1.2: produzir nova chave em ambiente local protegido, configurar nova origem HTTPS oficial e embutir a nova chave publica em uma versao superior do Launcher (no minimo 1.1.3). Assinar o instalador com certificado Authenticode valido quando disponivel e distribuir esse bootstrap por canal HTTPS previamente confiavel. Usuarios com 1.1.2 precisarao instalar manualmente esse Launcher atualizado; o manifesto assinado pela nova chave sera entao validado pelo novo binario.
- Preservar os blobs/manifestos antigos para rollback e deixar a verificacao RSA-PSS ativa em todas as versoes. Nao iniciar essa rotacao antes de o proprietario definir/recuperar a origem e autorizar a mudanca de chave.
## Aprovacao manual do proprietario — Production 1.0.34

- Em 22/12/2026, o proprietario informou teste manual satisfatorio com o executavel `Builds/Production/UnityProduction-1.0.34/Artigo33.exe`, incluindo smartphone e uso de ESC para sair.
- Registro de aprovacao limitado ao funcionamento observado e relatado. Nao equivale a homologacao individual de autenticacao, selecao/carregamento do personagem, multiplayer, lojas, drops, negociacao, armazenamento, persistencia ou outros fluxos que nao foram especificados como testados.
- O health publico do Render continua `ok`; o build foi criado contra o recurso de API Production e abre LoginScene sem login automatico. O Player.log disponivel nao preserva a mensagem de conexao anterior nem um diagnostico UUID, entao a causa dessa mensagem nao pode ser determinada retrospectivamente. Nenhuma senha foi utilizada pelo agente.
- Neon segue 16/16 migrations. Render Live confirmado pelo proprietario em `941d5c4`. Launcher Stable nao publicado por falta da origem HTTPS e da chave de assinatura confiada.
- Etapa 8.15 consta apenas como proposta/titulo `Auditoria e integracao economica`; nao existe escopo detalhado no roadmap consultado. Nao inventar escopo nem iniciar a etapa sem definicao/aprovacao do proprietario.
## Continuidade e sincronizacao apos aprovacao (22/12/2026)

- `main` local e GitHub foram sincronizados em `3b1cafd` por fast-forward. Os tres commits locais apos `941d5c4` contem preparacao de build Unity, configuracao `1.0.34` e documentacao; nao alteram backend. Render permanece no backend confirmado Live `941d5c4`; health permanece `ok`. Neon confirmado em 16/16.
- O arquivo de build continua preservado em `Builds/Production/UnityProduction-1.0.34/`. As alteracoes locais preexistentes dos materiais `CityAccent` e `UrbanConcrete`, `Assets/Artigo33/Tests/Authentication.meta` e `Launcher/App/public.pem` permanecem fora do commit, sem modificacao pelo agente.
- A distribuicao Stable ainda nao esta ligada a `main`: origem HTTPS oficial vazia, Publisher sem chave publica valida e nenhum Launcher oficial instalado/localizado. O Launcher 1.1.2 disponivel no repositorio e do ambiente local de teste. Nao e possivel afirmar perda definitiva sem consultar cofres/backup externo do proprietario.
- Etapa 8.15 aparece apenas como proposta `Auditoria e integracao economica`, sem escopo detalhado. Solicitar definicao antes de iniciar; nenhuma implementacao foi iniciada.