# Continuidade — Etapa 8.16 — 22/12/2026

## Execução final solicitada — QA e gates restantes

- Relato do proprietário: marcou como concluídos os casos manuais anteriores de movimento recíproco, veículos, reconexão e observação dos avatares. Registro como homologação relatada pelo proprietário; não atribuo a esses casos novas métricas automatizadas ou instrumentadas. A correção visual de repouso também foi confirmada pelo proprietário.
- Para a rampa, foi recompilada somente a build Development QA 1.0.35. Adicionado `QaVerticalRampScaffold.cs`, executado apenas com `-a33-qa-vertical-ramp` em `DEVELOPMENT_BUILD`; ele cria uma rampa estática temporária de 2,4 m/8 m e plataforma em runtime. WorldScene oficial não foi editada. Build log local: `Backend/.local/qa-vertical-ramp-build.log`; o artefato `Artigo33_Data/Managed/Assembly-CSharp.dll` foi recompilado.
- Clientes atualmente preparados e mantidos abertos: PID 14628 (`Vert1`) e PID 30308 (`Vert2`), ambos na WorldScene, ligados ao backend QA local `127.0.0.1:3000`. Captura QA ignorada pelo Git: `Backend/.local/vertical-evidence/ramp-client-a-world.png` e `ramp-client-b-world.png`. A captura mostra os dois avatares e a geometria temporária laranja.
- O trajeto de subida/descida/aterrissagem não foi concluído por automação: inputs sintéticos não produziram deslocamento comprovável e logs instrumentados permaneceram em Y=0,080 m. A validação dinâmica da rampa depende agora de input físico do proprietário. O cenário fica aberto e pronto.
- Compatibilidade v1/v2: o teste automatizado `world protocol v2 synchronizes validated Y and remains compatible with v1 clients` passou na suíte (`npm test`: 46 aprovados, 0 falhas, 1 ignorado). Não foi executada matriz de dois executáveis antigos/novos simultaneamente.
- Notificação PIX: validada visualmente em runtime no cliente Vert2. Uma transferência QA de 1 centavo foi seguida por retorno de 1 centavo; saldos bancários antes/depois ficaram em 100.000 centavos para cada conta. Captura: `Backend/.local/vertical-evidence/pix-notification-recipient.png`. IDs QA: `eea39d22-a5b8-4f3f-9b6d-8fbcb42ee8d4` e `2e6ac0ec-2a84-4d60-b713-1b909560c3bf`. Nenhuma operação Production.
- Launcher: retomada após interrupção e atualização incremental não foram executadas. Stable ainda não tem 1.0.35; construir/publicar um candidato antes do gate dinâmico e da confirmação do backend quebraria a ordem de compatibilidade. Mantêm-se pendentes.
- Render `/health` foi consultado de novo e respondeu `ok`, sem SHA/version. Nenhum push, deploy, migration, build Production ou publicação Stable. Backup/restore previamente verificados permanecem sem alteração.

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

## Atualização — homologação do proprietário e candidata Production 1.0.35

