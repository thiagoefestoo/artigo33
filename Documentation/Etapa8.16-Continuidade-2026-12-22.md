# Continuidade — Etapa 8.16 — 22/12/2026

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
