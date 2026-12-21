# ARTIGO33 — Etapa 8.13.1

Data: 2026-12-21. Base: checkpoint `36403de`. Esta continuação não alterou produção.

## Implementação e QA

- Reutilizado o backend existente de trade. O serviço mantém estado e posição pelo WebSocket do servidor, ofertas versionadas e confirmação bilateral; a liquidação é transacional e usa inventário/ledger existentes.
- Adicionada a integração Unity `PlayerTradeInteraction` ao HUD e interação de mundo E. A interface mostra solicitação, aceitar/recusar, participantes, oferta bilateral, ícone/nome/categoria/descrição/quantidade, valor oferecido, ajuste de itens, envio, confirmação e cancelamento. Mudança de oferta retorna à revisão do servidor, que zera confirmações. ESC fecha a modal antes do menu; input/câmera são suspensos sem pausar o mundo.
- `ApiClient` trata as respostas de arrays de nearby, active e inventário. Backend agora oferece leitura autenticada do estado de uma negociação encerrada, para propagar resultado terminal ao cliente que mantinha a modal aberta.
- Backend `npm run build`: passou. A suíte foi executada contra um banco descartável no PostgreSQL local com conexões nativas: 45 testes, 45 aprovados, 0 reprovados, 0 ignorados. Incluiu o teste de múltiplas conexões; o banco temporário criado para essa execução foi removido ao final. O teste PGlite de confirmação bilateral/transferência atômica também passou.
- Unity 6000.6.1f1 compilou cinco cenas em Windows x64 QA 1.0.26 (build Development, endpoint QA). Launcher local de teste instalou e verificou a transição 1.0.22 → 1.0.24 → 1.0.25 → 1.0.26. O PublisherQA usou a chave temporária protegida fora do repo e gerou catálogo local de 297 arquivos. A verificação confirmou assinatura RSA-PSS/SHA-256, TLS local, SHA-256 e HTTP Range 206.
- O botão Jogar iniciou a build 1.0.26. Captura `Builds/LauncherStable/Test/qa-fullscreen-1.0.26.png`: tela Login em 1920×1080, sem borda, modo fullscreen, campos de email e senha vazios, rótulo QA/Development Build. A captura não demonstra autenticação.

## Autenticação e Production

- A inspeção read-only anterior encontrou a conta informada ativa em QA e Production, com hashes iguais. Nenhuma autenticação foi feita usando a senha enviada no chat. A senha deve ser rotacionada por exposição.
- `Auth.login` verifica `AlphaAccess.isAllowed(email)` antes da busca/verificação da senha e responde com a mensagem genérica de credenciais inválidas quando o convite está ausente. A mesma resposta também cobre senha incorreta/conta inativa. Não temos acesso às variáveis, logs ou deploy do Render, então a causa específica do relato não foi provada. Verificar `ALPHA_PRIVATE_MODE` e incluir somente o email do proprietário na allowlist, caso seja esse o convite, mantendo Alpha privada.
- Último status Neon confirmado: QA 15 migrations; production 10, cinco pendentes (`20261220000900_urban_profile`, `20261221000100_item_catalog`, `20261221000200_world_item_drops`, `20261221000300_central_stores`, `20261221000400_player_trade`). O branch de backup antigo permanece intacto, mas não é backup independente atual nem comprovação de restauração.
- Os SQL foram inspecionados. Não há `DROP`, `TRUNCATE` ou `DELETE`; ainda é necessário validar precondições contra dados atuais e executar backup independente restaurado antes de aplicar. Não foi aplicada migration em Production, não houve push/Render deploy, e nenhum catálogo Stable oficial foi alterado.

## Limites e passos pendentes

1. Executar casos de rejeição, timeout, concorrência, desconexão, distância e troca com duas instâncias Unity reais. O backend passou com PostgreSQL nativo isolado, mas a interface ainda não foi validada com dois clientes Unity.
2. Proprietário rotaciona a senha exposta e confirma no painel Render a allowlist privada com o convite desejado (não desligar o gate global). Digitar a senha nova somente na tela do jogo Production.
3. Criar backup independente atual e testar restauração isolada; confirmar destinos e históricos Neon outra vez.
4. Aprovar visual/funcionalmente QA; então aplicar as migrations em ordem, publicar backend, validar auth e só depois criar build Production e catálogo Stable.
5. Validar fullscreen noutras resoluções. Não foi testado em 1280×720, 2560×1440 ou ultrawide.

## Artefatos locais

- Build Unity QA: `Builds/LauncherStable/Test/UnityQA-1.0.26/Artigo33.exe`.
- Catálogo e blobs QA: `Builds/LauncherStable/Test/dist/stable/`.
- Launcher de teste usa origem HTTPS localhost com certificado/chave de teste; não é o Launcher/catálogo oficial.
- Processos do Launcher/cliente e distribuição de teste ficaram abertos para revisão local. Não autorizar firewall público; o Windows mostrou prompt de firewall para o cliente, e ele foi cancelado.
