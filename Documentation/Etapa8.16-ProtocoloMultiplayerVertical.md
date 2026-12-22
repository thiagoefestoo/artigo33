# Etapa 8.16 — protocolo vertical multiplayer

Data: 22/12/2026. Implementação QA local; não publicada.

## Diagnóstico

O protocolo `/world` anterior carregava X/Z e yaw. `WorldPresence.State.Position` criava `(x, 1, z)` para todos os remotos, enquanto o `CharacterController` local aplicava gravidade e colisão. `PlayerController.PredictedStep` removia Y com `ProjectOnPlane`. A saída de veículo também enviava só X/Z. A mesma limitação estava no cliente QA 1.0.33 e Production 1.0.34; a manifestação visual foi capturada somente em QA. A causa não é Motion Matching.

## Contrato v2

- O cliente novo solicita `X-World-Protocol: 2`; comandos v2 incluem `protocol: 2`, delta vertical `y` e sequência. O servidor mantém X/Y/Z em memória, valida tipos/finidade, limite do passo vertical de 1,25 m por tick de 50 ms e faixa absoluta de Y de ±4096 m. Entrada inválida fecha o socket com 1008.
- O backend aceita conexão sem cabeçalho como v1. Comandos v1 sem Y continuam válidos e recebem snapshot v1 com Y legado 1; clientes antigos ignoram campos extras. O cliente novo trata snapshot sem `protocol: 2` como legado, usando o comportamento anterior. Contra backend antigo, o cabeçalho/campo extra são ignoráveis pelo contrato JSON existente; essa combinação precisa de teste explícito de versões antes de publicar.
- A interpolação remota usa o Y confirmado. Velocidade vertical não alimenta os parâmetros planares do Animator. A posição local continua fisicamente resolvida pelo CharacterController; Y é incluído no estado de predição/reconciliação sem projeção vertical aplicada ao motor.
- Entrada/ocupação em veículo copia a pose tridimensional; saída transmite X/Y/Z, aceitando também o payload legado X/Z.
- Spawn inicia no Y previamente usado (1 m). A posição mundial não é persistida em tabela; reconexões no processo reutilizam cache transitório de 60 s em XYZ. Reinício do backend retorna ao spawn existente. Nenhuma migration é necessária.

## Limites de autoridade e segurança

O backend rejeita NaN/Infinity, Y ausente em v2, magnitude vertical acima do limite, versão divergente e Y fora da faixa. O mundo ainda não possui simulação de colisão/terreno no servidor; o limite impede saltos de coordenadas por pacote, mas não prova aderência a uma superfície nem elimina um cliente modificado que envie deltas plausíveis repetidos. A posição X/Z também continua no modelo autoritativo atual. Expandir a autoridade física exige mapa/colisão no servidor e não faz parte desta etapa.

## Instrumentação de QA

Em Editor/Development Build, `[WorldVertical]` registra a cada segundo: raiz e base da cápsula local, delta Y enviado, Y do snapshot próprio, Y do estado remoto, raiz remota e distância média dos pés ao raycast de superfície. O código de diagnóstico é excluído de Release. Evidências anteriores permanecem em `Backend/.local/vertical-evidence/`; não pertencem ao Git.

Tolerâncias de gate QA: serialização e snapshot arredondam em 0,001 m; estado recebido deve ficar a até 0,02 m do snapshot no frame posterior; pés em repouso em piso plano devem permanecer a até 0,15 m da superfície por causa do ciclo de animação/IK. Saltos e rampas devem comparar a trajetória observada com a raiz do CharacterController; não há mecânica de salto controlável implementada.

## Testes nesta revisão

