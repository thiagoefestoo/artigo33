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
## Consolidação Production — preparo sem escrita

A revisão SQL local das seis migrations não encontrou `DROP`, `TRUNCATE`, `DELETE FROM` ou remoção de coluna/constraint. Os SHA-256 dos arquivos locais foram calculados, mas não comparados de novo ao histórico remoto por não reutilizar a credencial antiga. O último `neon:check` registrado havia confirmado correspondência dos dez checksums então aplicados e seis migrations pendentes; isso não é uma conferência atual.

Os scripts `Tools/Backup-Artigo33-Production.ps1` e `Tools/Restore-Verify-Artigo33-Production.ps1` passaram pelo parser PowerShell (zero erros). O primeiro requer `-ConfirmCredentialRotated`, valida destino Production/neondb/TLS, chama `pg_dump` com argumentos separados e suprime a saída do cliente. O segundo aceita somente destino local loopback `a33_restore_verify_*` e restaura em transação única. Não há backup novo nem restauração desta execução. As ferramentas `pg_dump`, `pg_restore` e `psql` existem no projeto; disponibilidade de um servidor PostgreSQL nativo local não foi confirmada.

### Passos após intervenção do proprietário

1. No Neon Console, projeto `artigo33` → branch `production` → database `neondb` → role `neondb_owner` → reset da senha. Não enviar a senha no chat.
2. Em **Connect**, selecionar essa mesma branch/database/role. No Render Dashboard → serviço `artigo33` → **Environment**, atualizar `DATABASE_URL` com a URL pooled, `DIRECT_URL` com a URL direta e `NEON_EXPECTED_HOST` com o host direto. Atualizar os mesmos valores em `Backend/.env` local. Ambos URLs devem exigir TLS.
3. Executar `npm.cmd run neon:check` em `Backend/` para conferir destino e histórico sem aplicar migration.
4. Executar `Tools/Backup-Artigo33-Production.ps1 -ConfirmCredentialRotated`; guardar o SHA-256 exibido. Restaurar em um PostgreSQL nativo local descartável chamado `a33_restore_verify_<sufixo>` configurando `ARTIGO33_RESTORE_VERIFY_URL` só no processo e executar `Tools/Restore-Verify-Artigo33-Production.ps1 -DumpPath <caminho-do-dump>`. A base de verificação deve ser nova e vazia.
5. Restaurar uma cópia QA/local a partir do dump e ensaiar as seis migrations na cópia isolada, validar checksum, Prisma status, dados e testes. Não apontar esse ensaio a Production.
6. Confirmados backup e ensaio, executar `npm.cmd run neon:deploy` com a conexão direta Production atualizada. O comando confere histórico/checksums antes, chama `prisma migrate deploy` e verifica completude depois. Só então publicar backend compatível no Render e confirmar health/rotas.

A senha anteriormente exposta permanece sem rotação por decisão anterior do proprietário; portanto, os passos 3–6 estão bloqueados. A origem Stable (`Launcher/App/origin.txt`) está vazia e a chave privada Stable correspondente à chave pública confiada pelo Launcher não está disponível neste workspace. Não gerar/substituir chaves nem desabilitar assinatura. Para liberar Stable, restaurar o origin HTTPS oficial e localizar a chave privada legítima no cofre do proprietário, sem transferi-la pelo chat.

A conta e os dados do proprietário não foram usados em testes. O Editor está aberto na LoginScene para autenticação manual. Após o Unity recompilar os scripts alterados, reproduzir o carregamento e, se reaparecer, copiar apenas a linha sanitizada `API UUID validation failed: METHOD /route/{uuid} status=...` do Console. A seleção e o endpoint de progresso/economia/loadout ainda não foram exercitados manualmente nesta sessão.
## Consolidação executada em Production (22/12/2026)