- Relato do proprietário: homologou manualmente, nos dois clientes QA 1.0.35, subida, descida, plataforma, queda e aterrissagem, sem flutuação indevida. Também confirma que a notificação visual de recebimento PIX havia sido comprovada. Esses resultados são relatos manuais, distintos de medições instrumentadas.
- Logs instrumentados finais (`Backend/.local/vertical-evidence/final-client-a.log` e `final-client-b.log`, fora do Git) corroboram a trajetória de Vert2: Y local/servidor chegou a 2,56 m e o estado remoto observado por Vert1 também chegou a 2,56 m; depois ambos voltaram ao Y de repouso 0,08 m. Os logs não registram subida equivalente de Vert1; essa parte permanece sustentada pelo relato manual, não por instrumentação bidirecional.
- Matriz runtime mista executada contra o backend QA isolado em `127.0.0.1:3000`: QA 1.0.33 (cliente legado/protocolo v1) e QA Development 1.0.35 (cliente v2) autenticaram contas temporárias distintas, entraram na WorldScene ao mesmo tempo e cada captura mostrou o personagem/nome do outro e a interação contextual. Capturas locais ignoradas pelo Git: `Backend/.local/crossversion-world-45564.png` e `crossversion-world-44104.png`. Isso comprova coexistência e representação recíproca em runtime; não foi executado movimento vertical misto entre versões.
- Candidata Production 1.0.35 compilada no projeto Unity original: `Builds/Production/UnityProduction-1.0.35/Artigo33.exe`; Release, 5 cenas, 141.926.301 bytes. O método falharia se `BuildOptions.Development` estivesse ativo. Varredura da pasta gerada não encontrou localhost/endpoint QA, contas `artigo33.test` ou flag do scaffold QA. O scaffold é condicionado a `DEVELOPMENT_BUILD` e não integra Release. 1.0.34 foi preservada.
- Ainda não houve push/deploy/publicação. Render `/health` responde `ok`, mas não informa SHA Live. O backend v2 precisa estar confirmado em Production antes de publicar o cliente; nenhuma migration, alteração de Neon ou operação financeira Production ocorreu.
- Launcher 1.1.3 e Stable permanecem sem alteração. Retomada de download interrompido e atualização incremental não foram executadas numa distribuição candidata isolada; são gates pendentes. A candidata Unity não foi enviada ao GitHub Releases nem ao índice Stable.
- `ProductionBuild.cs` foi avançado para 1.0.35. A alteração automática de whitespace em `Artigo33ApiDevelopment.asset` durante o build foi revertida. `ProjectSettings.bundleVersion=1.0.35` corresponde à candidata local. Sem backend confirmado e sem os testes do Launcher, o release Production permanece bloqueado.
- Os dois clientes QA usados nesta matriz (PIDs locais 45564 e 44104) e o backend QA preexistente continuam ativos; nenhum dado Production foi acessado.

## Reincidência e candidata coordenada — 22/12/2026

- O último teste manual que reportou flutuação foi misto (QA 1.0.33/v1 + QA 1.0.35/v2). Causa: v1 não possui Y e emite o valor legado; isso causa representação vertical incorreta para estados remotos. A amostra v2 instrumentada anterior continuou mostrando Y local/servidor/remoto igual ao atravessar 0,08→2,56→0,08 m.
- Código alterado nesta rodada: backend `/world` rejeita cabeçalho ausente/v1 com close 4005; `WorldPresence` v2 exibe exigência de atualização e para a sessão se receber protocolo diferente; testes verificam os clientes antigos com e sem cabeçalho. Sem alterações no schema.
- `npm run build` e `npm run schema:validate` passaram. Teste atual em PostgreSQL nativo temporário isolado: 47 aprovados, 0 falhas, 0 ignorados; o banco efêmero foi removido. A checagem explícita abrange v2, v1 e ausência de cabeçalho.
- QA Development 1.0.35 main e Client B isolado por ProductName foram compilados. A tentativa de autenticação dupla atual não chegou a WorldScene por dificuldade de focar/automatizar as janelas; portanto o runtime bilateral atualizado permanece pendente, apesar da evidência XYZ v2 anterior. As janelas QA foram mantidas disponíveis.
- Candidate Production 1.0.35 recompilada em Release: 5 cenas, 141.927.311 bytes. Build Production 1.0.34 preservada. Nenhuma QA scaffold/conta/test configuration é incluída pela configuração Release; nenhum migration, alteração de dados Production ou publicação Stable feita.
- Corte v2-only requer backend primeiro e atualização do cliente imediatamente depois; cliente Production 1.0.34 não terá acesso a `/world` após o backend v2-only. A publicação do cliente espera SHA Live verificável. Render deploy manual está pendente; `/health` isolado não informa SHA. Launcher resume e atualização incremental seguem pendentes.
- Artefatos ignorados: `Backend/.local/vertical-protocol-native-final.log`, `Backend/.local/production-1035-rebuild-vertical-fix.log`, `Backend/.local/qa-client-b-build.log` e PNGs de conferência. Não versionar logs, capturas ou credenciais.
### Runtime QA pareado após a correção — 22/12/2026

- Foram encerradas as instâncias mistas anteriores. Iniciadas duas builds QA 1.0.35 v2 no backend `127.0.0.1:3000`: PID 37484 (`Vert1-776bcad3`) e PID 21692 (`Vert2-776bcad3`, ProductName QA isolado para separar sessão local). Ambos autenticaram, entraram na WorldScene e cada log instrumentado registrou Y local/servidor/remoto em 0,080 m em repouso; a captura `Backend/.local/v2-pair-a-runtime.png` mostra o outro avatar e scaffold. Processos permanecem abertos.
- Teclas sintéticas de movimento não deslocaram o avatar nesta rodada; não conto subida/queda dinâmica nova como testada. O trajeto v2 instrumentado anterior permanece evidência histórica, mas o proprietário revogou sua homologação e a repetição manual bilateral ainda é exigida. A atualização agora tem duas janelas v2 prontas para input físico.

