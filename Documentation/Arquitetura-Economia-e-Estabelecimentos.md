# Arquitetura econômica e estabelecimentos do ARTIGO33

O ARTIGO33 é um RPG online multiplayer de mundo aberto com identidade, regras e particularidades próprias. Sua economia persistente integra personagens, inventário, itens, equipamentos, lojas, dinheiro, bancos, profissões, veículos, propriedades, organizações, facções e interações sociais. Não copiar marcas, interfaces, recursos protegidos ou sistemas proprietários de outros jogos.

## Administração de lojas por etapas

Estabelecimentos poderão começar administrados pelo sistema do jogo, permitindo compras e vendas quando a população ainda não sustenta negócios de jogadores. A estrutura `Store`/`StoreProduct`/`StoreOperation` separa localização e configuração do estabelecimento, itens e preços/estoque, histórico comercial. Essa separação deve permitir uma transição futura para `system-managed` ou `player-managed` preservando código/identificador, posição, catálogo, histórico, estoque e relações financeiras aplicáveis.

A implementação atual da Etapa 8.12 é QA e administrada pelo sistema: não existe propriedade por personagem, nem administração empresarial funcional. A transição futura exige regras de autorização, ownership, licenças, auditoria, financiamento e concorrência sem conceder autoridade ao cliente.

## Diretriz futura para a carreira Empresário

Jogadores autorizados da carreira Empresário poderão futuramente abrir ou adquirir lojas de conveniência, lojas virtuais de armas, roupas, calçados, supermercados, farmácias, restaurantes, oficinas mecânicas, concessionárias, lojas de acessórios/equipamentos e outros estabelecimentos. Categorias especiais devem obedecer licenças e restrições próprias da economia virtual.

Possíveis sistemas futuros, ainda não implementados: abertura e aquisição de empresas; licenciamento; estoque e reposição; preços; fornecedores e distribuição; contratação, permissões e salários; receitas, despesas, lucros e integração bancária; progressão; transferência de propriedade. Nenhuma dessas funcionalidades deve ser tratada como existente nem introduzida por esta diretriz.

## Princípios de implementação

- Manter catálogo central de itens e estabelecimentos; cada preço e estoque é configurado no estabelecimento e validado no servidor.
- Compras e vendas usam moeda/ledger existentes, operações transacionais e idempotentes, sem saldo paralelo.
- Configurações QA, development e produção permanecem separadas. Nenhuma ferramenta do Editor sincroniza produção implicitamente.
- Interfaces externas ao smartphone usam `Artigo33UiTheme`/`Artigo33WorldUi`. Interfaces aprovadas permanecem visualmente estáveis sem autorização expressa.
- Lojas inicialmente administradas pelo sistema não impedem futura propriedade de jogadores. Novas colunas/migrações só entram quando a etapa correspondente definir requisitos e validar QA.

Consulte `Etapa8.12-CatalogoComercial.md` para o estado implementado e seus limites; a classe Empresário e administração por jogadores continuam no roadmap.

## Comércio direto entre jogadores — Etapa 8.13

A arquitetura local usa `PlayerTrade`, `PlayerTradeOffer` e `PlayerTradeEvent`; o backend valida propriedade e elegibilidade do catálogo, oferta de saldo, personagens selecionados, saúde e posição server-authoritative. Ofertas têm revisão e reiniciam confirmações; a transferência financeira e de inventário ocorre em transação serializable. Negociações ativas expiram ou cancelam quando a sessão, estado ou proximidade deixam de ser elegíveis. A migration está somente em QA. A integração Unity agora possui solicitação via interação de mundo, aceitação/recusa, painel de ofertas, inventário elegível, dinheiro, revisão, confirmação bilateral, cancelamento e foco/cursor integrado ao HUD. A integração foi compilada e entregue em catálogo local QA 1.0.25; negociação entre dois clientes reais ainda não foi validada e não está aprovada para produção.