- A conexão local foi validada antes da escrita: endpoint direto e pooled acessíveis, database `neondb`, role confirmada por configuração local e TLS ativo. Não registrar URL/host de conexão ou senha no relatório.
- Backup: `Backend/.local/production-backups/artigo33-production-20261222-011736.dump`, 59.009 bytes, SHA-256 `FFC9CED407E4B309788107C0442A60EA242C2BA1D2F72E8B09EA9F760F720B5B`. `pg_restore --list` passou com 114 entradas. Restore real concluído numa instância PostgreSQL 18.7 loopback descartável e base vazia; o script confirmou 10 migrations e 18 tabelas. Instância e base foram encerradas/removidas; dump preservado.
- Snapshot pre-migration e restore coincidiram nos dados centrais: 3 users, 2 characters, 1 inventory row, 2 bank accounts, 0 transactions, 1 world vehicle, 0 XP history, 10 migrations; demais tabelas persistentes consultadas também coincidiram.
- Ensaio das seis migrations na cópia restaurada: `prisma migrate deploy` passou; `migrate status` 16/16; `world_drops` presente. Pré-flight de schema do backend passou nessa cópia.
- `npm.cmd run build`, `npm.cmd run schema:validate` e `npm.cmd test`: passaram; teste total 45 aprovado, 0 falhos, 1 ignorado (PostgreSQL nativo multi-connection).
- Production recebeu, via `npm.cmd run neon:deploy`, na ordem: `20261220000900_urban_profile`, `20261221000100_item_catalog`, `20261221000200_world_item_drops`, `20261221000300_central_stores`, `20261221000400_player_trade`, `20261221000500_personal_storage`. Verificação posterior: 16 migrations aplicadas, 0 pendentes, os seis checksums conferidos e preflight completo aprovado.
- Contagens Production pós-migration das 16 tabelas preexistentes permaneceram `3,88,2,0,0,0,0,2,2,0,1,0,0,0,1,0`; as tabelas novas de drops, lojas, negociação e depósitos estão vazias (0). Nenhuma conta, personagem, inventário, saldo, veículo ou progressão foi removida ou alterada pelas migrations.
- O deploy Render ainda precisa publicar o commit backend local consolidado. Até a validação pós-deploy, não considerar o serviço atualizado.
### Atualizacao apos publicacao Git (22/12/2026)

- O branch `main` remoto era ancestral do checkpoint local; push fast-forward concluido de `a34a90e` para `d3dff4b`, sem force push. Dois arquivos untracked preexistentes foram preservados e nao enviados.
- `render.yaml` define `autoDeployTrigger: "off"`; portanto, o push nao prova nem aciona deploy automatico. Health HTTPS respondeu `ok`; chamada GET sem autenticacao a nova rota de armazenamento respondeu `401`, indicando que a rota esta ativa. O SHA de deploy do Render nao e exposto por esses endpoints e nao ha CLI/token de Render local. Para confirmar o SHA, usar o painel do Render e executar Manual Deploy > Deploy latest commit se o historico nao mostrar `d3dff4b` como Live.
- Health positivo e rota ativa validam servico e tabela de usuarios, mas nao substituem a confirmacao do SHA exato no painel nem teste de autenticacao com credenciais digitadas pelo proprietario.
- O Editor Unity original segue em Play Mode na LoginScene; log runtime reportou 1920x1080, Screen Space Overlay, canvas scale 1, pixel-perfect ligado, render scale 1 e sem render texture/resolucao dinamica. O proprietario deve autenticar manualmente. Nenhuma chamada autenticada ou modificacao de conta/personagem foi feita.
- A causa exata do antigo `Validation failed (uuid is expected)` permanece sem comprovacao: nao ha registro da rota/parametro reproduzidos. O cliente valida GUID de personagem antes de montar rotas e, quando a API retorna erro UUID, registra metodo e rota com GUIDs redigidos (`{uuid}`), sem corpo/token. Se reaparecer apos login manual, capturar somente essa linha sanitizada do Console.