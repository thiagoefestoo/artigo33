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

PlayerSettings já marcava resolução nativa e `FullScreenWindow`, mas `WorldSystemMenu.Bind()` reaplicava `A33.Settings.Fullscreen`, Width e Height salvos, podendo converter para janela ao entrar em WorldScene. A correção remove essa restauração antiga: a inicialização usa fullscreen nativo e só o controle de vídeo da sessão atual pode alternar. Há build QA local 1.0.23 recém-compilada, sem validação visual em monitores 1280x720, 1920x1080, 2560x1440 ou ultrawide. A compilação batch terminou com mensagem de sucesso; precisa teste manual de runtime.

## Autenticação

Build 1.0.22 é Development e seleciona QA por `Debug.isDebugBuild`; API Production é `https://artigo33.onrender.com`. O cliente mantém resposta genérica para credencial inválida e Alpha fora da allowlist. Como o email também existe em QA e ambos os hashes são iguais, a troca de ambiente não explica divergência de senha. A allowlist atual do Render não foi consultada, e a senha não foi repetida em pedido HTTP nesta sessão. O Launcher Stable oficial não deve apontar para QA.

## Publicação permanente

Implementar localmente → testes automatizados → QA isolado → corrigir → aprovação manual necessária → checar compatibilidade de migração, backup restaurável e rollback → migrations aprovadas em produção → backend compatível → validar auth/serviços → build Production sem `Development Build` e sem localhost → manifestos RSA-PSS/SHA-256 e hashes → publicar objetos e depois índices Stable atomicamente → validar instalação/atualização pelo Launcher → checkpoint/documentação. Não publicar com falha crítica, UI/trade incompleto, allowlist desconhecida, credencial exposta ou migration de segurança não revisada.

## Pendências para a próxima continuação

1. Implementar a UI Unity do comércio de jogador integrada às interações/foco existentes e sem tocar smartphone/ESC.
2. Adicionar testes para convite recusado, concorrência, versão desatualizada, tentativa de saldo/item duplicado, expiração e cancelamento; validar no PostgreSQL QA multi-conexão.
3. Confirmar a criação do contexto de autenticação (Login QA vs Production) no Launcher e no cliente com teste seguro sem compartilhar senha. O proprietário deve rotacionar a senha de teste porque a publicou no chat.
4. Confirmar no painel Render `ALPHA_PRIVATE_MODE` e allowlist sem listar seus valores; validar login permitido e não convidado.
5. Antes de Production: backup independente e restauração, revisar/aplicar as quatro migrations antigas e a de trade em QA/Production conforme aprovação; publicar backend primeiro; validar conta existente e só então Release/Stable. A publicação está bloqueada por migration pendente, allowlist/credencial, UI trade incompleta e ausência de aprovação da etapa atual.
6. Empacotar 1.0.23 apenas depois da interface funcionar, validar fullscreen em runtime e testar Launcher/catálogo QA. Nenhum catálogo foi atualizado nesta continuação.