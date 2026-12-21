# Etapa 8.10 — Catálogo Central de Itens

Data: 21/12/2026. Base: checkpoint `9f75059`. Trabalho local/QA; nenhum dado de produção foi alterado.

## Implementação

- `Item` Prisma agora mantém identidade permanente (`code`) separada das instâncias de inventário e inclui categoria/subcategoria, ícone/prefab por chave, peso, empilhamento, raridade, slot, durabilidade, capacidades, preço de referência opcional, ativo, metadados JSON e versão.
- Migration aditiva `20261221000100_item_catalog`; preserva as linhas existentes e faz backfill dos códigos pelo `asset_key` (ou código `legacy.<uuid>` quando ausente). Impõe unicidade, formatos e limites.
- GET autenticado `/inventory/catalog`; o endpoint retorna definições ativas. As operações de concessão existentes rejeitam itens inativos e respeitam o limite de empilhamento no servidor.
- Unity reutiliza `ItemDefinition`, busca o catálogo antes do loadout, associa definições pelo código e mostra a categoria da definição no Inventário existente. O smartphone não teve layout, dimensões, apps ou navegação alterados.
- Editor: `ARTIGO33 > Itens > Catálogo Central`. Permite procurar/criar/editar, validar, importar/exportar JSON e pré-visualizar referências. Sincronização é um comando explícito QA separado e não alcança produção.

## Catálogo e assets

- Definição persistente existente integrada: `test.44c.pistol_compact_east` (assetKey preservado, categoria weapon, slot hand_right, ícone/prefab existentes).
- `Unarmed` continua sendo fallback local, fora do catálogo persistente.
- As categorias configuradas incluem roupa, acessórios, calçados, mochilas, alimentos, bebidas, medicamentos, ferramentas, equipamentos, armas, documentos, chaves, materiais, produtos comerciais, diversos e especiais. Não foram inventados itens demonstração nem preços; não foram concedidos itens a personagens.
- Ícones/modelos novos para categorias futuras ainda precisam de assets em `Resources/InventoryIcons` e `Resources/InventoryModels`; lojas, drops e transferências continuam fora desta etapa.

## QA e produção

- QA (`qa-urban-profile` / `neondb`): migration aplicada por `prisma migrate deploy`; status 12/12. Sync QA fez upsert de uma definição e não alterou inventários.
- Produção (`neondb`, host configurado em `.env`): consulta somente leitura confirmou 10 migrations aplicadas e 2 pendentes (`20261220000900_urban_profile`, `20261221000100_item_catalog`). Nenhuma migration, deploy ou push em produção.
- As contas temporárias locais disponíveis responderam 401 no backend QA; nenhuma conta/personagem foi criada. Assim, autenticação e consulta do catálogo com sessão real na branch QA aguardam credenciais válidas/interação do proprietário. A rota sem token respondeu 401 em QA.
- A query Prisma de contagens adicionais via Node foi recusada (`ECONNREFUSED`); não usar isso para afirmar contagens. A migration é aditiva e o sync apenas altera definições, mas contagens exatas não foram comparadas nesta rodada.

## Validação

- Backend: build passou; testes `42 total, 41 aprovados, 0 falhas, 1 ignorado`. Ignorado: teste que requer PostgreSQL nativo com múltiplas conexões.
- Unity QA Windows x64 1.0.17: build Batchmode passou, 5 cenas; primeiro build revelou acesso `internal` entre assemblies do Editor, corrigido tornando públicos apenas os parsers de categoria/slot, e o rebuild passou.
- Launcher Publisher QA: pacote game 1.0.17, 315 arquivos; 14 hashes mudaram ante 1.0.16. RSA-PSS/SHA-256 validada, todos os blobs presentes e hashes conferidos. HTTPS local e health do backend QA responderam `ok`; nenhuma chave privada foi empacotada.
- O Launcher 1.1.2 continua aberto. A atualização dentro da interface e a apresentação do inventário em execução ainda não foram verificadas manualmente, portanto permanecem pendentes.

## Arquivos centrais

`Backend/prisma/schema.prisma`, `Backend/prisma/migrations/20261221000100_item_catalog/migration.sql`, `Backend/src/inventory.ts`, `Backend/scripts/catalog-sync-qa.cjs`, `Backend/catalog-sync/catalog.json`, testes Backend, `ItemDefinition.cs`, `ItemCatalogClient.cs`, `OnlineLoadout.cs`, `ApiClient.cs`, `PhoneInventoryApp.cs`, `ItemCatalogWindow.cs` e assets existentes da pistola/desarmado.

## Teste manual

Com Launcher QA aberto, clique **Verificar/Instalar atualização** para instalar 1.0.17 e depois **Jogar**. Entre com uma conta válida do ambiente QA, abra o smartphone (I) > Inventário e verifique o item/ícone/categoria. Não use contas de produção. Se o login falhar, interrompa e informe; não crie outra conta sem autorização.

Próximo: validar visualmente pelo Launcher; depois expandir catálogo apenas com assets e requisitos aprovados. Sem início da Etapa 8.11/9.
