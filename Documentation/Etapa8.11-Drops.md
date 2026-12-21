# Etapa 8.11 — Drops, perda e recolhimento

## Implementação local e QA

- Migration aditiva `20261221000200_world_item_drops`: drops, estados, origem, expiração, posição, metadados por instância e histórico idempotente de reivindicações. Restrições SQL exigem quantidade positiva, coordenadas dentro do mundo e expiração posterior à criação.
- Backend é autoridade para drop voluntário, queda por morte confirmada, proximidade (4 m), disponibilidade, quantidade, empilhamento e expiração. Operações usam transações serializáveis com retry já existente; o primeiro claim completo vence e claims parciais ficam no histórico.
- A perda por morte é ligada somente à transição confirmada `HP > 0` para `HP = 0` em `HealthService`, na mesma transação da remoção de inventário. Repetições do mesmo `HealthEvent` não criam drops duplicados. Itens `stored` não são transportados; documentos, chaves, itens vinculados/essenciais/protegidos ficam preservados. Saldo bancário e armazenamento externo não entram na operação.
- O cliente recebe snapshots de drops próximos via WebSocket. Fallback visual local existe quando o catálogo não fornece prefab. `E` dá prioridade ao drop próximo antes da interação veicular; a coleta abre um painel local com coleta unitária/total. A ação `Soltar` fica no card existente do Inventário e pede confirmação/quantidade sem alterar a carcaça do smartphone.
- TTL padrão: 1800 s; configuração `WORLD_DROP_TTL_SECONDS`, limitada a 60–604800 s. Expiração persistente atualizada pelo backend a cada 15 s.

## Limitações que não devem ser confundidas com aprovação

- O backend ainda não tem uma fonte de dano de gameplay exposta; `damage` é serviço interno. Portanto, a transação de morte foi integrada e testada no serviço, mas não há morte de combate funcional para testar no cliente/Alpha. Não foi criado combate nem simulação de morte de produção.
- O inventário atual não armazena durabilidade/metadados individuais e não define capacidade total em peso; os campos do drop comportam metadados futuros, mas hoje usam `{}`/nulo. A coleta valida o `stackLimit` existente, sem inventar limite de carga.
- O catálogo QA atual não contém um item droppable concedido a personagens; testes usam uma fixture isolada e temporária. A coleta/drop manual real requer item elegível existente no inventário de teste.
- Persistência e fluxo transacional foram testados em PGlite (PostgreSQL embedded); o teste existente de concorrência em PostgreSQL nativo continua ignorado. A migration foi aplicada em Neon QA, mas não se criou conta/itens permanentes nem se alterou inventário de QA para demonstração.
- Não houve Play Mode manual com dois clientes nem teste visual manual do Launcher nesta execução. A nova build/catálogo ficam disponíveis para validação do proprietário.

## Estado dos ambientes

- QA `qa-urban-profile/neondb`: `20261221000200_world_item_drops` aplicada com `prisma migrate deploy`; 13 migrations aplicadas, 0 pendentes.
- Produção: consulta somente leitura confirmou 10 migrations aplicadas e 3 pendentes (Urban Profile, Item Catalog e World Drops). Nenhuma migration, deploy, push ou escrita em produção ocorreu.
- Validação automatizada final: backend `npm run build` passou; suíte `npm test` passou com 42 aprovados, 0 reprovados e 1 ignorado (concorrência nativa PostgreSQL).
- Build Unity Windows x64 QA `1.0.19` compilada no clone isolado `Builds/LauncherStable/Test/UnityProject`, sem sobrescrever a build 1.0.17. O catálogo 1.0.18 inicial foi sucedido após ajuste de agrupamento visual; o Publisher rejeita republicar uma versão idêntica, então a candidata final foi incrementada para 1.0.19. Catálogo contém 315 arquivos; assinatura RSA-PSS/SHA-256 e hashes SHA-256 foram verificados localmente.
- Launcher segue 1.1.2; backend/Launcher produção não foram publicados.
