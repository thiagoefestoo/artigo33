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
