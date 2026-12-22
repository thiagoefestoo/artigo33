# Continuidade — Etapa 8.15, homologação PIX

Data: 22/12/2026. Retomada local em `99e6fd3`; este registro substitui os apontamentos de continuidade anteriores sobre o teste Unity desta data.

## Resultados

- Backend: build aprovada, `prisma validate` aprovado e suíte completa repetida contra o PostgreSQL descartável já existente em `127.0.0.1:55433/artigo33_dev`: **46 aprovados, 0 falhas, 0 ignorados**.
- Serviço: dois clientes Windows QA 1.0.33 autenticaram com contas temporárias e entraram simultaneamente na WorldScene do backend local. Capturas de runtime foram feitas; isto não é um teste contra o serviço QA hospedado nem Production.
- PIX online: com ambos os clientes conectados, uma transferência REST de teste atualizou as duas contas do banco local, conservou o total e apareceu uma vez no extrato de cada participante. O envio foi feito pela API, não pelo smartphone. A captura não mostra o app BB nem um banner; polling visual e acknowledgment do cliente não foram comprovados.
- PIX offline: o cliente destinatário foi fechado graciosamente. Uma transferência REST de 37 centavos foi feita no banco local; ao autenticar novamente o destinatário pela API, o saldo e ambos os extratos refletiam a operação, e o recibo permanecia pendente. Isso verifica persistência/API offline, não reconexão visual pelo Unity.
- Fixtures: as duas contas/personagens de teste e suas contas bancárias/transações foram removidas em uma transação do banco local isolado. A execução confirmou `artigo33_dev`, 2 usuários removidos, 2 contas removidas, 2 transferências de fixture removidas. O arquivo DPAPI temporário e logs específicos também foram apagados. Nenhuma conta/saldo Production foi usada ou alterada.
- Produção, somente leitura: health do Render respondeu `ok`; verificação Neon indicou 16 migrations aplicadas, 0 pendentes e tabelas requeridas presentes. Isso não publica o código local.

## Pendências e decisão

- O app bancário não foi aberto pelo input automatizado no build QA usado. A tela de gameplay e o hint `I celular` foram capturados; isso não prova que o controle do telefone funcione nem que a falha seja do código, pois foco/input do cliente automatizado não foi isolado de forma conclusiva.
- Permanecem pendentes: abrir o telefone em runtime de modo interativo, fazer o fluxo PIX pelo smartphone, validar comprovante/erros, visualizar atualização de saldo e recibo/notificação no destinatário online, e validar visualmente a reconexão do destinatário offline. Não declarar homologação visual/multiplayer integral.
- Nenhuma alteração Unity, schema, migration, conta ou saldo Production foi feita. Versões permanecem jogo Production 1.0.34 e Launcher 1.1.3.
- O backend local contém a correção de limites `BIGINT`, mas não houve push/deploy nesta retomada. Publicação no Render e promoção Stable permanecem bloqueadas pela homologação visual exigida e revisão/aprovação dos resultados.

## Próxima etapa registrada

O roadmap contém **Etapa 8.16 — Validação geral e publicação consolidada em produção** como proposta posterior. Não foi iniciada; a Etapa 8.15 ainda não está integralmente homologada.

## Preparação para homologação manual do proprietário

- QA 1.0.33 e Production 1.0.34 têm implementações decompiladas idênticas para `PhoneBankApp` e `BankApiClient`; o assembly completo difere. Portanto, a build QA existente representa os componentes do PIX que serão testados, sem necessidade comprovada de nova build.
- Backend local isolado disponível em `http://127.0.0.1:3000`; health `ok`. Dois clientes QA estão autenticados e na WorldScene. Eles permanecem abertos para teste manual. A QA ignora os argumentos de janela e força fullscreen; alternar entre os clientes com Alt+Tab.
- Foram criadas duas contas temporárias com personagens e contas bancárias distintas. Saldo confirmado por consulta autenticada: 100.000 centavos (R$ 1.000,00) em cada uma. Credenciais ficam somente no arquivo DPAPI local ignorado pelo Git; não foram incluídas na documentação/commit.
- Procedimento: no cliente A, `I` abre o smartphone; tocar `BB` e depois `Pix`; pesquisar pela chave do cliente B; selecionar o resultado; informar um valor como `25,00`; confirmar em `Confirmar Pix` e `Confirmar envio`. No cliente B, deixar o personagem online e observar o banner `Pix recebido`; abrir `I` > `BB` > `Extrato` para ver o crédito. A chave PIX do cliente B é fornecida ao proprietário no relatório de preparação, sem senha/token.
- A chave do cliente A e ambas as chaves são identificadores QA descartáveis, não credenciais. Para testar sentido inverso, usar a chave A no cliente B. O monitoramento posterior será por leitura autenticada das duas contas e extratos no backend local; não haverá escrita administrativa no banco.
- Após a homologação manual, não remover as contas antes de ler os resultados. A limpeza dos fixtures locais deverá ocorrer somente depois da confirmação de encerramento do teste. Não haverá publicação automática: aguardar aprovação explícita do proprietário.