### Integração experimental MxM 2.3.2 — 22/12/2026

- O proprietário suspendeu Production 1.0.35 e autorizou Motion Matching. MxM foi escolhido para QA no rig visual atual; o Animator ARTIGO33 permanece fallback/camada de upper body. PlayerController, CharacterController, WorldPresence e protocolo v2 seguem donos da física e do XYZ. Root motion e angular warp estão desligados.
- Unity 6000.6.1f1 compilou o projeto com correções locais de API no asset importado; QA Windows x64 1.0.36 A/B foi compilada. MxM Demo DB tem 195 clipes/65.897 poses e não foi reprocessado para o Avatar ARTIGO33. Sem avaliação runtime, qualidade visual e retarget continuam por homologar.
- Dois clientes QA 1.0.36 estão abertos, lado a lado, LoginScene, PIDs 42016/16820; backend local health `ok`. Não autenticados. Não alegar validação Motion Matching ou multiplayer. O proprietário precisa autenticar as contas QA manualmente e conduzir a revisão visual; depois fornecer resultado/erros observados.
- Nenhuma mudança Production, Render, Neon, migrations, Stable ou jogo oficial. 1.0.34 e candidata 1.0.35 preservadas. O `ProjectSettings.asset` foi restaurado ao estado Production depois das builds pareadas.
- Ver detalhes, dependência Asset Store, arquivos, hash dos EXEs e reversão em `Documentation/Etapa8.16-MotionMatching-MxM-2026-12-22.md`.

### Resultado runtime pareado e Release 1.0.36 — 22/12/2026

- Proprietário autorizou Production 1.0.36 sob gate crítico e contas descartáveis QA. Dois clientes QA 1.0.36 autenticados no backend local concluíram o ciclo com MxM ativo em Animator local/remoto. Caminhada, corrida, paradas, giros/direções, rampa/plataforma temporária, queda/aterrissagem e XYZ bilateral foram conduzidos pelo controlador físico existente. Y local/remoto atravessou ~0,08→2,56→0,08 m; repouso final 0,08 m. Evidência: `Documentation/Etapa8.16-2026-12-22/Evidence/mxm-world-runtime-final.png` e logs locais QA. Não inferir veículos com MxM como testados.
- Release Production 1.0.36 compilada com sucesso no Unity original (x64 Release, 4 cenas, 206.985.375 bytes), sem Desenvolvimento e com perfil `https://artigo33.onrender.com`. Build candidata local preservada; 1.0.34 preservada. Varredura de localhost/nomes QA não encontrou resultados. Nenhum banco/migration/dado Production alterado.
- Render health é `ok`, sem SHA no endpoint. `render.yaml` desativa auto deploy; removi seu hook pre-deploy Prisma para respeitar a proibição de migrations nesta publicação. É necessária intervenção no Dashboard para Deploy latest commit. Não publicar Stable/client até SHA v2 estar Live.
- Catálogo ainda não empacotado/assinado/publicado; Launcher resume/incremental também não foram testados em instalação isolada. A chave local Stable foi encontrada, mas senha protegida não foi solicitada nesta execução, pois a publicação está bloqueada pelo Render.
- Próxima ação de operador: Render Dashboard → serviço `artigo33-api` → Manual Deploy → Deploy latest commit (main); informar o estado Live/SHA. Depois verificar SHA/health e preparar assinatura/publicação Stable.
- Relatório e build details: `Documentation/Etapa8.16-2026-12-22/Production-1.0.36-MxM.md`.

##### Atualização — correção de braços, QA pareado e Release recompilada

