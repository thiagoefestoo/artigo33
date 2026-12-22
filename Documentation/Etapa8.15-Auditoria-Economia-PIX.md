# Etapa 8.15 — Auditoria econômica e PIX

Data: 22/12/2026. Auditoria de código e testes em PostgreSQL local isolado. Nenhuma conta, saldo, migration ou serviço Production foi alterado. Unity não recebeu mudanças nesta etapa.

## Mapa atual dos valores

| Área | Persistência e fluxo observado | Estado / limite |
| --- | --- | --- |
| Dinheiro em mãos | `Character.money` (`INTEGER`, padrão zero). O endpoint autenticado `/economy/:characterId` consulta; o extrato `/transactions` lê `Transaction`. | Persistente e separado do banco. Créditos/débitos usam operações e restrições de saldo; não há endpoint público genérico de crédito/débito. |
| Banco BB | `BankAccount.balance` (`BIGINT` em centavos), uma conta por personagem, UUID como chave PIX. `BankTransfer` registra transferências, nomes, valor, sequência, horário e estado de notificação. | Persistente. A migration de grants registra concessões de abertura (100.000 centavos para até três concessões da conta, com controle por usuário/personagem). Não há depósito/saque de dinheiro em mãos. |
| PIX | REST autenticado `GET /bank/:id`, recipients, history, `POST /bank/:id/pix`, confirmação de notificação. Cliente existente no app BB: pesquisa, valor, confirmação, comprovante e atualização do saldo. | Fluxo de transferência bancária virtual implementado. Online e offline são atendidos via registro durável; o cliente consulta a notificação por polling. Não é PIX de instituição real. |
| Lojas | `Character.money` e `Transaction`; `StoreOperation` serializa compra/venda, estoque e inventário. | Compra debita e venda credita dinheiro em mãos dentro da operação transacional. Estoque/configuração pertencem ao estabelecimento; QA provisório não é promovido. |
| Comércio direto | `PlayerTrade` transfere dinheiro em mãos e itens em transação atômica; débitos/créditos produzem `Transaction`. | Transferência entre participantes; não cria moeda. Runtime multiplayer já foi registrado como pendente de homologação visual anterior. |
| Inventário e depósitos | Itens têm instâncias no inventário; depósitos movem itens por operações persistidas. | Armazenamento de itens, sem depósito/saque de moeda. |
| Drops e veículos | Drops operam itens. Rotas veiculares observadas mantêm assentos/pose/leases; não foi encontrado fluxo de compra, combustível, tarifa ou pagamento veicular. | Veículos não estão integrados a cobranças nesta arquitetura examinada. |
| Multiplayer | Bancos usam REST e autorização por personagem; presença/movimento usa WebSocket. Teste existente verifica que dados de banco/chaves/saldo não aparecem nos frames de presença. | Dados bancários são privados e não replicados no estado público do mundo. |

## Integridade PIX

- O token identifica a conta; a rota exige UUID do personagem, propriedade/seleção válidas e conta remetente obtida no servidor. O cliente manda somente `requestId`, chave do destinatário e centavos como string decimal; não envia saldo final nem chave remetente.
- Valores são centavos inteiros (`BigInt`/PostgreSQL `BIGINT`), sem ponto flutuante. O campo rejeita zero, negativos, decimais, notação exponencial, campos extras e formato inválido. O servidor limita valores ao máximo positivo de `BIGINT` e agora rejeita também crédito que excederia esse limite.
- A transferência debita, credita e cria `BankTransfer` na mesma transação. Linhas das contas são bloqueadas por UUID em ordem determinística; a linha do usuário serializa solicitações do mesmo remetente. A constraint única `(sender_key, request_id)` e a verificação do payload dão idempotência. Retentativa idêntica devolve o recibo anterior; reaproveitamento do ID com payload diferente conflita.
- As contas não podem ficar negativas pela constraint do banco e validação do serviço. Uma transação de falha ao inserir o recibo deixa ambos os saldos inalterados por rollback. Self-transfer, destinatário inexistente, propriedade alheia, saldo insuficiente e tentativa sem autenticação são recusados.
- O controle `@Throttle` limita o endpoint PIX a 30 solicitações por minuto, além do limite global. O histórico é filtrado pelas chaves da conta autenticada. A notificação online/offline fica pendente até o destinatário reconhecer; ela não depende de a conta estar conectada no momento da transferência.
- `BankTransfer` é o registro bancário para PIX. Não existe consolidação de extrato entre banco e carteira em mãos; `Transaction` é o ledger da carteira. A arquitetura não oferece conversão entre carteira e banco nesta etapa.

## Testes executados

`npm run build`, `npm run schema:validate` e toda a suíte `npm test`, apontada explicitamente para o PostgreSQL isolado existente em `127.0.0.1:55433/artigo33_dev`: **46 aprovados, 0 falhas, 0 ignorados**. Isso não acessou Neon/Production. A suíte cobre, entre outros casos, transferência e histórico, destinatário sem presença online, confirmação online por endpoint, saldo insuficiente, self-transfer, conta não autorizada, destinatário ausente, valores inválidos e acima do `BIGINT`, repetição idempotente, retry após resposta interrompida, disputa concorrente por saldo, conservação do total, integridade das notificações e rollback induzido no insert do registro PIX. O caso de rollback usa trigger temporário de teste e o remove em `finally`.