- Backend build e Prisma schema: aprovados.
- `npm test` repetido: 46 aprovados, zero falhas, um ignorado porque o worker exige conexões PostgreSQL simultâneas. PostgreSQL nativo descartável, executado nesta revisão anterior: 47 aprovados, zero falhas e zero ignorados, incluindo concorrência e novo teste v2/Y. O descartável foi removido.
- `npm run build` e `npm run schema:validate`: aprovados nesta revisão. Nenhuma migration foi criada.
- O teste do protocolo cobre snapshot Y observado pelo outro cliente, v1 legado e fechamento 1008 para Y nulo, versão divergente, valor acima do limite e valor não numérico.
- Backup de leitura criado em 22/12/2026: `Backend/.local/production-backups/artigo33-production-20261222-131452.dump`, 119.379 bytes, SHA-256 `D1DBE458D62D952DD0362EF7A4A7DD0AEBEAD2F6E0765758C7961661354EC8E6`, 232 entradas de restauração. O snapshot atual foi restaurado em PostgreSQL loopback descartável: 16 registros de migration e 34 tabelas; o destino foi removido. Nenhuma escrita foi feita no Neon Production.
- Na primeira tentativa, ambas as telas mostravam `Vert1` porque a segunda janela ainda estava na LoginScene atrás da janela fullscreen. Corrigido o setup sem mexer em dados persistentes: as contas QA isoladas `a33vertical1-…`/`Vert1-…` e `a33vertical2-…`/`Vert2-…` foram autenticadas separadamente e ambas entraram no mundo. As capturas recíprocas `runtime-client-a-distinct.png` e `runtime-client-b-distinct.png` mostram o outro personagem e seu name tag. Até a coleta desta revisão, os logs `vertical-after-A.log`/`vertical-after-B.log` continham 311/310 registros `[WorldVertical]`; amostras em repouso mostram raiz/cápsula local e Y autoritativo/remoto em 0,080 m, delta Y 0,000 m. Isso comprova o caminho de estado 3D em runtime no piso plano, mas não movimentação vertical dinâmica.
- O diagnóstico usa a média dos transforms dos ossos dos pés, não a sola física: o valor parado foi 0,171–0,172 m enquanto a raiz/cápsula ficou a 0,080 m e a captura mostra os pés apoiados. Portanto o limite provisório ≤0,15 m não é uma medida válida de gap da sola para esse rig; a métrica precisa ser calibrada/definida com geometria de sola antes de virar critério. Não foi aplicado offset.
- Os clientes estão em fullscreen; ficam alternáveis com Alt+Tab, não lado a lado. A cena atual renderiza à luz do dia na janela B capturada, apesar de a solicitação preferir dia; nenhuma iluminação/cidade foi alterada.
- Ainda não validados visualmente: movimento recíproco, salto/aterrissagem, rampa/altura, entrada/saída de veículo, desconexão/reconexão, pés na superfície e comparação Motion Matching/fallback. O sistema atual não implementa salto controlável; queda legítima da física ainda deve ser verificada manualmente. Nenhum teste Unity multiplayer real foi aprovado nesta revisão.
- Nenhum dado de produção, migration, Render, Neon, build Production, catálogo Stable ou Launcher foi alterado.

## PIX — divergência de horário já reportada

O timestamp registrado é UTC (`2026-12-22T17:29:51.281Z`). O cliente usa `DateTimeOffset.Parse(...).ToLocalTime()`; não há conversão fixa no app. O Windows atualmente está em `E. South America Standard Time` (-03), que exibiria 14:29:51 para esse instante. O comprovante informado pelo proprietário foi 11:29:51, equivalente a -06. Como o fuso do cliente durante a homologação não foi capturado, a evidência é compatível com outro fuso local da máquina naquele momento; a origem histórica não pode ser provada post factum. A conversão atual está coerente e nenhum dado financeiro foi alterado.

## Production e release

- GET `https://artigo33.onrender.com/health` respondeu `{status: ok}`. Esse endpoint não expõe revision/commit, então o SHA Live do Render não foi verificável nesta sessão; nenhum deploy foi disparado.
- Produção preservada: Neon, Render, conta/personagens e dados sem alteração; nenhuma migration aplicada. Cliente oficial continua Production 1.0.34, Launcher 1.1.3 e Stable inalterados. O protocolo v2 requer backend novo antes do cliente novo para obter sincronização vertical; backend novo mantém v1 para cliente 1.0.34. Matriz de runtime cruzado ainda não executada.
- A Etapa 8.16 continua não homologada e não publicada. A próxima decisão é a homologação manual dos trajetos restantes; não iniciar Etapa 9.

## Próximas verificações antes da homologação

1. Os dois clientes QA distintos continuam abertos: PID 44452 (`Vert1`) e PID 1956 (`Vert2`), alternáveis por Alt+Tab; o backend local permanece em `127.0.0.1:3000`. A build é `Builds/LocalQA/UnityQA-1.0.35-WorldVertical/Artigo33.exe`.
2. A homologação manual ainda deve exercitar WASD enquanto a outra tela observa, salto/queda/aterrissagem se houver forma legítima no cenário, rampa/nível elevado, veículo e reconexão. Capturas atuais provam observação recíproca em repouso no terreno plano; não provam esses trajetos.
3. Motion Matching permanece desativado por padrão e o Animator original está ativo como fallback. Não publicar em Stable, Render ou Production antes de concluir os casos pendentes e da homologação do proprietário.