- Causa da rigidez/abertura: AvatarMask do layer MxM controlava braços e cabeça; `BodyAnimation` não atualizava os parâmetros de locomoção do Animator ARTIGO33 com MxM ativo. Gerada máscara MxM de tronco/pernas (sem braços/cabeça), e os parâmetros do Animator original agora continuam sincronizados. Sem rotações fixas. `PlayerController`, `CharacterController`, rede XYZ e fallback mantidos; Root Motion desligado.
- Dois clientes QA 1.0.36 autenticados com contas descartáveis no backend local. O runtime mediu movimento não nulo dos braços superiores local/remoto em caminhada/corrida/giros; bridge MxM ativo nos dois. Posições de fase no terreno plano permaneceram Y=0,080 m.
- O primeiro teste de veículo cancelou com foco perdido; a segunda repetição reutilizou posição temporária QA abaixo do solo e foi descartada. Após reinício somente do processo QA (estado de presença transitório), ciclo válido com B em foco confirmou reserva server, reserva local clear, entrada/sentado/dirigindo, pedido de saída, liberação e reativação MxM. Não houve alteração de lógica de gameplay por causa desses cancelamentos.
- Release Production 1.0.36 recompilada: Windows x64, build sem `Development`, quatro cenas oficiais, 207.001.194 bytes. Ainda candidata local. Nenhuma rampa, conta, scaffold QA ou scene demo foi incluída pela lista de cenas; dados MxM necessários são incorporados ao jogo conforme o uso/runtime do asset importado localmente.
- Backend/Render não mudou nesta rodada. `origin/main` segue em `12efaf45b6402b28b531f648a3a29dbac74e69cc`; deploy manual e SHA Live continuam pendentes. Não executei migrations e não alterei Neon/Production. Manifesto `render.yaml` não declara pre-deploy; valor override no Dashboard permanece por confirmar.
- Stable e Launcher 1.1.3 não foram alterados. Assinatura, retomada de download e atualização incremental ainda não testadas nesta candidata. A publicação espera o Render v2 compatível confirmado Live.
- Evidência detalhada: `Documentation/Etapa8.16-2026-12-22/MxM-Arms-Vehicle-QA.md`; logs filtrados (sem tokens) em `Documentation/Etapa8.16-2026-12-22/Evidence/mxm-arms-qa-client-a-telemetry.txt` e `...client-b-telemetry.txt`.

### Etapa 8.16 — handoff dos clips de veículo e candidata Production 1.0.36

- Os clips e estados originais `Entering Car`/`Exiting Car` foram confirmados no `Driver.controller` e permanecem usados pelo `VehicleDriver`. O MxM é suspenso antes da troca para o controller de motorista e retomado após `Release`; telemetria QA anterior confirma entrada, condução, saída e retomada. Consulte `Documentation/Etapa8.16-VehicleAnimation-Production1.0.36.md`.
- O prefab compartilhado mantém os seis offsets de `A33ManualArmPose` em zero, preservando a pose de mira.
- Production 1.0.36 foi recompilada como Release Windows x64 (4 cenas, 206.988.393 bytes; SHA-256 do executável `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`). A candidata permanece local.
- `/health` Render está `ok`, mas não divulga SHA Live; `render.yaml` exige Manual Deploy. Stable continua em 1.0.34/Launcher 1.1.3. Retomada e atualização incremental não foram testadas; não houve publicação nem migration.
### Publicação Stable Production 1.0.36 concluída — 23/12/2026

- Render `artigo33-api` Live em `577df79` (SHA informado/confirmado no Dashboard pelo proprietário), health `ok`; sem migrations. Neon e dados não foram alterados.
- GitHub Release `game-1.0.36` publicado com 176 assets imutáveis (181 arquivos/176 hashes únicos no manifesto). Pages `stable/game.json` live em 1.0.36; Launcher segue 1.1.3. Manifesto live RSA-PSS/SHA-256 validado; commit Pages `d0dedc3`.
- Atualizador real reutilizou 174 arquivos da instalação 1.0.34, baixou 7 e retomou fragmento Range de 1 MiB; todos os hashes finais foram verificados. HTTPS Range retornou 206. Build Release cumulativa existente: 4 cenas, 206.988.393 bytes; SHA-256 exe `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`.
- Rollback é coordenado: para cliente 1.0.34, reverter backend ao commit anterior ao gate v2 (`e51b91e^`) e só então retornar catálogo game a 1.0.34. Detalhes: `Documentation/Etapa8.16-Production-1.0.36-Publicacao.md`.

### Reprovação do MxM e rollback seletivo — candidata 1.0.37