## Homologação manual informada e conferência — 22/12/2026

- O proprietário aprovou o PIX entre os dois personagens QA online. Transferência informada: `383aabdb-a879-42d4-9268-df441c45b408`, B (`PixHom24cab5147`) → A (`PixHom14cab5147`), R$ 500,00. Saldos: R$ 1.000,00/1.000,00 antes e R$ 500,00/1.500,00 depois; total constante R$ 2.000,00. O mesmo ID foi visto nos dois extratos.
- PostgreSQL `artigo33_dev`, consulta READ ONLY confirmou os campos/valores, um único registro de transferência, saldo final 50.000/150.000 centavos, total 200.000 centavos e `notified_at` preenchido (`2026-12-22T17:29:51.560Z`). O cliente envia acknowledgment somente após canvas ativo e TMP com caracteres; é evidência específica de renderização da notificação, embora não exista PNG do banner. O proprietário não reportou a notificação visual separadamente.
- Suíte repetida com `ARTIGO33_E2E_DIRECT_URL` apontado ao PostgreSQL nativo local isolado: **46 aprovados, 0 falhas, 0 ignorados**, incluindo o caso multi-worker que é ignorado no modo PGlite. `npm run build` e `npm run schema:validate` passaram.
- Neon Production verificado somente para leitura: 16 migrations, 0 pendentes. Render health respondeu `ok`. Nenhum dado Production foi alterado. Não é necessário alterar cliente ou schema.
- O diff de publicação é o commit `39ffc04` e documentação aprovada; não contém segredo nem migration. `render.yaml` configura `autoDeployTrigger: off` e `preDeployCommand: npm run neon:deploy`; não há credencial Render local. O push para main é autorizado; depois dele o proprietário precisa iniciar Manual Deploy no serviço `artigo33-api`. A verificação de migrations do pre-deploy não deve aplicar DDL porque Neon está em 16/16.
- Após a validação, os clientes de QA e fixtures temporários devem ser encerrados/removidos. A etapa 8.16 segue proposta, não iniciada.

## Encerramento do QA e estado de publicação

- Após a conferência, os dois usuários temporários, personagens, contas bancárias e a única transferência de homologação foram removidos exclusivamente do banco local `artigo33_dev`; a rotina validou os dois emails de fixture, propriedade dos personagens e chaves PIX antes do DELETE. Nenhum registro Neon/Production foi tocado.
- Foram removidos os arquivos locais com credenciais de fixture e scripts/targets temporários. As capturas QA PNG existentes foram preservadas localmente como evidência; não foram adicionadas ao Git.
- Os processos QA `scripts/development.cjs` e PostgreSQL embarcado na porta 55433 foram encerrados de forma controlada. A instância Unity original permaneceu aberta na LoginScene configurada para Production; processos alheios não foram encerrados.
- Backend: build/schema e 46 testes passaram; nenhuma migration é necessária. O push autorizado para `main` precede o deploy, mas Render usa `autoDeployTrigger: off`. Até registrar o SHA Live após Manual Deploy, a correção não deve ser descrita como publicada em Production. O jogo continua Production 1.0.34, Launcher 1.1.3 e Stable sem mudança.
- Notificação: `notified_at` e o ACK recebido são evidência de que a condição de renderização do banner (canvas ativo e texto TMP populado) foi satisfeita. Não há captura específica do banner nem confirmação visual separada do proprietário; esse limite permanece explícito.

## Auditoria vertical multiplayer — estado em 22/12/2026

- Reproduzida em duas instâncias QA 1.0.33 autenticadas com personagens temporários diferentes; ambas estão na WorldScene, em janelas QA A/B. Backend e PostgreSQL local isolado continuam ativos para eventual inspeção visual manual. O Unity Editor original segue aberto na LoginScene Production.
- Capturas recíprocas PNG, antes de qualquer correção, preservadas localmente em `Backend/.local/vertical-evidence/`. Não há captura pós-correção porque nenhuma correção/build foi feita.
- Causa técnica confirmada: o protocolo `/world` e o backend só carregam X/Z, e `WorldPresence.State.Position` do cliente remoto fixa Y=1; o `CharacterController` local aplica gravidade e colisões, mas remove Y de `PredictedStep`. A mesma propriedade foi verificada nas assemblies QA 1.0.33 e Production 1.0.34, indicando que a lacuna alcança ambas. Distância vertical exata não foi instrumentada.
- Teste de movimentação automatizada falhou por foco/interceptação do Windows e foi descartado. Rampas, aterrissagem, veículos, reconexão e Motion Matching permanecem pendentes. Ver `Documentation/Etapa8.16-Auditoria-Posicao-Vertical-Multiplayer.md`.
- Esta correção foi incorporada como gate P0 da proposta 8.16. Não publicar build antes de corrigir de forma validada. Sem migration prevista.
- Render `/health` foi consultado novamente e respondeu `ok`, mas não revela SHA Live. A correção PIX ainda precisa de confirmação de deploy manual/commit Live no Render; Production permanece não confirmada.