Não foi executado fluxo visual Unity com dois clientes, nem teste financeiro com conta real; o proprietário não usou dados Production para testes. O polling visual da notificação do cliente e a digitação/confirmacão em runtime continuam aguardando homologação manual. Desconexão foi exercitada como cancelamento da resposta HTTP seguida de retry com a mesma chave idempotente, não como queda forçada do processo PostgreSQL.

## Alterações desta etapa

- Backend: valida limite superior do valor de PIX e do saldo destinatário, retornando erro de negócio antes de tentar estourar o `BIGINT`.
- Testes: complementa os limites, confirmação online, destinatário desconhecido, POST sem autenticação, retry após resposta cancelada e rollback de crédito excedente/falha no banco.
- Sem alteração de schema ou migration. Nenhum deploy Render/Stable foi feito; Production exige a aprovação do relatório de testes e dos riscos pelo proprietário antes de publicação.

## Homologação de continuidade — 22/12/2026

- Repetição da suíte no PostgreSQL isolado local existente (`127.0.0.1:55433/artigo33_dev`): **46 aprovados, 0 falhas, 0 ignorados**. Build backend e `prisma validate` também passaram nesta retomada.
- Verificação somente leitura do Neon Production: endpoint direto e pooled acessíveis, mesmo banco, 16 migrations aplicadas, zero pendentes e tabelas requeridas presentes. Health público do Render retornou `ok`. Nenhum saldo, conta ou dado persistente foi alterado.
- A suíte inclui sessões/autenticação de dois usuários de teste, conexões WebSocket de presença e operações PIX por REST. Isso valida o contrato backend e o polling/recibo autenticado em API; **não é um teste com dois clientes Unity** e não valida a notificação visual no app BB.
- O Editor aberto é uma única instância na LoginScene configurada para Production. QA não fornece neste momento autenticação visual confirmada; usar contas Production para movimentação financeira de teste é vedado. Portanto, não foi possível homologar visualmente o fluxo no smartphone, nem observar ambos os saldos e extratos em dois clientes Unity.
- O saldo destinado a conta offline e seu recibo persistido/reconhecido após consulta estão cobertos por teste backend. A reconexão de um cliente Unity e apresentação visual da notificação permanecem pendentes.
- Sem alterações adicionais de cliente, migrations ou dados Production. O deploy da correção PIX no Render e qualquer publicação permanecem retidos até a homologação multiplayer/visual solicitada.

## Homologação final do proprietário — 22/12/2026

- O proprietário confirmou teste visual entre dois clientes QA conectados: remetente `PixHom24cab5147`, destinatário `PixHom14cab5147`, R$ 500,00; ambos começaram com R$ 1.000,00 e terminaram com R$ 500,00 e R$ 1.500,00. O total continuou em R$ 2.000,00. O comprovante e os dois extratos mostraram o mesmo ID `383aabdb-a879-42d4-9268-df441c45b408`.
- Consulta somente leitura ao PostgreSQL local isolado confirmou esse ID uma vez, 50.000 centavos, remetente/destinatário esperados, saldos 50.000/150.000 centavos e soma 200.000 centavos. Um registro apareceu nos extratos de cada lado. Não houve movimentação no Neon Production.
- `notified_at` ficou preenchido. No cliente, a confirmação é enviada somente depois de o canvas do banner estar ativo e o texto TMP ter caracteres renderizados. Isso confirma a etapa de renderização/runtime da notificação; não foi guardada captura específica do banner.
- A hora informada no comprovante foi 11:29:51. O registro bruto foi `2026-12-22T17:29:51.281Z`, com acknowledgment em `17:29:51.560Z`. O fuso do cliente no instante do teste não ficou registrado; o registro bruto e o horário visual informado não coincidem sob o fuso atual do workspace, então a origem da diferença de relógio permanece pendente de investigação. Isso não altera a confirmação do ID, autoria, valor, saldos ou recibo.
- Build backend, Prisma schema e suíte completa contra PostgreSQL nativo local: **46 aprovados, 0 falhas, 0 ignorados**. A primeira execução sem `ARTIGO33_E2E_DIRECT_URL` pulou o teste de múltiplos workers; a repetição com o PostgreSQL local isolado real executou esse caso e terminou com 46/46.
- Neon Production foi verificado somente para leitura: 16 migrations aplicadas, zero pendentes. Render `/health` respondeu `ok`. Nenhuma migration, conta, saldo ou dado Production foi alterado.
- A correção publicada nesta etapa limita PIX a `BIGINT` positivo e impede overflow do saldo do destinatário dentro da transação existente. Não há mudança de cliente Unity nem migration. A publicação de backend ainda depende do push/deploy descrito no registro de continuidade.
