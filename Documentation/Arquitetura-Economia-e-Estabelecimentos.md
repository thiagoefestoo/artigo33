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

### Comércio presencial entre jogadores — QA 1.0.32

A arquitetura `PlayerTrade`/`PlayerTradeOffer`/`PlayerTradeEvent` é reutilizada; cada revisão da oferta limpa as confirmações e a liquidação transfere saldo e itens atomicamente no servidor. A UI Unity usa a interação E depois de lojas e drops e antes de veículos, oferece itens negociáveis e moeda interna, mostra as duas ofertas e recebe estados por polling autenticado. Mudanças remotas e conclusão atualizam o inventário e saldo do HUD local. O runtime com dois clientes ainda não foi validado: o login QA segue falhando. A migration `20261221000400_player_trade` permanece somente em QA conforme último estado conhecido; produção não foi tocada.

### Armazenamento pessoal — Etapa 8.14 QA

`StoragePoint` define pontos e capacidade; `StorageContainer` cria um depósito separado por personagem e ponto; `StorageItem` mantém quantidades sem reutilizar a coluna `Inventory.stored`, reservada ao estado do loadout. `StoragePermission` prepara permissões futuras, mas nesta etapa somente o proprietário acessa depósitos pessoais. `StorageOperation` é histórico e chave de idempotência. Depósito/retirada são serializáveis, bloqueiam contêiner e linhas de item/inventário, validam presença server-authoritative, propriedade, item armazenável, stack limit, slots e peso configurados. A interface in-world tem dois painéis e usa o foco/cursor central existentes. Só o tipo PERSONAL está ativo; residência, veículo, empresa, organização e acesso compartilhado são extensões futuras. QA contém o ponto `qa.personal.deposit`; nenhum item foi concedido ou transferido para dados preexistentes.
