# Etapa 8.12 — Catálogo central de lojas, compras e vendas

## Escopo e ambiente

Implementação QA local. Nenhuma migration, configuração ou dado de produção foi alterado. A branch Neon QA `qa-urban-profile/neondb` recebeu a migration aditiva `20261221000300_central_stores`; depois dela, QA ficou em 14 migrations. O último estado de produção já verificado continua sendo 10 migrations, com Urban Profile, Item Catalog e World Item Drops pendentes; a migration de lojas também está pendente. Esse número não foi reconferido nesta etapa. A branch `backup-pre-urban-profile` e o banco `a33_restore7_20261220` não foram tocados.

## Modelo e autoridade

- `Store` guarda código permanente, nome, categoria, posição, raio, estado e versão de configuração.
- `StoreProduct` liga um estabelecimento ao `Item` central e mantém preços de compra/venda independentes, estoque finito ou ilimitado, limites por operação e aprovação explícita de exceção de arbitragem.
- `StoreOperation` registra operação, personagem, estabelecimento, produto, item, direção, quantidade, preços, total, saldo/estoque posterior e vínculo à intenção idempotente `Operation`.
- Moeda reutiliza `Character.money` e os lançamentos existentes `Transaction`; valores comerciais usam reais inteiros, pois os campos financeiros existentes são `Int`. Saldo bancário não é alterado.
- O cliente não envia preço. Sessão, personagem, presença online, posição confirmada no servidor, raio, disponibilidade, quantidade, saldo, estoque e elegibilidade do item são verificados no backend. Compra/venda ocorre em uma transação serializável; o servidor retorna o resultado confirmado.
- Vendas recusam itens protegidos, vinculados/essenciais, documentos/chaves, QA-only, equipados/guardados ou sem propriedade/quantidade suficiente. Sem `arbitrageApproved`, a venda acima do preço de compra é bloqueada.

## Cliente e autoria

- `StoreInteraction` consulta estabelecimentos próximos, desenha o prompt ARTIGO33, abre Comprar/Vender com cursor liberado e suspende controles locais sem pausar o mundo. ESC fecha a loja antes do menu de sistema. A tecla E dá prioridade à loja próxima, mantendo drops e veículos conforme a cadeia existente.
- O catálogo aparece em UI preta/grafite/laranja/branca usando `Artigo33WorldUi`. Após confirmação do servidor, sincroniza o loadout/inventário e recarrega saldo, produtos e estoque. O smartphone não foi modificado.
- Unity Editor: `ARTIGO33 > Economia > Catálogo de Estabelecimentos`. Assets em `Assets/Artigo33/Resources/Economy/Stores`. Esta janela cria somente códigos QA (`qa.*`); exportação prepara JSON e sincronização executa script com destino QA fixo.
- Fixture QA `qa.convenience.test`, posição de interação `(3.5, 0, 0)`, raio 5 m, cinco produtos QA do catálogo existente. Preços/estoques são dados de demonstração, não regras da economia final. Nenhuma conta, personagem, carteira ou inventário foi alterado na sincronização. PostgreSQL local recebeu a mesma fixture, sem conceder itens.

## Validações efetivamente executadas

- `npm test` padrão: 43 aprovados, 0 reprovados, 1 ignorado (concorrência de workers exige PostgreSQL nativo).
- Suíte completa repetida contra PostgreSQL local nativo isolado `127.0.0.1:55433/artigo33_dev`: 44 aprovados, 0 reprovados, 0 ignorados. Inclui compra concorrente da última unidade, venda concorrente, idempotência, consistência de saldo/inventário/estoque e autorização; fixtures de teste são removidas pelo harness.
- `prisma validate` e `npm run build`: aprovados.
- Backend local `/health`: `ok`. Seed local do estabelecimento confirmou zero contas/personagens alterados e zero unidades concedidas.
- Unity Windows x64 Development QA 1.0.21 compilada em cinco cenas (208.489.911 bytes). Publisher publicou localmente 297 arquivos. Manifesto RSA-PSS/SHA-256 verificado com chave pública temporária, TLS validado com certificado de teste e HTTP Range retornou 206. Launcher 1.1.2 permanece.

## Limites e pendências

- Não foi feita interação visual automatizada no Unity nem clique no Launcher nesta etapa. Cursor, abrir/fechar por E/ESC, compra/venda, animação do saldo e atualização do Inventário aguardam validação manual em runtime.
- A presença remota e a localização usada para autorizar loja dependem do `WorldPresence` atual; a prova de gameplay com dois clientes reais permanece pendente.
- O catálogo não implementa capacidade/peso total de inventário, impostos, estoque administrado, proprietários, salários ou preços dinâmicos.
- Assets dos produtos QA continuam provisórios/placeholder quando não há ícone próprio; não são assets definitivos de produção.
- Não houve teste de falha de rede dentro de uma operação ao vivo em PostgreSQL remoto. Rollback atômico é coberto por transação/testes, mas falha de cliente e UI requer validação manual.
- Produção permanece sem alteração. A publicação exige aprovação visual/funcional, revisão de backup/recuperação, rotação de credenciais expostas e reconferência das migrations/allowlist/configuração Stable.

## Teste manual

1. Inicie `Builds/LauncherStable/Test/Iniciar-Ambiente-Integrado.ps1`.
2. No Launcher local, atualize para QA 1.0.21 e pressione Jogar.
3. Entre com uma conta QA já existente e carregue o personagem; aproxime-se da posição de teste `(3.5, 0, 0)` (raio 5 m).
4. Pressione E, confirme cursor, foco, abas Comprar/Vender e fechamento por botão/ESC. Uma compra requer saldo em mãos e uma venda requer um item comercial elegível no inventário.
5. Confirme saldo e inventário depois da resposta do servidor. Não use saldo de produção nem considere preços QA como definitivos.

## Diretriz econômica permanente — Empresário

As lojas podem começar administradas pelo sistema e, em etapa futura, passar para Empresários autorizados sem perder identificadores, posição, catálogo, histórico ou estoque aplicáveis. A carreira poderá contemplar abertura/aquisição, licenciamento, estoque/reposição, preços, contratação e salários, receitas/despesas/lucros, bancos, fornecedores/distribuição, progressão, permissões e transferência de propriedade. Lojas de armas virtuais e demais categorias especiais deverão obedecer licenças/restrições próprias. Nada disso foi implementado nesta etapa. Detalhes permanentes em `Arquitetura-Economia-e-Estabelecimentos.md`.
