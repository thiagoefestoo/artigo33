# ARTIGO33 — refinamento audiovisual dos disparos — Production 1.0.42

Base homologada: Production 1.0.41. Data: 23/12/2026.

- Recoil dos braços: multiplicador 4,2 → 5,46, exatamente +30%.
- Tremor de câmera: 65 ms preservados; amplitude +40% (translação lateral máx. 4,9 mm; pitch 0,308°; roll 0,112°). Offset ocorre somente no render e a transformação é restaurada em `endCameraRendering`.
- Muzzle flash +20%: burst externo 0,36 (era 0,30), núcleo 0,18 (era 0,15); a luz original de range 2,4 é preservada.
- O tórax acompanha o envelope já sincronizado do recoil, com até 1,4° de rotação aditiva; `SavePose/Restore` remove a alteração a cada ciclo, evitando acumulação. Aplica-se local/remoto pelo `ShoulderPose` existente.
- Sem alterações em dano, precisão, cadência, trajetória, física, combate, mira-base, locomoção, escala 0,9, veículos, economia, backend ou protocolo. Sem Motion Matching.

## Build

Unity 6000.6.1f1, Windows x64 Release, quatro cenas oficiais, 141.911.034 bytes. `ProductionBuild` valida que `BuildOptions.Development` não está presente. Smoke test abriu, ficou ativo por 12 s e encerrou normalmente (exit code 0). Testes visuais e multiplayer automatizados foram dispensados pelo proprietário e permanecem para homologação manual.

Rollback: Production 1.0.41. Nenhuma migration ou alteração a Render/Neon/dados persistentes.

## Distribuição

Aguardando assinatura RSA-PSS/SHA-256 local protegida, upload do GitHub Release e atualização do catálogo Stable do Launcher 1.1.3. Não marcar como publicada até a verificação pública terminar.
## Publicação Stable concluída

Release `game-1.0.42`; catálogo Stable público do Launcher 1.1.3 atualizado. Manifesto validado RSA-PSS/SHA-256. 180 caminhos, 175 assets únicos; todos presentes, com tamanho/digest correspondentes. Download do executável e SHA-256 conferidos; Range 206/65.536 bytes. Pages commit `1b4a205`. Release 1.0.41 preservada para rollback.