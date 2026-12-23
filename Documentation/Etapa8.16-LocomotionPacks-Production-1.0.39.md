# ARTIGO33 — Etapa 8.16 — locomotion packs e candidata Production 1.0.39

## Integracao

- Projeto original, Unity 6000.6.1f1. Foram auditados 14 FBXs no pacote normal e 21 no pacote de pistola. O modelo demonstrativo `X Bot.fbx` de cada pacote nao e referenciado pelos controllers.
- Os 13 clips normais e 20 clips de pistola foram configurados como Humanoid com Avatar por arquivo. Relatorio de importacao local: `Builds/StablePublish/remote-check/locomotion-import-check.txt`. Cada Avatar gerado foi valido/humanoide; todos os clips reportados como `isHumanMotion=true`. O Avatar alvo `ArmatureAvatar` tambem permaneceu valido.
- `A33Locomotion78` e `A33Locomotion78_SmartphoneTransformMaskTest` (o segundo e escolhido pelo `BodyAnimation.Bind`) mantiveram a estrutura de layers e os parametros de arma/mira/celular. A layer base agora tem locomocao 2D normal; estado equipado tem Blend Tree 2D separado e transicoes condicionadas por `IsEquipped`, com 0,22 s.
- Normal: idle, walking, running, strafes de caminhada e corrida; o clip antigo `Locomotion--Run_S` segue como ciclo para tras, pois o pack normal nao contem locomocao reversa. Pistola: idle, walk/run frontal e reverso, strafes e arcos diagonais.
- Clips de giro de 90/180, salto e ajoelhar foram importados/retargeteados, mas nao conectados a estados de gameplay: os sistemas atuais nao publicam gatilhos de giro/disparo ou postura ajoelhada para tais one-shots. Partidas/paradas dedicadas nao existem no conteudo fornecido; o blend para/do idle usa os ciclos existentes.

## Preservacao

- `PlayerController`, `CharacterController`, gravitacao, colisao, `WorldPresence`, protocolo multiplayer XYZ, Camera, `VehicleDriver`/`Driver.controller`, inventario, economia e persistencia nao foram modificados.
- Prefab visual segue na escala uniforme 0,9. Animator continua com `m_ApplyRootMotion: 0`. Motion Matching nao foi ativado ou reconectado. Smartphone, mira e camadas existentes foram preservados.
- Mudancas de locomocao vivem nos controllers compartilhados que `BodyAnimation` aplica tanto localmente quanto em avatares remotos.

## Validacao executada

- Unity batch import/configure: sucesso; controllers preservaram 3 layers e 5 layers respectivamente, adicionando os estados/trees sem remover layers. Normal tree: 8 children; pistol tree: 15.
- Unity Production Release Windows x64 1.0.39: compilada pelo `ProductionBuild.BuildWindowsX64`, 4 cenas oficiais, sem Development Build.
- Smoke test: executavel iniciou, permaneceu ativo 12 segundos, aceitou fechar a janela e saiu normalmente. Nenhum login realizado. Pesquisa nos arquivos de configuracao distribuidos nao encontrou localhost, marcador QA conhecido ou `Development Build`.
- Nao foi executada homologacao visual automatizada ou multiplayer por solicitacao do proprietario. A qualidade final de pose/ciclos e a integracao visual de mira/veiculos permanecem para teste manual; compilacao e smoke test nao comprovam qualidade visual.

## Distribuicao e estado

- Build: `Builds/Production/UnityProduction-1.0.39/Artigo33.exe`.
- Release 1.0.38 preservada para rollback. Launcher 1.1.3 e backend Render SHA `577df79` preservados. Neon e migrations nao foram tocados.
- GitHub Release `game-1.0.39` e catalogo Stable HTTPS publicados. Pages commit `f3329de`. O catalogo e manifesto versionado live foram validados com a chave publica do Launcher: RSA-PSS/SHA-256; 180 entradas, 175 blobs unicos, zero digest ausente/divergente. Download HTTPS amostrado correspondeu ao tamanho/hash assinado; HTTP Range retornou 206 e 65.536 bytes.
- Manifesto: `https://thiagoefestoo.github.io/artigo33-distribution/stable/game.json`; versao `1.0.39`. Release: `https://github.com/thiagoefestoo/artigo33-distribution/releases/tag/game-1.0.39`. Launcher continua 1.1.3. Rollback: Stable 1.0.38 continua disponivel.
- Nenhum teste de atualizacao incremental do Launcher foi executado nesta tarefa; validacao manual de pose, mira, veiculo e multiplayer tambem segue pendente. O smoke test cobre somente abertura/fechamento do executavel.
- Os FBXs vieram do projeto/pastas adicionados localmente pelo proprietario; nao havia arquivo de licenca junto aos dois diretorios. Os FBXs usados sao dependencias do projeto Unity. Nenhum FBX ou demo separado foi publicado como asset de GitHub Release.
