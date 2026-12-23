# ARTIGO33 — Etapa 8.16 — publicação Production 1.0.36

**Data:** 23/12/2026
**Jogo:** Production 1.0.36 · **Launcher:** Stable 1.1.3
**Backend:** Render `artigo33-api`, SHA Live confirmado pelo proprietário: `577df79`

## Conteúdo e build

- Publicada a build Release cumulativa já compilada no Unity original. Não houve recompilação nesta publicação: quatro cenas oficiais, sem `Development Build`; 182 arquivos locais / 206.988.393 bytes.
- SHA-256 de `Artigo33.exe`: `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`.
- Inclui a integração visual MxM 2.3.2, controller e clips originais de entrada/saída de veículos e o handoff que suspende MxM durante o veículo e o reativa após sair. Os seis offsets do prefab `A33ManualArmPose` permanecem em zero.
- O Release Publisher excluiu `Artigo33_BackUpThisFolder_ButDontShipItWithYourGame/x86_64/lib_burst_generated.txt`. Os 181 caminhos assinados incluem 176 hashes únicos; todos correspondem aos assets imutáveis do Release. Rampas/scaffolds e scripts condicionados a Development não integram as quatro cenas Release.

## Publicação e validação

- GitHub Release público: `game-1.0.36`, assets enviados/verificados pelo `Publish-GitHubRelease.ps1`.
- Catálogo `stable/game.json` atualizado no GitHub Pages; `stable/launcher.json` permanece 1.1.3. Commit Pages: `d0dedc3`. Manifesto live e registro versionado validaram com a chave pública confiada pelo Launcher: RSA-PSS/SHA-256. SHA-256 do manifesto versionado live: `0C4D4C7C300D829493837C4B75BE376DC6CCBCCD174BEEA417DAD04948F6B1C1`.
- Os 176 hashes únicos do Release estão publicados, com tamanho correspondente a cada referência assinada. HTTPS Range respondeu `206` para `bytes 1048576-1049599/107424560` no asset `Artigo33_Data/data.unity3d`.
- Teste isolado com o código real `DistributionClient.Install`: atualizou uma instalação 1.0.34 para 1.0.36, reutilizou 174 arquivos por hash e baixou 7; um fragmento preexistente de 1 MiB foi retomado por Range, e os 181 arquivos finais passaram validação SHA-256. O teste usou diretório temporário local e não tocou instalações Production do proprietário.
- `/health` Render respondeu `ok`; o SHA Live `577df79` foi confirmado no Dashboard pelo proprietário. `render.yaml` não define pre-deploy de migrations. Nenhuma migration ou alteração no Neon/dados persistentes foi executada.

## Rollback coordenado

- Cliente anterior 1.0.34 e manifesto versionado continuam disponíveis em `game-1.0.34`; seus assets não foram sobrescritos. Launcher permanece 1.1.3.
- Backend Live exige protocolo `/world` v2. Se for necessário voltar o cliente para 1.0.34/v1, reverter também o backend para a revisão compatível anterior ao gate v2 (`e51b91e^`) e então restaurar `stable/game.json` para o manifesto assinado 1.0.34. Não fazer rollback isolado do cliente.
- Para retornar à 1.0.36, confirmar backend v2 Live, restaurar o manifesto assinado 1.0.36 e manter os assets imutáveis do Release.

## Limites da validação

- O teste de atualização invocou o mecanismo de instalação do Launcher com catálogo e assets reais, mas não substituiu a homologação visual manual do Launcher/game pelo proprietário.
- O ciclo QA previamente registrado executou entrada, condução e saída pelo `VehicleDriver`, viu `released=True` e `mxm-resumed=True`; a telemetria não guarda captura por frame dos clips. As animações originais e a troca de controller estão presentes no build.
