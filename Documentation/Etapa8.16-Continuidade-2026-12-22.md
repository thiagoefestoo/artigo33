# Continuidade — Etapa 8.16 — 22/12/2026

## Revisão de encerramento solicitada pelo proprietário

- O proprietário confirmou visualmente nas duas janelas QA que o avatar remoto não flutua em repouso. Isso homologa somente o estado parado observado; não homologa trajetórias verticais, veículos ou reconexão.
- Na revisão atual, `npm test` concluiu 47 casos: 46 aprovados, zero falhas e um ignorado (o worker requer PostgreSQL nativo com conexões simultâneas). `npm run build` e `npm run schema:validate` também passaram. Os testes automatizados v1/v2 de protocolo e Y permanecem aprovados conforme a seção abaixo.
- Não foi possível executar nesta sessão os trajetos Unity solicitados de movimento recíproco, altura dinâmica em mapa de teste, entrada/condução/saída de veículo ou reconexão. Também não foi observado em runtime o banner de recebimento PIX. Esses gates permanecem pendentes; a homologação repousada não substitui esses casos.
- O teste manual de retomada de download interrompido e atualização incremental do Launcher não foi executado. O Launcher 1.1.3 continua sendo a versão Stable conhecida; o catálogo não foi alterado.
- O executável QA local 1.0.35 existia e foi iniciado (PID 31748); o backend QA respondeu `health: ok`. A janela observada estava na LoginScene, e não havia evidência de dois clientes QA simultaneamente no mundo. O processo não foi encerrado.
- Não foi criada build Production, não houve push, deploy Render, publicação Stable ou migration. O health check público conhecido é `ok`, mas não identifica o SHA Live; portanto não se confirma o deploy do backend v2.
- A publicação fica bloqueada até os gates críticos de runtime serem executados e o backend compatível confirmado no Render. Production 1.0.34, Launcher 1.1.3, Neon e os artefatos de rollback permanecem preservados.

## Estado

- Ponto de partida: checkpoint `bf7685a`; etapa em QA, sem release/deploy.
- Causa P0: `/world` anterior omitia Y, remotos recebiam Y=1 fixo e a predição do CharacterController descartava o deslocamento vertical. Também corrigida a saída de veículo para XYZ.
- Implementação: protocolo v2 com compatibilidade v1 explícita, validação de input, snapshots XYZ/interpolação, reconexão transitória XYZ e pose de veículos XYZ. Código em `WorldPresence`, `PlayerController`, `VehicleController.Network`, `Backend/src/world.ts` e `Backend/src/vehicles.ts`.
- Motion Matching continua experimental e desligado por padrão. `TrajectoryMaker` e `MotionMatchingComponent` são desligados quando a configuração/dataset é incompleta; Animator original é fallback.

## Evidência e QA

- Build QA Development 1.0.35: `Builds/LocalQA/UnityQA-1.0.35-WorldVertical/Artigo33.exe`; SHA-256 `61695BA6E3D61056DB5F10A955B41F680E78F85626FFC909D4E7A93ECB20DF9E`.
- Backend QA local `127.0.0.1:3000`, PostgreSQL local `127.0.0.1:55433`. Clientes ativos PID 44452 (`Vert1`) e PID 1956 (`Vert2`), ambos autenticados, em WorldScene, fullscreen; alternar com Alt+Tab.
- Capturas locais ignoradas pelo Git: `Backend/.local/vertical-evidence/runtime-client-a-distinct.png`, `runtime-client-b-distinct.png` e `runtime-after-flat-movement.png`. A e B exibem o outro avatar e nametag. Logs temporários: `Backend/.local/vertical-after-A.log`, `vertical-after-B.log`. Amostras planas: raiz/cápsula/snapshot remoto 0,080 m; delta Y 0,000 m. Não provam subida/queda.
- Automação: última `npm test`: 46 pass, 0 fail, 1 skipped (worker multi-connection). Execução nativa descartável anterior: 47 pass, 0 fail, 0 skipped. `npm run build` e `npm run schema:validate` passaram. O teste v2 também cobre rejeição de null/não numérico, protocolo divergente e valor fora do limite.
- Restauração: backup de leitura criado `Backend/.local/production-backups/artigo33-production-20261222-131452.dump`, SHA-256 `D1DBE458D62D952DD0362EF7A4A7DD0AEBEAD2F6E0765758C7961661354EC8E6`, 232 entradas; restore isolado confirmou 16 migrations e 34 tabelas, banco descartável removido.
- Medição dos ossos dos pés é média dos foot-bones, não gap da sola; observou 0,171–0,172 m. Critério provisório ≤0,15 m deve ser recalibrado. Sem offsets aplicados.

## Pendências de homologação

- Proprietário deve testar movimentação recíproca com WASD, trajetos com diferença vertical disponível, saída/entrada de veículo e reconexão. O cenário atual é plano e o gameplay não tem salto controlável.
- Validar interpolação com Y dinâmico, pés em contato usando geometria de sola e matriz cliente/backend antigo/novo.
- A captura noturna anterior não é evidência de pós-correção; capturas atuais são diurnas. Não mudou iluminação.
- Resposta pública de `/health` Production foi `ok`, sem SHA. O deploy econômico Render permanece não confirmado; nada foi publicado.
- Nenhuma alteração em Neon/Render, contas, saldos, Production, migrations, Launcher, Stable ou distribuição. Production 1.0.34 e Launcher 1.1.3 intactos.

## Próxima ação permitida

Concluir os casos manuais citados usando as duas janelas que seguem abertas. Não iniciar Etapa 9 e não publicar a build/backend até homologação e autorização do proprietário. Depois, revisar os resultados e a compatibilidade de versões antes de preparar qualquer release.
