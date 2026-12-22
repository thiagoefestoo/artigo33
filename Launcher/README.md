# Artigo33 • Windows x64 • stable

O instalador é por usuário e cria atalhos na área de trabalho e no menu Iniciar. Inclui o runtime do .NET 10 para Windows x64. O jogador precisa de uma versão do Windows compatível com esse runtime e com a build do Unity, conexão HTTPS e espaço local. A instalação do jogo começa ao abrir o launcher. O login permanece no jogo. O único acesso à API do multiplayer pelo launcher é o GET público de saúde.

## Ambiente de publicação

Use uma máquina ou agente Windows com SDK .NET 10 compatível, PowerShell e Inno Setup 6.3 ou posterior com o idioma português do Brasil. Disponibilize ISCC.exe no PATH ou passe `-Compiler`. Execute os comandos abaixo em `Launcher`. As variáveis representam valores fornecidos pelo ambiente de publicação.

1. Reserve uma origem HTTPS permanente para arquivos públicos. Defina `$Origin` como a URL da pasta raiz com barra final, sem o segmento stable, credenciais, parâmetros ou redirecionamentos. Mantenha essa URL e a chave pública entre versões.
2. Gere uma vez o par RSA em um diretório protegido do ambiente de assinatura, fora do repositório, dos artefatos e do conteúdo público. Guarde cópia de recuperação da chave privada criptografada e da senha em locais separados. Distribua apenas a chave pública para a compilação. Não envie o diretório de chaves ao host.
3. Defina `$Site` como a raiz persistente do catálogo de distribuição e `$GameBuild` como a pasta exclusiva de uma build Windows de produção. Restaure o catálogo completo da última publicação antes de empacotar em um agente novo. Use um único publicador por vez. O catálogo, a chave e as builds precisam existir em armazenamento durável da organização.

```powershell
dotnet run --project Publisher -c Release -- keygen $KeyDirectory
$PublicKey = Join-Path $KeyDirectory 'public.pem'
$PrivateKey = Join-Path $KeyDirectory 'private.pem'
```

For GitHub Releases assets, sign the release manifest with the immutable asset base URL as the final argument. For example, the Production 1.0.34 game assets are addressed under `https://github.com/thiagoefestoo/artigo33-distribution/releases/download/game-1.0.34/`. The catalog and signed manifests stay on GitHub Pages; upload every hash-named blob from `stable/blobs` to that tagged release before publishing the updated Pages branch. The Launcher follows only HTTPS redirects to `github.com` and `*.githubusercontent.com`, then verifies the signed SHA-256 and size. Do not publish Pages' mutable channel index until every referenced release asset is available.

## Compilação e assinatura

Aumente a versão X.Y.Z no projeto WPF ao lançar o launcher. O script incorpora somente a chave pública validada e a URL HTTPS. Os arquivos de configuração padrão do repositório permitem compilar o código sem habilitar uma distribuição real.

```powershell
.\Build-Stable.ps1 -Origin $Origin -PublicKey $PublicKey
```

Para produção, assine o launcher e o instalador com Authenticode. Passe também `-SigningThumbprint $Thumbprint -TimestampUrl $TimestampUrl` com um certificado acessível ao SignTool no ambiente de assinatura e um serviço HTTPS de carimbo de tempo. Sem esses parâmetros o instalador fica sem assinatura Authenticode. A assinatura dos manifestos é independente e obrigatória.

A saída local em `out/stable-X.Y.Z` contém o instalador e a pasta `windows` com o launcher autônomo. Use sempre o mesmo AppId do Inno Setup. Nunca altere os arquivos assinados depois de gerar seus manifestos.

## Catálogo permanente

```powershell
$LauncherVersion = ([xml](Get-Content -Raw App/Artigo33.Launcher.csproj)).Project.PropertyGroup.Version
$LauncherBuild = Join-Path $PWD "out/stable-$LauncherVersion/windows"
dotnet run --project Publisher -c Release -- pack launcher $LauncherVersion $LauncherBuild $Site $PrivateKey
dotnet run --project Publisher -c Release -- pack game $GameVersion $GameBuild $Site $PrivateKey
```

For a GitHub Release, append its asset base URL to `pack`; the URL is part of the RSA-signed manifest:

```powershell
dotnet run --project Publisher -c Release -- pack game 1.0.34 $GameBuild $Site $PrivateKey 'https://github.com/thiagoefestoo/artigo33-distribution/releases/download/game-1.0.34/'
```

Empacote apenas o produto alterado. A build do jogo deve conter Artigo33.exe, UnityPlayer.dll e Artigo33_Data. Revise o conteúdo antes do envio. Não inclua configurações de desenvolvimento, chaves ou dados pessoais. O empacotador assina com RSA-PSS e SHA-256, exige versões crescentes por produto e conserva as versões anteriores. Para republicar código antigo corrija a versão e gere um novo pacote.

O script e o empacotador geram arquivos locais. O envio exige autorização separada. Configure leitura pública anônima e escrita restrita ao ambiente de publicação. A ordem de envio é a seguinte.

1. Envie os novos objetos de `stable/blobs/<SHA256>` sem transformação ou compressão HTTP. Habilite Range em bytes, Content-Length e cache imutável. Preserve os hashes em maiúsculas.
2. Guarde `stable/releases/<game|launcher>/X.Y.Z.json` e os instaladores versionados como objetos imutáveis. Bloqueie sobrescrita desses objetos no armazenamento. Preserve blobs antigos para reparo.
3. Só após disponibilizar os arquivos, troque atomicamente cada índice público `stable/game.json` e `stable/launcher.json`, com cache revalidado. Distribua o instalador inicial por uma página HTTPS confiável. Nunca envie arquivos privados, pastas de trabalho ou credenciais.

## Recuperação e limites

- O supervisor instalado valida a versão baixada e inicia a interface atualizada sem substituição manual. A janela precisa renderizar em até 60 segundos. Uma falha de inicialização ou saída com erro nos primeiros 20 segundos aciona o retorno à cópia anterior ou à base do instalador. Mudanças no próprio supervisor ou na chave de confiança exigem novo instalador.
- O jogo é ativado após validar os arquivos. Na primeira abertura de uma atualização, erros de integridade, de criação do processo ou encerramento com erro nos primeiros 15 segundos restauram a versão anterior após validação. Essa janela não detecta falhas tardias nem confirma o login. Versões rejeitadas ficam suspensas até uma versão superior.
- A configuração existente em `%LOCALAPPDATA%\Artigo33\Launcher\folder.txt` e a instalação em `<pasta escolhida>\game\X.Y.Z` são preservadas. Mudanças de pasta selecionam outra instalação. O desinstalador mantém os dados locais. Reserve espaço para as versões anterior e nova.
- A transferência é incremental por arquivo. O cache `.downloads` permite retomar fragmentos e validar o resultado completo. Caso o host ignore Range, o arquivo reinicia do zero. Cancelamentos e falhas antes da ativação preservam a versão instalada. A opção Reparar usa o manifesto local assinado. Arquivos desconhecidos e junções são recusados.