- Revertida apenas a integração ARTIGO33 do MxM 2.3.2, prefab/bridges, ajuste manual de braços, ferramentas, dados gerados e preview QA. A cópia local licenciada foi movida para arquivo ignorado fora de `Assets`, não deletada nem commitada.
- Recuperados seletivamente do checkpoint `86e83da` o prefab visual, `BodyAnimation`, `PlayerController` e drivers de veículo. Os controllers `A33Locomotion78/76H`, `Driver.controller` e clips originais de entrada/saída têm blob Git idêntico ao checkpoint. Protocolo v2 XYZ e backend preservados.
- Release 1.0.37 compilada (x64, sem Development Build, quatro cenas, 141.906.206 bytes). QA pairado ocorreu, mas capturas escuras não comprovam mira nem reprodução visual da entrada/saída do veículo; build candidata não foi aberta. Publicação Stable bloqueada até esses critérios críticos serem comprovados. Nenhuma alteração em Render/Neon/migrations; último Render informado `577df79`, Stable 1.0.36.
- Detalhes e limites: `Documentation/Etapa8.16-Rollback-MxM-1.0.37-2026-12-22.md`.

### Publicação Stable Production 1.0.37 sem MxM

- Após autorização expressa, publicada a Release `game-1.0.37` e atualizado o catálogo Stable no GitHub Pages; Launcher 1.1.3 preservado. Pages commit `32566b0`; manifesto público e manifesto versionado validados RSA-PSS/SHA-256. 180 entradas no catálogo, 175 blobs únicos; nomes, tamanhos e digests confirmados no GitHub. Download HTTPS de blob validou SHA-256; Range retornou 206/65.536 bytes.
- Smoke test do executável candidato passou: abriu, permaneceu ativo 12 s e fechou normalmente. SHA-256 do executável `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`.
- Homologação visual de movimentação/mira e animações de veículos foi dispensada pelo proprietário para automação e permanece explicitamente pendente de teste manual pelo Launcher. Não alegar esses fluxos aprovados.
- Nenhuma alteração/deploy no Render (último SHA informado `577df79`), Neon ou migrations. Rollback do cliente permanece disponível como Release 1.0.36; a publicação de 1.0.37 não alterou dados.

### Production 1.0.38 — escala visual 90%

- Escala uniforme 0,9 configurada no root visual comum do prefab, aplicando local/remoto sem modificar a raiz física. Animações, mira, controller/collider, câmera, veículos, protocolo, economia e dados preservados; Motion Matching continua ausente.
- Unity compilou Release x64, quatro cenas, 141.906.232 bytes. Smoke test de abertura/fechamento passou. Stable 1.0.38 publicado; Launcher 1.1.3. RSA-PSS/SHA-256 válido; 180 itens, 175 blobs e digests verificados. Amostra HTTPS hash-validada e Range 206/65.536 bytes.
- Homologação visual manual de escala/pés pendente, conforme solicitação do proprietário. Release 1.0.37 continua como rollback. Render permanece no SHA informado `577df79`; sem migrations ou mudanças de banco.
- Detalhes: `Documentation/Etapa8.16-EscalaPersonagem-Production-1.0.38.md`.

### Production 1.0.39 — novos pacotes de locomoção

- 14 FBXs normais e 21 FBXs de pistola foram inspecionados; 13 e 20, respectivamente, foram importados Humanoid (o X Bot de demonstração foi excluído). Todos os clips importados têm Avatar válido e motion Humanoid. Controllers ativos/fallback de smartphone preservam camadas existentes.
- Base normal usa idle, walk, run, side walk/run e mantém o antigo `Run_S` para ré. Árvore equipada usa idle, walk/run para frente e ré, strafe e arcos. Transições usam `IsEquipped` com blend de 0,22 s. Movimento e input continuam responsabilidade de PlayerController/CharacterController; escala 0,9, Root Motion desligado, XYZ e veículos não foram alterados.
- Candidata Windows x64 Release 1.0.39 compilada. Smoke básico: abriu durante 12 s, aceitou fechamento e saiu normalmente. Não foi feito teste visual nem multiplayer nesta rodada; estes ficam para homologação manual. Production 1.0.38 permanece preservada.
- GitHub Release `game-1.0.39` e catálogo Pages 1.0.39 publicados; Pages commit `f3329de`. RSA-PSS/SHA-256 validada, 180 entradas/175 hashes, 0 digests ausentes/divergentes, download HTTPS amostrado e HTTP Range 206/65.536 bytes. Launcher 1.1.3 e backend `577df79` mantidos; sem Render/Neon/migrations. Relatório: `Documentation/Etapa8.16-LocomotionPacks-Production-1.0.39.md`.

### Reprovacao da locomocao 1.0.39 — rollback e Production 1.0.40

