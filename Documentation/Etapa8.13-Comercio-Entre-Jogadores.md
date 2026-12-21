# Etapa 8.13 — Comércio entre jogadores e fullscreen

## Estado desta continuação (21/12/2026)

- Base local: checkpoint inicial `8596234`; nenhuma alteração foi publicada em Git remoto, Render ou produção Neon.
- QA `qa-urban-profile/neondb`: foi validada com 14 migrações e recebeu apenas a migration aditiva `20261221000400_player_trade`, totalizando 15. As contas/personagens e fixtures existentes não foram alterados por essa migração.
- Production `production/neondb`: leitura somente. Foram confirmadas 10 migrações concluídas: `20261211000100_initial`, `20261211000200_password_recovery`, `20261211000300_operations`, `20261219000100_online_loadout`, `20261219000200_vehicle_seats`, `20261220000100_character_persistence`, `20261220000200_dice_rolls`, `20261220000300_character_health`, `20261220000700_bostil_bank`, `20261220000800_bb_lifetime_grants`. Permanecem pendentes Urban Profile, Item Catalog, World Item Drops, Central Stores e Player Trade. Não houve `migrate deploy` em production.
- A branch `backup-pre-urban-profile` foi consultada somente em leitura; conserva 10 migrations e não foi alterada. É um branch point-in-time do Neon, não substitui backup independente/restauração validada.
- A conta QA/Production consultada existe e está ativa nos dois bancos, com um personagem em production. O hash armazenado para o endereço fornecido é idêntico entre os ambientes, sem revelar hash/PII. Isso exclui diferença entre as cópias da credencial como causa, mas não comprova a senha digitada nem a allowlist ativa do Render.
- Render `GET /health` retornou `ok`; isso não valida autenticação, versão do deploy, allowlist ou schema compatível.

## Trade server-side

Foi adicionada a base persistente de negociações na migration QA: solicitação com timeout, estados versionados, ofertas de dinheiro/itens, dois registros de confirmação por versão, trilha de eventos, consultas autenticadas e liquidação serializable. A proximidade vem das posições mantidas no WebSocket do servidor; a API não recebe coordenadas do cliente. Mudança de oferta limpa ambas as confirmações. Um ciclo do servidor cancela negociação expirada, distante ou cujo participante saiu/morreu/trocou personagem. A liquidação revalida saldo, propriedade, transferibilidade, proteção, quantidade, loadout e limite de stack dentro da transação e usa o ledger já existente.

**Limite desta entrega:** não existe ainda interface Unity para solicitar/aceitar, editar ofertas e confirmar; portanto o jogador não consegue usar o sistema no cliente e não há validação de duas instâncias Unity. O backend passou pelo teste de fluxo bilateral com fixture e posição controlada, mas não por multiplayer real. Não distribuir/publicar como funcionalidade concluída.

## Fullscreen

PlayerSettings marca resolução nativa e `FullScreenWindow`; `FullscreenStartup` aplica esse modo antes do splash e `WorldSystemMenu.Bind()` não reaplica preferências de janela antigas. A build QA 1.0.25 foi iniciada pelo Launcher de teste e renderizou a tela de login em 1920x1080 sem moldura de janela, com campos vazios. Outras resoluções e ultrawide não foram testadas.

## Autenticação

Build 1.0.22 é Development e seleciona QA por `Debug.isDebugBuild`; API Production é `https://artigo33.onrender.com`. O cliente mantém resposta genérica para credencial inválida e Alpha fora da allowlist. Como o email também existe em QA e ambos os hashes são iguais, a troca de ambiente não explica divergência de senha. A allowlist atual do Render não foi consultada, e a senha não foi repetida em pedido HTTP nesta sessão. O Launcher Stable oficial não deve apontar para QA.

## Publicação permanente

Implementar localmente → testes automatizados → QA isolado → corrigir → aprovação manual necessária → checar compatibilidade de migração, backup restaurável e rollback → migrations aprovadas em produção → backend compatível → validar auth/serviços → build Production sem `Development Build` e sem localhost → manifestos RSA-PSS/SHA-256 e hashes → publicar objetos e depois índices Stable atomicamente → validar instalação/atualização pelo Launcher → checkpoint/documentação. Não publicar com falha crítica, UI/trade incompleto, allowlist desconhecida, credencial exposta ou migration de segurança não revisada.

