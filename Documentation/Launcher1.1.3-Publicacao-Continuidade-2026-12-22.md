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

## Validação final pendente

O Launcher abre e consulta o backend Production (`Servidor online`). A pasta de instalação de teste isolada é `Builds/StableTest/Games`. O Launcher informa **“Feche o Artigo33 antes de continuar.”** porque existe um processo `Artigo33.exe` Production ativo, iniciado antes do teste e não encerrado pelo agente. Para não interromper a sessão do proprietário, instalação/atualização automatizada e inicialização pelo Launcher não foram concluídas. O proprietário precisa fechar esse jogo e então clicar **Instalar** na janela aberta do Launcher 1.1.3; após isso, validar **Jogar** e a atualização. Não há alegação de fluxo integral aprovado enquanto esse passo não for executado.

Não foi encontrado certificado Authenticode de código. O instalador não tem assinatura Authenticode; a verificação criptográfica do catálogo de distribuição continua ativa e é independente dessa assinatura.

## Estado preservado

Sem mudanças em Unity/Production 1.0.34, Neon, Render, bancos, contas, personagens, migrations, Motion Matching, ou Launcher 1.1.2. A build existente foi empacotada sem recompilação. Nenhuma chave privada, credencial, backup ou arquivo de build foi adicionada ao Git. A etapa 8.15 e a etapa 9 não foram iniciadas.

## Próximo passo manual

1. Fechar o jogo Production já aberto.
2. Na janela `Artigo33` do Launcher 1.1.3, pressionar **Instalar** e aguardar a verificação SHA-256 e o download.
3. Pressionar **Jogar** e confirmar manualmente login/personagem. Isso não substitui a validação dos demais fluxos do jogo.
