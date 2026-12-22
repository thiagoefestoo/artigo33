# Launcher Stable 1.1.3 — publicação e validação

Data: 22/12/2026. Origem autorizada: `https://thiagoefestoo.github.io/artigo33-distribution/`.

## Resultado

- Stable GitHub Pages publicado no repositório dedicado `thiagoefestoo/artigo33-distribution`, commit `f5f9a88`. O repositório do código não foi alterado por esta publicação; nenhum código-fonte foi enviado ao repositório de distribuição.
- Catálogos HTTPS: `/stable/game.json` (Production 1.0.34) e `/stable/launcher.json` (Launcher 1.1.3). Manifestos versionados: `/stable/releases/game/1.0.34.json` e `/stable/releases/launcher/1.1.3.json`.
- Assets imutáveis em GitHub Releases: `game-1.0.34` (176 blobs SHA-256 únicos para 181 caminhos) e `launcher-1.1.3` (executável e instalador). O manifesto assinado inclui a base de assets de cada release.
- Catálogos e manifestos versionados validaram com RSA-PSS/SHA-256 e a chave pública estável. O executável do Launcher incorporou a mesma chave e a origem Pages. Build Release do Launcher e Publisher: sucesso, zero erros e avisos.
- Installer Inno Setup 6.7.3 foi instalado com sucesso em diretório isolado e reporta versão `1.1.3.0`. Caminho: `Builds/StableTest/Launcher1.1.3/Artigo33.Launcher.exe`. Instalador gerado em `Launcher/out/stable-1.1.3/Artigo33-Setup-1.1.3-win-x64.exe`.
- HTTPS Pages e URL de download do instalador responderam 200. Requests de intervalo aos assets de Releases responderam 206. `AssetBaseUrl` restringe redirects HTTPS a `github.com` e `*.githubusercontent.com`, e o cliente valida tamanho e SHA-256 após baixar.
- A nova chave privada permanece no diretório local protegido `%LOCALAPPDATA%\Artigo33\Signing\Stable-Launcher-1.1.3`, fora do Git. A senha foi inserida somente nos prompts locais; nenhum valor foi salvo em documentação ou logs. A chave pública não é segredo e foi adicionada em `Launcher/App/public-stable-1.1.3.pem` para builds reproduzíveis. O arquivo preexistente não relacionado `Launcher/App/public.pem` foi preservado sem alterações.

## Auditoria do bloqueio e validação final

- O processo que disparava o bloqueio foi identificado como `Artigo33.exe` PID 44804, no caminho da build Production 1.0.34 original, sem janela principal (`MainWindowHandle=0`). O processo havia iniciado às 02:06; o `Player.log` terminava com limpeza/shutdown do Unity às 02:25. Foi enviado `taskkill` gracioso somente a esse PID identificado; o processo encerrou sem opção forçada. Não foi encerrado nenhum processo Unity Editor, Hub, Launcher ou auxiliar.
- A rotina existente `EnsureStopped` consulta o nome exato `Artigo33`, portanto não corresponde ao Launcher `Artigo33.Launcher`, ao `Unity.exe`, Unity Hub, Publisher, instalador ou nomes apenas semelhantes. O bloqueio era um processo residual real com nome/path do jogo, não falso positivo de Launcher ou Editor. Depois de removê-lo graciosamente, a instalação funcionou com o Unity Editor aberto; não houve mudança no código do Launcher e não é necessária a versão 1.1.4.
- A primeira tentativa isolada também expôs uma quebra de linha CR/LF na configuração temporária `folder.txt` criada para o teste, gerando um caminho inválido. O arquivo de teste foi regravado sem quebra de linha e o Launcher foi reiniciado. Não é defeito do valor produzido pelo seletor normal da interface.
- Instalação pela ação **Instalar** concluída em `Builds/StableTest/Games`: 182 arquivos (181 do jogo e manifesto assinado), 141.726.881 bytes; tela mostrou `Versão instalada 1.0.34` e `Pronto para jogar`. Os 181 caminhos do pacote foram comparados por tamanho e SHA-256 com zero divergências.
- A ação **Jogar** verificou os arquivos e abriu `Builds/StableTest/Games/game/1.0.34/Artigo33.exe`. O processo foi confirmado ativo. Unity Editor também permanecia aberto; instalação/jogo não foram bloqueados por ele. Nenhuma credencial foi inserida e não houve login automático.
- Catalog game/launcher e manifests versionados foram verificados novamente. Requests HTTP Range para blob de jogo e instalador retornaram 206, uma byte. Manifesto com assinatura adulterada foi rejeitado. Não foi simulado corte de uma transferência completa seguido de retomada.

Não foi encontrado certificado Authenticode de código. O instalador não tem assinatura Authenticode; a verificação criptográfica do catálogo de distribuição continua ativa e é independente dessa assinatura.

## Estado preservado

Sem mudanças em Unity/Production 1.0.34, Neon, Render, bancos, contas, personagens, migrations, Motion Matching, ou Launcher 1.1.2. A build existente foi empacotada sem recompilação. Nenhuma chave privada, credencial, backup ou arquivo de build foi adicionada ao Git. A etapa 8.15 e a etapa 9 não foram iniciadas.

## Estado para teste manual

O jogo iniciado pelo Launcher e a janela do Launcher permanecem abertos. A LoginScene está disponível para autenticação manual. Não foi autenticado nem alterado qualquer dado de conta/personagem. A verificação de retomada após interrupção de download e o teste de atualização sobre uma versão anterior permanecem pendentes; a instalação limpa 1.0.34, a verificação de hash e a inicialização pelo Launcher foram efetivamente executadas.
