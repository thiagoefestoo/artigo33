# Correção da integração Unity, backend e schema

Data: 22/12/2026  
Base: checkpoint `07a0eed`

## UUID na entrada da WorldScene

A validação de personagem selecionado no backend é `POST /characters/:id/select` com `ParseUUIDPipe`. Depois de selecionar, o Unity chama `GET /characters/:id`, `GET /progression/:characterId`, `GET /economy/:characterId` e `POST /inventory/:characterId/loadout` antes de criar o personagem local. O Unity anterior validava apenas que `CharacterData.id` não estivesse vazio, permitindo que um ID malformado vindo de uma resposta fosse usado em rotas subsequentes.

A captura preservada do erro do proprietário não está disponível nos logs locais consultáveis; portanto, o endpoint exato que devolveu `Validation failed (uuid is expected)` não foi provado nesta sessão. O cliente agora valida o UUID da lista antes de exibir personagens, normaliza IDs antes de chamar `/characters/...` e registra método/rota sanitizada quando a API devolve uma validação UUID. UUIDs são substituídos por `{uuid}`; tokens, cabeçalhos e corpo não são registrados. A próxima reprodução manual identifica a rota sem expor credenciais.

Não houve tentativa automatizada de login ou uso de credenciais do proprietário.

## Falha de inicialização em produção

O erro `this.db.worldDrop.updateMany()` em `DropsService.onModuleInit()` é causado pela implantação de backend com o modelo Prisma de drops antes da aplicação da migration `20261221000200_world_item_drops`; o processo conecta a um schema que não contém `public.world_drops`. O worker também executava chamadas periódicas sem observar rejeições.

`createApp()` agora executa uma verificação somente leitura antes de `listen()` e antes dos lifecycle hooks: confere as seis migrations necessárias, além das tabelas consumidas por perfil, catálogo, drops, lojas, negociação e armazenamento. Em caso de incompatibilidade, o startup informa migration/tabela ausente e não inicia serviços. Falhas de conexão são redigidas para não imprimir connection strings. O refresh periódico de drops agora registra apenas o tipo do erro, sem deixar uma rejeição sem tratamento.

## Validação local

- `npm.cmd run build`: aprovado.
- `npm.cmd test`: 45 aprovados, 0 reprovados, 1 ignorado; o ignorado exige servidor PostgreSQL nativo com múltiplas conexões reais.
- Os testes usam o PostgreSQL isolado PGlite do harness, não produção.
- Não foram executados Unity login, requisições autenticadas, migrations, backup, deploy, build ou publicação Stable nesta correção.

## Estado externo e bloqueios

O último estado documentado antes deste trabalho era QA com 16 migrations aplicadas e produção com 10, seis pendentes. O erro runtime de `world_drops` confirma que essa tabela não existia na conexão de produção quando o erro ocorreu; esta sessão não tem acesso administrativo seguro para confirmar o estado atual.

A credencial PostgreSQL anteriormente exposta continua sem rotação, por decisão do proprietário. Não foi reutilizada. Não há backup atual restaurável: o dump local conhecido é de 20/12/2026 e antecede as migrations pendentes. O Render não foi alterado; a consulta HTTPS ao health endpoint não ficou disponível nesta sessão. O Stable continua bloqueado pela origem HTTPS oficial e pelo acesso à chave privada correspondente à chave pública confiada pelo Launcher.

Antes de produção, o proprietário precisa rotacionar a senha da role `neondb_owner` no Neon e atualizar, sem compartilhar os valores, `DATABASE_URL` (pooled), `DIRECT_URL` (direct) e `NEON_EXPECTED_HOST` (host direct) em Render e `Backend/.env`. Depois será necessário gerar dump com a credencial nova e validar restauração isolada. Só então executar `prisma migrate deploy`, conferir checksums e tabelas, publicar o backend compatível e validar endpoints.

## Editor original

O perfil `ARTIGO33_USE_PRODUCTION_API=1` e o inicializador do Editor do checkpoint `07a0eed` permanecem. O Editor principal estava aberto na LoginScene ao verificar o processo, e nenhum login automático foi feito. O endpoint Production havia sido confirmado em runtime no registro anterior; esta alteração não modifica ambiente, scenes ou interfaces. Reproduza a falha de entrada manualmente para obter a nova rota UUID sanitizada no Console.