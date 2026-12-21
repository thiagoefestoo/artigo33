# Etapa 8.13 — comércio direto entre jogadores

Base: checkpoint `7c7d508`. Entrega candidata QA 1.0.32; Launcher 1.1.2.

## Implementação

- Reutiliza a API existente em `Backend/src/player-trades.ts`, modelos Prisma e endpoints autenticados. Não foi criada migration nesta etapa. O backend valida participantes, proximidade, propriedade e elegibilidade dos itens; as ofertas são versionadas e alterações invalidam as confirmações anteriores. A liquidação reutiliza transação serializable, locks e ledger.
- A integração Unity existente usa E na prioridade loja → drop → jogador → veículo. O painel utiliza `Artigo33WorldUi`, mostra as ofertas, aceita itens e moeda interna, mantém multiplayer ativo e usa o foco/cursor já integrado ao HUD.
- Ajustes desta entrega: informa alteração remota de oferta, aceite, conclusão, expiração e cancelamento; evita confirmar duas vezes; ao fechar com uma requisição pendente, aguarda essa requisição antes de cancelar; após conclusão recarrega inventário e saldo exibido no HUD.

## Validação efetivamente executada

- `npm.cmd run build`: aprovado.
- `npm.cmd test`: 44 aprovados, 0 reprovados, 1 ignorado. O teste de trade verifica liquidação de itens e saldo e a invalidação de ambas confirmações quando a oferta muda. O ignorado exige worker PostgreSQL nativo com conexões concorrentes; não foi executado nesta sessão.
- Unity QA Windows x64 1.0.32: compilada com cinco cenas, 208.502.636 bytes. PublisherQA gerou catálogo local de 297 arquivos. Verificação: RSA-PSS/SHA-256 válida, TLS validado e Range HTTP 206.
- Não foi validado o fluxo visual/runtime com dois clientes Unity, nem a atualização instalada pelo Launcher. A autenticação QA continua retornando “e-mail ou senha inválidos”, portanto isso não é aprovação manual da negociação. A validação manual do menu ESC permanece pendente.

## Ambientes e continuidade

- QA permanece isolado. Nenhum banco, migration, Neon, Render, produção ou catálogo Stable oficial foi alterado; não foram criadas contas.
- Último estado conhecido de produção: 10 migrations aplicadas e cinco pendentes (Urban Profile, Item Catalog, World Item Drops, Central Stores e Player Trade). Reconfirmar antes de qualquer publicação.
- Para testar: manter ativo o HTTPS QA local e abrir `Builds/LauncherStable/Test/App/bin/Release/net10.0-windows/win-x64/Artigo33.Launcher.exe`; atualizar para QA 1.0.32. A negociação entre dois clientes depende de autenticação QA funcional e contas QA existentes autorizadas.
- 1.0.31 foi empacotada antes do último ajuste de atualização do saldo local; a versão final é 1.0.32 para não reutilizar um número com conteúdo diferente.
