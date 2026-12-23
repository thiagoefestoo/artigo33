# ARTIGO33 â€” Efeitos visuais de disparo â€” Production 1.0.41

Data: 23/12/2026

## AlteraÃ§Ãµes

- `PistolView` conserva o controller e clip Fire originais, aumenta moderadamente a luz muzzle (range 2,0 â†’ 2,4) e emite um flash curto em duas camadas. A configuraÃ§Ã£o de arma remota usa o mesmo clip/flash apÃ³s shot confirmado.
- `ArmRecoilPass` aumenta somente o impulso visual reversÃ­vel de 3,9 para 4,2; o mecanismo original de restauraÃ§Ã£o de pose permanece.
- `PlayerCameraController` aplica uma oscilaÃ§Ã£o muito breve (65 ms, atÃ© 3,5 mm/0,22Â°) apenas no callback de render. A transformaÃ§Ã£o Ã© restaurada em `endCameraRendering`; trajetÃ³ria, mira e fÃ­sica nÃ£o consomem o offset.
- Nenhuma alteraÃ§Ã£o em dano, precisÃ£o, cadÃªncia, trajetÃ³ria, fÃ­sica, regra de combate, veÃ­culos, escala 0,9, economia, backend ou schema. Motion Matching nÃ£o foi introduzido.

## Build e verificaÃ§Ã£o

Unity 6000.6.1f1; Windows x64 Release; 4 cenas oficiais; 141.911.032 bytes. O mÃ©todo `ProductionBuild` falha se incluir `BuildOptions.Development`. Smoke test iniciou o exe, manteve o processo por 12 s e fechou normalmente (exit 0). NÃ£o foram executados testes visuais nem multiplayer automatizados, dispensados pelo proprietÃ¡rio; homologaÃ§Ã£o desses efeitos serÃ¡ manual.

Artefato: `Builds/Production/UnityProduction-1.0.41/Artigo33.exe`. Release 1.0.40 preservada para rollback.

## DistribuiÃ§Ã£o pendente

O catÃ¡logo exige empacotamento e assinatura local RSA-PSS/SHA-256, upload dos assets em `game-1.0.41`, publicaÃ§Ã£o do catÃ¡logo Stable no GitHub Pages e validaÃ§Ãµes pÃºblicas. NÃ£o considerar publicado atÃ© esses passos passarem.

Launcher 1.1.3. Backend informado como Render `577df79`; Neon e dados persistentes sem alteraÃ§Ã£o. Nenhuma migration executada.