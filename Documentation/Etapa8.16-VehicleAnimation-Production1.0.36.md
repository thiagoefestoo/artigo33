# ARTIGO33 — Etapa 8.16: animações de veículo e candidata 1.0.36

## Animações e handoff

- Os clips originais `Assets/Artigo33/Vehicles/Entering Car.anim` e `Exiting Car.anim`, seus FBX de origem e os estados correspondentes em `Driver.controller` continuam no projeto. Não houve substituição nem remoção deles na integração MxM.
- `VehicleDriver.Begin` suspende e limpa o bridge MxM antes de desabilitar movimento e trocar o controller visual para o controller de motorista. O fluxo chama `Animator.Play("Entering Car")`, transita para `Driving`, chama `CrossFadeInFixedTime("Exiting Car")` na saída e, em `Release`, restaura o controller de locomoção, faz `Rebind` e reativa `BodyAnimation`; o bridge volta ao fluxo normal de apresentação.
- A telemetria pareada já existente em `Etapa8.16-2026-12-22/Evidence/mxm-arms-qa-client-b-telemetry.txt` registra reserva aceita, `seated=True`, `driving=True`, `exit-requested=True`, `released=True` e `mxm-resumed=True`. Isso cobre a sequência real de gameplay em QA; os logs não capturam frames nem o nome do clip por frame, portanto não são evidência de qualidade perceptual dos movimentos.
- O prefab `A33CharacterVisual` tem `A33ManualArmPose` com todos os seis vetores (ombros, braços e antebraços esquerdo/direito) em `(0,0,0)`. O componente não altera as poses-base quando os offsets são zero.

## Build

- A ação de build Release do Unity Editor concluiu Production 1.0.36 para Windows x64 com quatro cenas oficiais, sem `Development Build`; tamanho total informado pelo Build Report: 206.988.393 bytes.
- SHA-256 de `Artigo33.exe`: `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`.
- A build permanece candidata local. A versão estável pública não foi alterada.

## Portões de publicação

- `/health` do Render respondeu `ok`, mas não fornece SHA da revisão. `render.yaml` mantém `autoDeployTrigger: off`; a revisão Live não pôde ser confirmada pelo endpoint. O cliente v2 não deve ser promovido antes de confirmar no Dashboard que o backend compatível está Live.
- Stable público ainda anuncia o jogo 1.0.34 e Launcher 1.1.3. Não foram atualizados GitHub Releases ou GitHub Pages.
- Retomada de download interrompido e atualização incremental ainda não foram testadas nesta execução. Nenhum resultado é declarado para esses critérios.
- Nenhuma migration ou alteração no Neon, contas, personagens ou saldos foi executada.