- Proprietario reprovou 1.0.39. Controllers foram restaurados exatamente do checkpoint `c48b9b5` (Git blob IDs conferidos). Os FBXs/metas que a integracao adicionou ao Git foram removidos seletivamente; arquivos preexistentes fora daquele commit foram preservados. Escala 0,9 e demais alteracoes mantidas.
- Build Windows x64 Release 1.0.40: Unity exit 0, quatro cenas oficiais, 141.906.231 bytes. Smoke test abriu por 12 s, fechou normalmente. O executavel e novo caminho 1.0.40; 1.0.38 mantida para rollback. Nao houve teste visual/multiplayer.
- Production 1.0.40 publicada no GitHub Release `game-1.0.40`; Stable Pages live 1.0.40 (Pages commit `645e872`), Launcher 1.1.3. RSA-PSS/SHA-256 válido, 180 arquivos/175 assets, 0 digest ausente/divergente, download HTTPS amostrado e Range 206/65.536 bytes. Release 1.0.38 permanece para rollback. Render `577df79`, Neon e dados persistentes inalterados; sem migration. Relatório: `Documentation/Etapa8.16-Rollback-Locomocao-Production-1.0.40.md`.

### Production 1.0.41 — efeitos audiovisuais de disparo — 23/12/2026

- Release x64 compilada em Unity 6000.6.1f1 com 4 cenas oficiais, sem Development Build; payload de 141.911.032 bytes. Smoke test: processo iniciou, permaneceu ativo por 12 s e encerrou normalmente, exit code 0.
- Burst curto no muzzle, alcance de luz 2,4, recoil visual levemente aumentado (3,9 → 4,2) e tremor render-only de 65 ms que restaura a transformação da câmera ao fim de cada render. Disparos remotos confirmados reproduzem o clip/flash da arma sem áudio local duplicado. Nenhuma alteração em combate, rede, backend ou banco.
- 1.0.40 mantida para rollback. Testes visuais/multiplayer automatizados dispensados pelo proprietário, portanto pendentes de homologação manual. Sem migrations. Assinatura/upload/Stable ainda pendentes.
### Stable Production 1.0.41 publicada — 23/12/2026

- Release `game-1.0.41` publicada; Launcher 1.1.3. Stable Pages commit `0676569`; ambos os manifestos públicos/verificados RSA-PSS/SHA-256.
- 180 caminhos, 175 blobs únicos e assets; 0 faltantes/divergentes. Download HTTPS do `Artigo33.exe` confere SHA-256 `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`; HTTP Range 206 com 65.536 bytes. Smoke: processo ativo por 12 s, saída 0.
- Código e documentação: commit `4a43abe` em `origin/main`. Release 1.0.40 permanece rollback. Testes visuais/multiplayer dispensados, aguardando teste manual; demais dados/serviços/migrations não alterados.
### Production 1.0.42 — build candidata — 23/12/2026

- Recoil visual 4,2 → 5,46 (+30%); tremor de câmera +40% mantendo 65 ms e restauração render-only; muzzle flash +20% (burst externo 0,30 → 0,36, núcleo 0,15 → 0,18). Reação do tórax de 1,4° ponderada pelo envelope existente e restaurada pela mesma rotina de pose Humanoid, sem acumular. Caminho local/remoto preservado.
- Unity 6000.6.1f1 Release x64, 4 cenas oficiais, 141.911.034 bytes, sem Development Build. Smoke: abre, permanece 12 s e sai com exit 0. Testes visuais/multiplayer dispensados; homologação manual do proprietário pendente.
- 1.0.41 preservada para rollback. Sem backend/Render/Neon/dados/migrations. Assinatura e distribuição Stable pendentes.
### Production 1.0.42 publicada em Stable — 23/12/2026

- Release `game-1.0.42`, catálogo Pages commit `1b4a205`, Launcher 1.1.3. Manifesto público e versionado validado RSA-PSS/SHA-256.
- 180 caminhos/175 hashes; 175 assets, 0 ausentes/divergentes. Download HTTPS do executável (667.136 bytes) conferiu SHA-256; HTTP Range 206/65.536 bytes. Smoke test: exit 0 após 12 s.
- Código/continuidade em `origin/main` commit `96ff825`. 1.0.41 preservada para rollback. Testes visuais/multiplayer dispensados e pendentes de homologação manual; sem mudanças a Render, Neon, dados ou migrations.