## Estado da continuação 8.13.1

- O backend foi recompilado. A suíte foi executada contra banco descartável no PostgreSQL local, incluindo o caso nativo de múltiplas conexões: 45 aprovados, 0 falhas e 0 ignorados. O banco de teste foi removido após a execução. O teste de negociação bilateral, versionada e atômica passou.
- Implementada a UI cliente `PlayerTradeInteraction`: interação E depois de loja/drop, solicitação e resposta, painel bilateral, itens elegíveis, ajuste de unidades, dinheiro, envio de oferta, revisão/confirm/cancel, atualização por polling e fechamento ESC. HUD dá prioridade à modal de trade; a abertura/fechamento suspende input e controla cursor/câmera. O Design System foi reutilizado. Dois clientes Unity, reconexão e estados de oferta no runtime ainda não foram exercitados. Concorrência do backend/PostgreSQL nativo passou na suíte local isolada.
- Unity QA 1.0.25 compilada (5 cenas) e empacotada em catálogo local assinado. A cópia de teste do Launcher avançou 1.0.22 → 1.0.24 → 1.0.25, validou SHA-256 e foi iniciada pelo botão Jogar. TLS do catálogo e HTTP Range 206 passaram. A imagem `Builds/LauncherStable/Test/qa-fullscreen-1.0.25.png` registra fullscreen/login, mas também a marca Development Build esperada para QA.
- A versão final QA desta continuação é 1.0.26: a UI cliente foi ajustada para não tomar foco enquanto smartphone/loja/drop/menu já estiver ativo, e foi compilada, assinada e instalada incrementalmente a partir de 1.0.25. Launcher mostra “Instalação verificada”; captura em `Builds/LauncherStable/Test/qa-fullscreen-1.0.26.png` mostra login fullscreen e QA.
- Produção mantém o último estado confirmado de 10 migrations; QA 15. Pendente em produção: Urban Profile, Item Catalog, World Item Drops, Central Stores e Player Trade. SQL foi inspecionado: não há DROP/TRUNCATE/DELETE; são alterações/estruturas aditivas e FKs, mas a publicação ainda exige verificar precondições dos dados e testes/restauração, principalmente Item Catalog.
- Render `/health` respondeu `ok` na inspeção anterior. Não foi possível observar variáveis de ambiente, allowlist, logs de autenticação nem o deploy atual. Código do backend verifica Alpha allowlist antes da comparação de senha e devolve a mesma resposta genérica; portanto conta ativa/hash equivalente não determina se foi permitida no Render. Nenhum login foi feito com a senha exposta no chat.
- Sem backup independente recente com restauração validada, sem confirmação da allowlist e com a senha compartilhada no chat, não foram aplicadas migrations, feito push/deploy, criada build Production ou alterado Stable oficial. A conta deve ter a senha rotacionada; a allowlist deve incluir o e-mail convidado individualmente no Render.

## Pendências para concluir antes de Production

1. Reutilizar o PostgreSQL nativo isolado (duas conexões) para desbloquear o teste ignorado; testar API/WS com dois clientes Unity reais, incluindo oferta bilateral, mudança de versão, desconexão, distância e prevenção de duplicação. Revisão visual em outros monitores também pendente.
2. Rotacionar a senha compartilhada no chat. No painel Render, verificar que `ALPHA_PRIVATE_MODE` está na configuração pretendida e incluir apenas o e-mail convidado na variável de allowlist; não desligar a proteção global. Depois, proprietário digita a nova senha somente no jogo Production.
3. Fazer backup atual independente e restauração completa em ambiente isolado; confirmar point-in-time e contas/characters sem modificar o backup antigo. Revalidar destino/schema/checagem antes de toda migration.
4. Aplicar a sequência de cinco migrations em QA/Production somente após evidência de restauração e precondições; publicar backend compatível, validar produção, gerar build Production sem Development Build/QA/localhost e assinar/publicar catálogo Stable definitivo. Infraestrutura de publicação e assinatura oficial não foi configurada aqui.
5. Catálogo atual 1.0.26 é somente ambiente local QA, em `Builds/LauncherStable/Test/dist`; não está disponível pela internet nem pelo Launcher oficial.
