# Etapa 8.11.1 — Validação integrada de drops

Data: 21/12/2026. Base local: checkpoint `59a18d6`. Nenhuma alteração em produção.

## QA usado

- O backend QA foi iniciado em `http://127.0.0.1:3001`; health respondeu `ok`. A distribuição HTTPS local em `https://localhost:18443/` respondeu 200. O Launcher 1.1.2 já estava aberto.
- Foi reutilizado o personagem QA existente **Jogadorteste1**, UUID `4e2caa22-f993-4c2b-946d-3c2aee0bbee5`, da conta fixa `jogadorteste1`; nenhuma conta ou personagem foi criado.
- Permanecem no inventário desse personagem cinco definições marcadas `metadata.qaOnly=true` e com descrição de placeholder: Garrafa de água (8), Alimento (6), Mochila (1), Camiseta (3) e Material comum (12). Não há ícones/modelos próprios; o cliente 1.0.19 tem fallback visual genérico para drops. Nenhum item foi concedido em produção.
- A verificação final leu exatamente cinco definições/concessões QA e encontrou zero definições ou drops `qa.integration.*` temporários.

## Provas com PostgreSQL real

Executado em `qa-urban-profile/neondb`, protegido por verificação explícita do host QA em cada script. Foram reutilizados os personagens `Jogadorteste1` (`4e2caa22-f993-4c2b-946d-3c2aee0bbee5`) e `Smoke ARTIGO33` (`3abfb91f-92b3-43d8-8bf9-8dcf31175f16`), ligados a contas distintas.

Resultado: **8 aprovados, 0 reprovados**.

1. Duas transações simultâneas receberam PIDs PostgreSQL distintos.
2. Drop voluntário retirou a quantidade da origem e repetição do mesmo request não duplicou o drop.
3. Nova leitura do serviço reconstruiu o snapshot do drop persistido no banco.
4. Outro personagem recolheu uma unidade; repetição idempotente não creditou uma segunda unidade.
5. Dois claims simultâneos disputaram a última unidade: um venceu e um foi rejeitado.
6. Drop expirado mudou para `EXPIRED` e saiu do snapshot.
7. A transição interna de HP até zero criou um drop comum, manteve documento protegido e replay do evento não duplicou o drop.
8. A leitura posterior confirmou o drop persistido de morte.

Todos os itens, drops, claims e o `HealthEvent` criados pelo harness de integração foram removidos; HP e versão de saúde do personagem secundário foram restaurados. Os cinco itens de demonstração QA acima foram mantidos intencionalmente.

Autenticação de drops sem credenciais respondeu `401 Unauthorized`. A suíte backend terminou com **42 aprovados, 0 reprovados, 1 ignorado** (teste geral de worker que exige PostgreSQL nativo descartável); a disputa real de drops foi executada separadamente no Neon QA com duas conexões PostgreSQL.

## O que ainda precisa de teste manual no jogo

Os resultados acima exercitam serviços e banco, não dois clientes Unity nem a interface. Não foram comprovados visualmente pelo operador nesta etapa: `Soltar` no app Inventário, seleção de quantidade, objeto/nome/quantidade no chão, tecla `E`, atualização da UI, reconexão de cliente e coleta simultânea visual entre dois clientes. O cliente 1.0.19 contém essas rotas/interações, mas isso não substitui Play Mode/validação manual. Para morte, não há uma fonte autoritativa de dano de gameplay: só foi exercitado o `HealthService` interno, sem introduzir mecanismo de teste em produção.

## Versões, migrations e produção

- Build QA existente: **1.0.19**. Launcher: **1.1.2**. Nenhum código Unity ou Launcher mudou, então não foi gerada 1.0.20 nem alterado/reassinado o catálogo. Os itens e suas definições chegam do backend e o fallback de drop já existe no cliente 1.0.19.
- Migration QA `20261221000200_world_item_drops`: QA permanece em **13 aplicadas, 0 pendentes**, confirmadas por leitura direta e pooled.
- `node scripts/neon.cjs check` no `Backend/.env` foi somente leitura: produção acessível, **10 aplicadas, 3 pendentes** (Urban Profile, Item Catalog e World Item Drops), sem divergência indicada pelo checker. Não houve migration, escrita, deploy ou push em produção.
- Bloqueios já registrados seguem: rotação da credencial PostgreSQL anteriormente exposta, ativação/verificação da allowlist da Alpha no Render e distribuição Stable oficial com HTTPS/chave de assinatura definitivas. O fluxo por cliente real em dois PCs ainda não foi validado.

## Reproduzir a preparação/testes QA

- `Backend/scripts/seed-drops-qa.cjs <character-uuid>` provisiona de forma idempotente somente os cinco itens de demonstração QA para o UUID selecionado e recusa qualquer host que não seja a branch QA confirmada.
- `Backend/scripts/drops-qa-live.cjs` roda os oito testes temporários acima e limpa somente os IDs e códigos exclusivos que cria.
- `Backend/scripts/verify-drops-qa.cjs` confirma as cinco definições/concessões e ausência dos fixtures temporários.
- Os scripts exigem `Backend/.env.qa`, não imprimem URLs/credenciais e não possuem fallback para produção.

## Passos para validação manual

1. Execute `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1` se o Launcher/backend não estiverem abertos.
2. No Launcher QA 1.1.2, abra **Jogar** (catálogo permanece na 1.0.19).
3. Entre pela autenticação existente da conta QA `jogadorteste1` e escolha **Jogadorteste1**; não crie conta/personagem.
4. Abra o smartphone (`I`) → Inventário. Escolha, por exemplo, `Material comum (QA placeholder)`, use **Soltar**, informe uma quantidade menor que 12 e confirme.
5. Verifique o inventário reduzido, aproxime do drop e use `E`; recolha uma unidade e depois o restante. Confirme o nome/quantidade no mundo e o inventário após fechar/reabrir a tela.
6. Para testar outro jogador visualmente, use a segunda conta/personagem QA existente em uma segunda instância Windows, com perfil Launcher/jogo independente; não reutilize a sessão do primeiro cliente.

Interação visual, segunda instância real, desconexão/reconexão e morte jogável precisam ser marcadas pelo proprietário somente após observação direta.