## Homologação manual e matriz runtime mista — 22/12/2026

- O proprietário relata ter validado em ambos os clientes QA 1.0.35: subida, descida, plataforma, queda e aterrissagem, sem flutuação. Também confirma banner visual de recebimento PIX. Isso é evidência manual declarada, não automatizada.
- Os logs QA finais corroboram a trajetória de Vert2: Y local e do servidor alcançou 2,56 m, Vert1 recebeu Y remoto 2,56 m e ambos retornaram a 0,08 m. Não há trajeto instrumentado equivalente de Vert1.
- Executei QA 1.0.33 (v1 legado) e QA 1.0.35 Development (v2) simultaneamente contra `127.0.0.1:3000`, com duas contas exclusivamente temporárias. Ambos autenticaram, entraram na WorldScene e os dois screenshots de runtime mostram os nomes/avatares remotos e a ação Negociar. Capturas estão em `Backend/.local/crossversion-world-45564.png` e `crossversion-world-44104.png` (ignoradas pelo Git). Coexistência/visibilidade foi observada; movimento vertical dinâmico em mistura de versões não foi exercitado.
- Produção 1.0.35 foi compilada localmente em Release para avaliação de distribuição. O scaffold está excluído por `#if DEVELOPMENT_BUILD`; scan do artefato não encontrou a flag, endpoint localhost ou identidade de conta QA. Nenhuma distribuição foi publicada.

## Reincidência relatada e gate de compatibilidade — 22/12/2026

A homologação anterior de Y foi revogada pelo proprietário. O cliente QA 1.0.33/v1 coexistiu com 1.0.35/v2. O v1 não transmite Y e representa remotos no Y legado 1 m, de modo que o modo misto não preserva uma posição vertical verdadeira em qualquer observador que consuma aquele snapshot. A evidência instrumentada disponível de duas instâncias v2 mostrou Y local, servidor e remoto acompanhando 0,08→2,56→0,08 m; a movimentação XYZ em v2 não foi alterada pelo gate desta revisão. Portanto a causa identificada para a reincidência é incompatibilidade de protocolo, com risco residual de runtime que requer repetir a homologação bilateral.

O backend agora aceita apenas o cabeçalho `X-World-Protocol: 2`; cabeçalho ausente e valor `1` fecham com código 4005 e motivo de atualização. O cliente v2 trata close 4005 e snapshot sem protocolo 2 como incompatibilidade e não interpola estado legado. Não há fallback v1. O teste nativo confirma os dois casos antigos. **Efeito de corte:** Production 1.0.34 é incompatível com esse backend e ficará impedido de entrar no `/world` após o deploy. Coordenar a publicação Stable 1.0.35 logo após confirmação Live do backend, comunicando atualização obrigatória.

A suíte executada usa PostgreSQL local nativo efêmero: 47 pass, 0 fail, 0 skipped. Nenhum schema/migration Production foi alterado. Runtime autenticado com dois clientes recém-compilados não foi completado nesta rodada; não afirmar homologação multiplayer final.
### Runtime QA pareado após a correção — 22/12/2026

- Foram encerradas as instâncias mistas anteriores. Iniciadas duas builds QA 1.0.35 v2 no backend `127.0.0.1:3000`: PID 37484 (`Vert1-776bcad3`) e PID 21692 (`Vert2-776bcad3`, ProductName QA isolado para separar sessão local). Ambos autenticaram, entraram na WorldScene e cada log instrumentado registrou Y local/servidor/remoto em 0,080 m em repouso; a captura `Backend/.local/v2-pair-a-runtime.png` mostra o outro avatar e scaffold. Processos permanecem abertos.
- Teclas sintéticas de movimento não deslocaram o avatar nesta rodada; não conto subida/queda dinâmica nova como testada. O trajeto v2 instrumentado anterior permanece evidência histórica, mas o proprietário revogou sua homologação e a repetição manual bilateral ainda é exigida. A atualização agora tem duas janelas v2 prontas para input físico.