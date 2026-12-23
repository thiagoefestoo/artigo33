# Roadmap — Alpha privada do Artigo33

Atualizado em 21/12/2026. A Alpha online continua bloqueada até os itens de segurança e validação multiplayer abaixo serem resolvidos. A Etapa 8.7 não publica serviços nem arquivos.

## Feito nesta Etapa 8.7

- Corrigida a prévia vazia da seleção: o manequim só é mostrado quando a API retorna um personagem selecionável; o estado vazio informa “Você ainda não possui um personagem” e mantém Criar personagem disponível.
- O Plane antes criado durante `HUDController.SpawnLocalPlayer()` agora é persistente na `WorldScene`, em `(0,0,0)`, escala `(12,1,12)`, com MeshRenderer e MeshCollider. A criação runtime foi removida para impedir duplicação.
- Unity 6.6 recompilou os scripts sem erro reportado. A WorldScene está aberta, fora do Play Mode, enquadrada na Scene View.
- `GET https://artigo33.onrender.com/health` respondeu `ok`; esse endpoint consulta conexão e acesso básico à tabela de usuários.
- O backend tem agora `ALPHA_PRIVATE_MODE` e `ALPHA_ALLOWED_EMAILS`. Com modo privado ligado, só e-mails convidados podem registrar/autenticar; access tokens e refresh tokens também são verificados e famílias de sessão não autorizadas são revogadas. Sem allowlist, o servidor não inicia. A configuração ainda não foi ativada no Render.
- Build do backend e suíte PGlite passaram: 40 aprovados, 0 reprovados, 1 ignorado (teste que exige PostgreSQL descartável nativo).
- Uma tentativa WSS sem credenciais expirou em 12 s; WSS permanece sem confirmação. Não foi criada sessão, nem transmitido dado de usuário.

## Bloqueadores da Alpha privada

1. Rotacionar a credencial PostgreSQL anteriormente exposta no Neon e atualizar `DATABASE_URL`/`DIRECT_URL` no Render. O proprietário precisa acessar o painel; não repetir o valor da credencial.
2. Confirmar a identidade da branch apontada pelo `Backend/.env` e o estado da migração `20261220000900_urban_profile`. A chave de gestão Neon disponível falhou autenticação; nenhum dado foi alterado.
3. Fazer backup do banco oficial, testar a restauração isolada e validar as migrações antes de qualquer deploy.
4. Configurar `ALPHA_PRIVATE_MODE=true` e uma lista restrita de `ALPHA_ALLOWED_EMAILS` no Render, incluindo apenas convidados aprovados. Confirmar a recusa de cadastro e login de endereços fora da lista antes de convidar jogadores.
5. Validar com dois clientes reais movimento, rotação, desconexão, reconexão e persistência. Presença recíproca anterior não prova sincronização de movimento.
6. Preparar distribuição Stable segura: origem HTTPS permanente, chaves RSA de produção, assinatura Authenticode e validação de atualização/rollback em catálogo da Alpha.

## Pendências de release e condicionais

- Docker e o teste PostgreSQL nativo ignorado permanecem pendentes. Docker é necessário para validar deploy reprodutível se Render usar o Dockerfile; o health atual não revela o método de build.
- Inno Setup não está instalado. Um Launcher portátil assinado pode servir em uma entrega privada controlada, mas o instalador tradicional continua pendente.
- Development e Stable compartilham o código Unity, mas o Development local não está efetivamente isolado enquanto o seu `Backend/.env` apontar para um Neon remoto sem branch identificada. Não usar o processo atual para testes de escrita até o destino ser esclarecido e um banco isolado estar disponível.

## Distribuição de arquivos recomendada

Cloudflare R2 é compatível com o fluxo do Publisher/Launcher: objeto estático HTTPS, blobs por SHA-256, manifesto/índice assinado e GET por faixa para retomar downloads. Use bucket privado durante preparação; depois conecte um domínio próprio e exponha somente leitura pública. Evite `r2.dev` para produção, pois é URL de desenvolvimento e sofre rate limit. O Launcher atual não envia token de acesso ao host; portanto, links de distribuição serão acessíveis a qualquer pessoa que os obtenha. Allowlist do backend protege contas/jogabilidade, não downloads. Para proteger os próprios arquivos da Alpha, será necessária autenticação de downloads no Launcher ou entrega manual controlada.

## Retomada 8.8.1 — resultado QA

- A nova chave Neon autenticou. Branches production/backup/QA e seus endpoints foram identificados; QA e backup derivam de production. `.env.qa` aponta somente à QA e é ignorado pelo Git.
- Antes de migrar: production, QA e backup tinham as mesmas 10 migrations/checksums, 18 tabelas e contagens. Backup segue intacto.
- `20261220000900_urban_profile` foi aplicada somente à QA. Status 11/11, checksum correto, dados existentes preservados, padrões confirmados nos dois personagens. Build passou; suíte 40/0/1 ignorado; `neon:verify` e smoke HTTP QA passaram.
- Conta/credencial de teste local não coincide com usuários QA; nenhum login/conta foi criado. A autenticação HTTP e o Meu Perfil autenticado aguardam autorização de fixture temporário ou validação manual.
- Production não foi migrada nem o Render alterado: aguardam rotação confirmada da credencial PostgreSQL exposta e ativação da allowlist no Render. Build Stable/distribuição também aguardam origem HTTPS e chave pública oficial.
- Detalhes em `Documentation/Etapa8.8.1-QA-Neon.md`.

## 8.8.2 — Launcher QA local

- Fluxo HTTP/PostgreSQL real QA passou com uma conta/personagem temporários e limpeza seletiva concluída. Nenhum dado preexistente foi alterado.
- Build Unity Development QA Windows x64 e pacote local 1.0.9 foram gerados a partir do projeto principal sincronizado, endpoint apenas loopback para backend conectado à QA. Launcher 1.1.2 permanece aberto em distribuição HTTPS local. A instalação/atualização pelo botão e os fluxos in-game ainda precisam do teste manual do proprietário.
- Pendências críticas de production permanecem: rotação confirmada da senha PostgreSQL exposta, ativar allowlist no Render, migrar schema 10→11 e publicar backend. Stable oficial aguarda origem HTTPS e chave pública válida.
- Altare fica registrada como infraestrutura futura; nenhum serviço/custo foi contratado. Render/Neon permanecem temporários para desenvolvimento e QA. Ver `Documentation/Etapa8.8.2-TesteLocal-QA.md`.

## Continuidade após aprovação manual

- O proprietário aprovou na QA 1.0.9 atualização 1.0.8→1.0.9, SHA-256, instalação pelo Launcher, abertura, autenticação e seleção de personagem. Não extrapolar essa aprovação para entrada na cidade ou multiplayer.
- Corrigida a identidade da build na tela de login: versão runtime e rótulo QA/Development ou Production. Build QA 1.0.10 e catálogo assinado foram gerados; ainda falta o proprietário atualizar/abrir 1.0.10 pelo Launcher e validar entrada na WorldScene.
- O roadmap existente não define uma nova etapa de gameplay após 8.8.2. Próxima sequência registrada: confirmar 1.0.10 pelo Launcher; validar transição/erro e reconexão; depois fechar os bloqueadores de publicação. Isso não inicia a Etapa 9.

Preço R2 Standard em 21/12/2026: 10 GB-mês, 1 milhão de operações Class A e 10 milhões Class B grátis por mês; egress direto é gratuito. Acima da franquia: $0,015/GB-mês, $4,50/milhão Class A e $0,36/milhão Class B. Nova assinatura pay-as-you-go iniciada a partir de 01/01/2027 terá armazenamento a $0,0185/GB-mês. Não inclui eventual custo de domínio. Nenhum serviço foi contratado.

Procedimento após autorizações: (1) proprietário confirma domínio e configura bucket/domínio HTTPS/TLS; (2) Publisher recebe credencial de escrita limitada ao bucket em armazenamento local seguro e envia blobs imutáveis e manifesto assinado; (3) valida downloads e HTTP Range pelo domínio HTTPS; (4) publica `stable/game.json` atomicamente por último; (5) Launcher verifica assinatura e hashes; (6) rollback aponta para índice/versão anterior sem remover blobs históricos.
- Não publicar no Render, alterar o Neon, aplicar migrações, distribuir o Launcher ou realizar push sem autorização final específica.

## 8.9 — menu de sessão e inventário no smartphone (QA local)

- Aprovado pelo proprietário para implementação; não é uma nova etapa 9.
- Código local: menu ESC não pausável com confirmação de retorno à seleção, logout e saída; controles de vídeo, gráficos, áudio geral e sensibilidade; categorias de gameplay/controles exibem claramente quando não há opção funcional existente.
- O shell/home e os demais apps do smartphone não foram alterados. A tela existente de Inventário recebeu uma seção de equipamentos limitada ao único slot real (arma na mão direita), ícone vindo do `ItemDefinition` quando existe e mensagens após confirmação do loadout já existente.
- Build QA candidata 1.0.12 em validação pelo Launcher local; ver `Documentation/Etapa8.9-Continuidade.md` para os resultados efetivos e bloqueios.
- Lojas, catálogo comercial e drops/recolhimento online permanecem fora do escopo implementado: não foram encontrados endpoints/regras de servidor ou dados de preço/objetos compartilhados que autorizem operações confiáveis. Não apresentar UI que simule compra, drop ou coleta.

## 8.9.1 — organização visual do Inventário

- Os cards internos agora usam `VerticalLayoutGroup`, `HorizontalLayoutGroup`, `LayoutElement`, `ContentSizeFitter`, `ScrollRect` e `RectMask2D`; ícone e detalhes ficam em colunas separadas e os botões em uma linha inferior. A lista não limita a três itens por página.
- Nomes e descrições quebram linha dentro de limites; texto que exceda o limite é truncado. As abas usam largura ajustada e truncamento compatível com a fonte TMP existente (sem depender do caractere Ellipsis ausente).
- Probe in-memory no Unity QA passou com 12 itens temporários: 9 disponíveis, 3 guardados, nomes/descrições curtos e longos, scroll, abas e verificação de sobreposição das linhas. Fixtures e chaves de PlayerPrefs únicas foram removidas no `finally`.
- Build QA 1.0.14 compilada; catálogo HTTPS local assinado. O hash do `Artigo33.exe` atual coincide com o registro do manifesto e os blobs do catálogo estão disponíveis.
- Ainda não foi feita atualização/interação manual pelo Launcher nem validação visual do app em janela/tela cheia nas resoluções solicitadas. O teste de geometria do smartphone que falhou anteriormente permanece uma falha preexistente e não foi alterado.
- Nenhuma cena, modelo, animação, home ou outro app do smartphone foi modificado. Detalhes em `Documentation/Etapa8.9.1-Continuidade.md`.

## 8.9.2 — login obrigatório por execução (QA local)

- Causa identificada: o cliente gravava refresh token DPAPI em `persistentDataPath`, e o bootstrap da LoginScene restaurava a sessão e abria a seleção automaticamente.
- O token manager agora descarta arquivos legados de sessão sem restaurá-los, mantém tokens só em memória durante o processo e preserva renovação enquanto a execução está ativa. E-mail, usuário de cadastro e senha são limpos ao iniciar a tela. Abertura direta da seleção/criação/WorldScene sem sessão local é desviada ao login; o servidor continua validando toda requisição.
- Desconectar já fazia logout e limpeza; Sair agora também tenta revogar a sessão no servidor e sempre limpa a memória antes de fechar.
- Estado read-only confirmado em Neon: QA `qa-urban-profile`, 11 migrations e Urban Profile aplicado; production, 10 migrations e Urban Profile ausente. Nenhuma migration ou publicação em produção foi feita. Contagens e testes estão em `Documentation/Etapa8.9.2-Continuidade.md`.
- Build QA 1.0.15 compilada e catálogo local HTTPS assinado; atualização interativa pelo Launcher ainda depende do teste manual.

## 8.9.3 — escala realista do personagem (QA local)

- Normalização adulta centralizada em 1,78 m; capsule local acompanha a mesma altura e raio 0,30 m. A escala uniforme do modelo reduziu 1,11%, de 1,80 m para 1,78 m. Não foi detectada escala duplicada e o Polo não foi redimensionado.
- Build QA 1.0.16 compilada em cinco cenas e pacote assinado (315 arquivos) publicado apenas no catálogo HTTPS de teste; Launcher 1.1.2 e backend QA preservados.
- Auditoria Unity registrou personagem `1,067×1,780×0,446 m` e Polo `1,964×1,590×4,079 m`. Play Mode, entrada no veículo e avaliações multiplayer aguardam teste manual; detalhes em `Documentation/Etapa8.9.3-Continuidade.md`.
- Próxima evolução: Etapa 8.10 — Catálogo Central de Itens, bloqueada até aprovação visual do proprietário. Não iniciada.


## Etapa 8.10 — Catálogo Central de Itens (QA)

- Implementação local concluída; QA qa-urban-profile está em 12/12 migrations, com catálogo autenticado e integração ao ItemDefinition/Inventário.
- Build Windows x64 QA 1.0.17 e manifesto QA assinado preparados. Publisher validou 315 arquivos e 14 mudanças; Launcher 1.1.2 permanece. Instalação dessa versão pelo botão do Launcher aguarda confirmação manual.
- Produção permanece intacta em 10/12 migrations; Urban Profile e catálogo pendem. Nenhum deploy ou push foi feito.
- Acesso autenticado ao catálogo na QA aguarda credenciais de QA válidas: fixtures locais retornaram 401; nenhuma conta foi criada. PostgreSQL nativo multi-conexão permanece ignorado.
- Detalhes e limites: Documentation/Etapa8.10-CatalogoCentral.md.

## Etapa 8.11 — Drops e recolhimento (QA)

- Backend e cliente QA implementam drops persistentes autoritativos, perda transacional somente na transição de morte confirmada no `HealthService`, proteção de itens, coleta parcial/total e idempotência. A interação `E` precede entrada em veículo quando há drop próximo; `Soltar` usa confirmação no app Inventário existente.
- QA `qa-urban-profile/neondb` está em 13/13 migrations. Produção foi consultada apenas em leitura: 10 migrations aplicadas e 3 pendentes (Urban Profile, catálogo e drops); não houve alteração de produção.
- Backend build passou; suíte final: 42 aprovados, 0 reprovados, 1 ignorado (concorrência com PostgreSQL nativo). A build Windows x64 QA 1.0.19 e catálogo local assinado (315 arquivos) estão no canal HTTPS de teste; 1.0.18 foi sucedida após correção visual e o Publisher impede republicar a mesma versão. RSA-PSS/SHA-256 e hashes foram validados.
- O teste real de morte via gameplay, interação visual/manual, recolha com dois clientes e restart do backend ainda requer validação manual. Não existe fonte de dano de gameplay autoritativa exposta e o inventário atual não tem item droppable concedido; testes backend usam fixtures descartáveis. Nenhuma fixture persistiu na QA.
- Produção continua bloqueada por migrations e validações anteriores. Ver `Documentation/Etapa8.11-Drops.md`.

## Etapa 8.11.1 — Validação integrada (QA)

- Cinco itens provisórios marcados como QA foram cadastrados e concedidos uma vez ao personagem existente `Jogadorteste1`; não foram criadas contas/personagens. As definições permanecem na QA para teste manual.
- Contra PostgreSQL Neon QA real: 8 verificações aprovadas, 0 reprovadas. Incluem duas conexões simultâneas distintas, drop voluntário/idempotência, coleta parcial por outro personagem, concorrência com um vencedor, expiração e teste interno de morte com item documental preservado. O harness limpou suas próprias fixtures, claims, drops e evento temporários, restaurando a saúde do segundo personagem.
- QA está em 13/13 migrations. Backend QA e HTTPS local responderam; Launcher 1.1.2 está aberto e catálogo continua em 1.0.19. Sem mudança de cliente, portanto não houve build 1.0.20.
- A interface `Soltar`/`E`, visual do drop, reconexão e dois clientes Unity reais ainda aguardam validação manual; o serviço de morte não tem gatilho autoritativo de dano no gameplay. Produção foi consultada em modo somente leitura: 10 migrations aplicadas, 3 pendentes. Nenhuma escrita/deploy ocorreu.
- Evidência e instruções: `Documentation/Etapa8.11.1-ValidacaoIntegrada.md`.

## Etapa 8.11.2 — Design System, cursor e interfaces de itens (QA)

- Centralizado o tema de gameplay em `Artigo33UiTheme`/`Artigo33WorldUi` e aplicado às interações existentes de veículo, drops, estados do HUD e menu ESC. Futuras interfaces externas ao smartphone devem reutilizar o tema; o smartphone preserva sua identidade roxa.
- A janela de recolhimento agora libera o cursor via câmera e bloqueia controles locais sem pausar multiplayer. Cards do Inventário medem altura após composição; modal Soltar e notificações têm separação e áreas maiores.
- Backend compilado; suíte `npm test`: 42 aprovados, 0 reprovados, 1 ignorado. QA Neon conferido somente leitura em 13/13 migrations; backend QA `/health` e catálogo HTTPS responderam.
- Build Windows QA 1.0.20 compilada em cinco cenas. Publisher QA publicou localmente manifesto assinado (315 arquivos, SHA-256) no canal HTTPS; Launcher 1.1.2 não foi modificado. A instalação/atualização pelo botão Jogar e a revisão visual no cliente ainda aguardam validação manual.
- Não houve migração, escrita, deploy ou push em produção. Último estado somente leitura: 10 migrations aplicadas e 3 pendentes (Urban Profile, Item Catalog e World Item Drops). A correção não está aprovada para produção até avaliação visual/funcional do proprietário.
- Detalhes, limites e passos manuais: `Documentation/Etapa8.11.2-DesignSystem-e-Cursor.md`.

## Etapa 8.12 — Lojas, compras e vendas (QA, aguardando revisão manual)

- Adicionados catálogos centrais `Store`/`StoreProduct` e auditoria `StoreOperation`, ligados ao Catálogo Central de Itens e ao ledger atual. Compra e venda validam sessão, personagem, presença/posição do servidor, alcance, item, preço/estoque, saldo e elegibilidade; operação serializável e idempotente, sem novo saldo paralelo.
- Migration aditiva `20261221000300_central_stores` aplicada somente a QA: 14 migrations. Loja provisória `qa.convenience.test` usa cinco produtos QA na posição (3.5, 0, 0), raio 5 m. Seed não alterou contas, personagens ou inventários.
- Adicionado atendimento backend, integração com `Artigo33WorldUi`, janela Unity `ARTIGO33 > Economia > Catálogo de Estabelecimentos` e build QA Windows x64 1.0.21. Manifesto local assinado contém 297 arquivos; TLS e RSA-PSS/SHA-256 validados.
- Suíte padrão: 43 aprovados, 0 falhas, 1 skip por worker nativo. Suíte integral em PostgreSQL local isolado: 44 aprovados, 0 falhas, 0 skips, incluindo concorrência e idempotência de compra/venda. Prisma validate/build passaram.
- Aguardam teste manual do proprietário: atualização pelo Launcher, alcance/prompt, cursor e ESC, compra/venda no Unity e reflexo no inventário/saldo. Não tratar como aprovado visual ou multiplayer real. Smartphone e menu ESC não foram alterados.
- Produção não foi tocada; referência anterior era 10 migrations aplicadas/3 pendentes, e esta migration QA cria mais um requisito pendente. Ver `Documentation/Etapa8.12-CatalogoComercial.md`.

## Etapa 8.12.1 — regressão do menu ESC e arquitetura Empresário

- Histórico comparado: menu visual inicial em `272212d`; commit `2dcc94c` trocou painel sólido e tintagem antiga pelos estilos globais `Artigo33WorldUi`, cujo botão Danger usava preenchimento vermelho opaco. Causa: adaptação compartilhada alterou apresentação e estados do menu.
- Restaurado somente o render do menu ESC conforme a implementação histórica, mantendo cursor, foco, confirmação, configurações, sessão e multiplayer. O tema global não mudou; outras interações e smartphone permanecem sem alteração.
- Diretriz permanente registrada: lojas inicialmente administradas pelo sistema poderão evoluir para administração por Empresários autorizados, preservando registros e histórico. Propriedade, licenças, funcionários, salários, estoque, fornecedores, distribuição, gestão bancária e transferência ainda não foram implementados.
- QA 1.0.22 Windows x64 compilada (5 cenas; 208.489.957 bytes), com 297 arquivos no catálogo HTTPS local. Assinatura, TLS e Range validados. Launcher 1.1.2.
- Ficam pendentes revisão visual/manual em runtime, atualização pelo Launcher e loja/ESC/loja de teste no cliente; nenhum desses fluxos visuais foi declarado aprovado.
- Documentação: `Arquitetura-Economia-e-Estabelecimentos.md`, `Etapa8.12-CatalogoComercial.md` e `Etapa8.12.1-CorrecaoMenuESC.md`.

## Etapa 8.13 — comércio jogador-a-jogador e fullscreen (cliente integrado; produção bloqueada)

- Implementado localmente o núcleo de API/DB para trocas bilaterais versionadas; migration `20261221000400_player_trade` aplicada somente à branch QA `qa-urban-profile` (QA agora 15 migrations). Os endpoints dependem de jogadores com sessão WebSocket ativa e posição de servidor.
- A interface Unity `PlayerTradeInteraction` foi integrada ao input E/HUD/interação próxima e usa os endpoints autoritativos: solicitação, aceitar/recusar, ofertas de item e dinheiro, revisão, confirmação bilateral e cancelamento. A integração compila, mas runtime com dois clientes reais, concorrência PostgreSQL nativa e revisão visual por resolução seguem pendentes.
- Corrigida a restauração de modo/resolução persistidos que podia remover FullScreenWindow ao entrar na WorldScene; PlayerSettings continua nativo/fullscreen. Build QA 1.0.23 local criada; catálogo ainda não atualizado e validação de monitores/runtime pendente.
- Produção consultada somente em leitura: 10 migrations concluídas, cinco pendentes incluindo Player Trade. Render `/health` retorna `ok`, sem prova de autenticação/allowlist/schema. Conta informada encontrada ativa em QA e Production; hashes armazenados são iguais. Não foi executada autenticação com a senha enviada nem escrita em production.
- QA 1.0.24 e 1.0.25 foram versões intermediárias; a build final desta continuação é 1.0.26. PublisherQA assinou catálogo local 1.0.26 (297 arquivos). Launcher de teste instalou 1.0.22 → 1.0.24 → 1.0.25 → 1.0.26 e validou hash/manifesto. HTTPS/TLS/RSA-PSS e HTTP Range 206 passaram. O botão Jogar abriu 1.0.26 em fullscreen no monitor 1920×1080, tela de login vazia. Captura: `Builds/LauncherStable/Test/qa-fullscreen-1.0.26.png`.
- Suíte Backend após a integração: `npm run build` passou; `npm test` 44 pass, 0 fail, 1 skip por ausência de PostgreSQL nativo multi-conexão. Trade automatizado PGlite passou. Sem teste multiplayer manual de trade.
- Produção não recebeu alterações; mantém último estado confirmado de 10 migrations, cinco pendentes (Urban Profile, Item Catalog, World Item Drops, Central Stores, Player Trade). Render health anterior ok, mas allowlist/logs/schema runtime não verificados. A senha enviada no chat precisa ser rotacionada. Conta existe e está ativa; não foi feito login com a senha compartilhada. Como `Auth.login` verifica allowlist primeiro e devolve a mesma resposta genérica, o erro pode ser allowlist, credencial ou configuração; sem acesso ao env/log do Render não há causa conclusiva.
- Publicação bloqueada até: backup independente e restauração validada, allowlist confirmada/atualizada no Render, senha rotacionada, testes dois-clientes/concorrência, compatibilidade das migrations e aprovação manual. Não foi feito push, deploy ou catálogo Stable oficial.
- Próximo: testar dois clientes e native PostgreSQL QA; após validação, revisão/approval, backup restaurável, rotação/allowlist, publicar backend/schema Production e então build/catálogo Stable.

### Continuidade 8.13.1 — QA 1.0.26

- Integração cliente da negociação compilada; backend validado com PostgreSQL nativo descartável: 45 testes aprovados, 0 reprovados e 0 ignorados. Banco temporário de testes removido. A troca ainda requer validação manual com dois clientes Unity.
- Launcher local QA atualizou e abriu 1.0.26; foi observada tela de login vazia em FullScreenWindow a 1920×1080. Não comprova outras resoluções nem autenticação de produção.
- Produção não foi alterada. A autenticação segue inconclusiva até conferir a allowlist no Render e rotacionar a senha previamente exposta. Cinco migrations continuam pendentes conforme último estado confirmado. Backup/restauração independente, deploy, build Production e catálogo Stable permanecem bloqueados.

### Correção pontual de nitidez do login — QA 1.0.27

- O startup agora solicita explicitamente as dimensões nativas do display ao entrar em FullScreenWindow. Auditoria local encontrou Canvas pixel-perfect com referência 1920×1080, câmera sem dynamic resolution e URP PC em escala 1.0; o perfil Mobile em 0.8 não é usado no Standalone Windows.
- Build QA 1.0.27 compilada e pacote local assinado/verificado (297 arquivos, RSA-PSS/SHA-256, TLS local e Range 206). Launcher local de teste e servidor HTTPS QA estão operacionais. A máquina atual tem monitor 1600×900; FHD/QHD/4K e a inspeção visual da nova build permanecem pendentes.
- Nenhuma alteração de layout, paleta, gameplay, bancos, Render, Neon ou catálogo Stable oficial. Produção não foi publicada; os bloqueios de autenticação/allowlist, backup e migrations anteriores permanecem.

### Correção SDF do login — QA 1.0.29

- A 1.0.27 foi reprovada pelo proprietário. A tela usava `UnityEngine.UI.Text`/`LegacyRuntime.ttf`; 27 textos e três entradas agora usam TMP SDF Liberation Sans, atlas 1024²/sampling 86. A validação estrutural do Editor passou, com Canvas Overlay pixel-perfect, campos/referências TMP e glifos verificados, sem RenderTexture ou dynamic resolution.
- Adicionado log de resolução/DPI/Canvas/URP somente em Editor/Development Build para obter medições de runtime. O proprietário recusou que abríssemos/capturássemos o cliente QA neste turno; sem PNG comparativo ou leitura do log não se declara aprovação visual nem confirmação da resolução efetiva do framebuffer.
- QA 1.0.29 compilada e no catálogo HTTPS local assinado (297 arquivos; RSA-PSS, TLS e Range 206 validados). A máquina informa 1600×900; FHD/QHD/4K não foram testados. Produção e bancos permanecem intactos.


### Correção visual final do login — QA 1.0.30

- Layout SDF comparado com 1.0.27: underline convertido de caracteres para UI Image, espaçamento institucional restaurado e ENTRAR branco/bold. Capturas PNG e medições runtime em Documentation/CorrecaoNitidezLogin.md e Builds/LauncherStable/Test/VisualReview/.
- Build e catálogo assinado disponíveis somente no HTTPS QA local. Nenhuma alteração de banco, backend ou publicação oficial; QA não é Production.

### Etapa 8.13 — continuidade QA 1.0.32

- Reutilizada a API/DB bilateral já existente, sem nova migration. `VehicleDriver` prioriza E como loja → drop → negociação → veículo; o HUD trata ESC na interface ativa. A UI mostra as ofertas e estados versionados do servidor.
- Agora a UI avisa mudanças remotas que invalidam confirmações, desabilita confirmação repetida, aguarda operação pendente antes de cancelar por ESC e informa conclusão/cancelamento/expiração, recarregando inventário quando a outra pessoa conclui.
- `npm run build` passou. `npm test`: 44 aprovados, 0 reprovados, 1 ignorado por exigir PostgreSQL nativo com conexões concorrentes. O teste de trade verificou transferência atômica e invalidação das duas confirmações quando a oferta muda.
- QA 1.0.31 foi empacotada antes do refresh de saldo local; para não reutilizar versão com conteúdo diferente, a entrega final avançou para QA 1.0.32. Build Windows x64 compilada (5 cenas, 208,502,636 bytes); PublisherQA assinou 297 arquivos. RSA-PSS/SHA-256, TLS e HTTP Range 206 passaram. Catálogo apenas no HTTPS local; Launcher 1.1.2 mantido.
- O login QA continua retornando “e-mail ou senha inválidos”, e a validação manual do menu ESC continua pendente. Isso impediu testar visualmente a negociação com dois clientes. Interface e multiplayer não são declarados aprovados; autenticação, update pelo Launcher e concorrência PostgreSQL nativo permanecem pendentes.
- Nenhum banco, migration, Neon, Render, produção ou catálogo Stable oficial foi alterado. Último estado conhecido em produção: 10 migrations aplicadas; cinco pendentes: Urban Profile, Item Catalog, World Item Drops, Central Stores e Player Trade.

## Etapa 8.14 — Sistema central de armazenamento pessoal e depósitos

Escopo oficialmente definido pelo proprietário após o checkpoint `2981801`: implementar em QA um armazenamento pessoal persistente, autoritativo e transacional, integrado ao catálogo central, inventário e economia. Inclui ponto de acesso configurável, validação de propriedade/proximidade, capacidade, depósito/retirada com idempotência e concorrência, histórico e interface Unity de dois painéis usando o Design System existente. Preparar extensibilidade para residências, veículos, empresas e organizações sem implementar esses tipos. Preservar smartphone, menu ESC, demais interfaces aprovadas e compatibilidade multiplayer. Não executar migrations nem publicar em produção nesta etapa.

### Propostas para avaliação posterior (não iniciadas)

- Etapa 8.15 — Auditoria e integração econômica.
- Etapa 8.16 — Validação geral e publicação consolidada em produção.

### Etapa 8.14 — execução QA (2026-12-21)

- Implementação registrada em `Documentation/Etapa8.14-ArmazenamentoPessoal.md`. Migration `20261221000500_personal_storage` foi aplicada somente em `qa-urban-profile/neondb`; Prisma confirmou 16 migrations e zero pendentes em QA.
- Backend compilado; testes: 45 aprovados, zero reprovados, um ignorado (PostgreSQL nativo multi-worker). Build Unity Windows x64 QA 1.0.33 compilada em cinco cenas.
- Runtime e aparência ainda aguardam validação: autenticação QA falha. Catálogo não foi atualizado porque a chave privada QA compatível não foi localizada. Produção, Render, Neon production e Stable não foram alterados.
- O proprietário pediu depois que as atualizações pendentes sejam levadas à produção. A publicação segue bloqueada até chave Stable compatível, backup recente com restauração comprovada, revisão/aprovação das migrations, autenticação e validação da build. A solicitação não foi tratada como aprovação de testes não realizados.

## Etapa 8.14.1 — Integração experimental de Motion Matching

- Integrado seletivamente o código MIT do MotionMatchingByDreaw sob `Assets/ThirdParty`; os dados e clipes da demonstração original não estavam no repositório local nem nas releases oficiais consultadas.
- Gerado banco inicial usando quatro clipes ARTIGO33 já existentes (Idle, Walk_N, Run_N e Run_S), Avatar Humanoid atual, 53 ossos e 20 amostras por segundo. O componente visual foi preparado, mas Motion Matching fica desligado por padrão e o Animator legado permanece fallback.
- Mantidos PlayerController, CharacterController, WorldPresence, câmera e protocolo. A bridge consome locomação local/snapshots remotos; o override de Root Motion impede mover a raiz física.
- Compilação de scripts Unity 6000.6.1f1 no clone local existente sem erros. A comparação visual em runtime, animações especiais, reconciliação multiplayer e desempenho ainda não foram testados; QA com autenticação pendente continua sem validação de dois clientes.
- Nenhuma build distribuível, publicação, migration ou alteração de serviço foi feita. Detalhes e reversão: `Documentation/Etapa8.14.1-MotionMatching.md`.

## Etapa 8.14.2 — Ativação, refinamento e validação do Motion Matching

- Cena isolada de comparação criada fora das Build Settings, com o prefab, `PlayerController`, `CharacterController` e câmera atuais. A bridge foi ativada apenas no segundo exemplar; o fallback oficial continua desligado no prefab.
- Play Mode encontrou e corrigiu o ciclo de vida do banco Motion Matching no Editor com Domain Reload desativado: `NativeMotionGroup` não inicializava pose binária/assinantes na sessão. Loader idempotente e preflight da bridge mantêm fallback diante de dados inválidos.
- Movimento local W/A/S/D, W+A, caminhada lenta, parada, bloqueio/restauração, giro de câmera e colisão foram exercitados na cena com dois controladores locais. Há PNGs em `Documentation/MotionMatching-Review/`. Isso não é validação multiplayer.
- O banco permanece com quatro ciclos ARTIGO33: Idle, Walk_N, Run_N e Run_S. Não há clipes específicos de strafe/diagonal/backwalk, sprint, partida/parada ou giros; salto não existe no controlador. IK/foot locking e qualidade superior ainda não foram comprovados. A avaliação visual do proprietário continua pendente.
- Sem build distribuível, alterações de backend/banco ou publicação. QA mantida em 1.0.33 e Launcher 1.1.2. Detalhes, evidências e reversão: `Documentation/Etapa8.14.2-ValidacaoMotionMatching.md`.

## Consolidação para Production — verificação 22/12/2026

- API Neon identificou `artigo33` (`summer-glitter-33747582`): `production/neondb` com 10 migrations e `qa-urban-profile/neondb` com 16/16 migrations. Branch `backup-pre-urban-profile` é anterior e não cobre as seis pendentes. Os 10 checksums aplicados em Production correspondem ao histórico local; seis migrations aditivas continuam pendentes.
- Conta do proprietário observada em consulta read-only: ativa, com um personagem. A causa do login negado não é conclusiva porque o Render não expõe sua allowlist/variáveis nesta sessão; o backend verifica allowlist antes das credenciais e devolve mensagem genérica.
- Render health respondeu `ok`; revisão implantada e configuração da Alpha privada não foram verificadas. Local não contém Render API token.
- Backend build passou. A suíte foi estabilizada definindo `NODE_ENV=test` antes de inicializar o app: 45 aprovados, zero falhas, um ignorado por exigir PostgreSQL nativo multi-worker. QA foi verificada novamente com 16 migrations, zero pendentes.
- O backup antigo é de 20/12 e não representa o estado atual. A tentativa de gerar novo dump falhou antes de conectar e expôs a conexão local na mensagem de erro; nenhuma migration, dump, push ou deploy foi concluído. Proprietário decidiu não rotacionar credenciais; a credencial comprometida não será reutilizada.
- Launcher Stable permanece indisponível: `origin.txt` vazio, chave pública local inválida para o Publisher e chave privada Stable não localizada. Nenhuma build Production foi gerada. Estado completo e condições: `Documentation/ConsolidacaoProducao-Estado-2026-12-22.md`.

### Restabelecimento do Editor original — 22/12/2026

- Adicionados `ARTIGO33 > Ambiente > Production API e LoginScene` e `ARTIGO33 > Ambiente > QA-Development API e LoginScene`, além de `Tools/Start-Artigo33-Unity.ps1`. A troca é explícita, por processo, invalida o endpoint em cache e não faz autenticação. O script recusa reiniciar uma instância do projeto já aberta.
- A sessão original foi salva e reaberta no mesmo projeto. A primeira compilação revelou chamada de API Unity inexistente, corrigida para `SaveCurrentModifiedScenesIfUserWants()`. O menu compilou, Production foi selecionado e confirmado no Console (`https://artigo33.onrender.com`) e no rótulo da LoginScene (`AMBIENTE PRODUCTION`). O Editor permanece no Play Mode na LoginScene, campos vazios, pronto para o proprietário digitar credenciais; nenhuma autenticação foi feita.
- A causa do erro de login segue inconclusiva até conferir `ALPHA_PRIVATE_MODE`/`ALPHA_ALLOWED_EMAILS` no Render. Nenhum mecanismo de segurança foi desativado.
- Procedimentos seguros de backup e restauração local foram preparados em `Tools/Backup-Artigo33-Production.ps1` e `Tools/Restore-Verify-Artigo33-Production.ps1`. A geração de backup exige rotação da credencial PostgreSQL comprometida; nenhum dump ou migration foi executado.


## Correção de integração (22/12/2026)

- Cliente valida UUIDs de personagem antes das rotas e registra rota sanitizada para erros UUID; endpoint exato aguarda reprodução manual pois a captura original não foi preservada.
- Backend falha cedo, antes de inicializar serviços, se as seis migrations/tabelas requeridas estiverem ausentes; sem alterações em Production nesta execução.
- A consolidação Production permanece bloqueada por rotação da credencial PostgreSQL exposta e backup atual com restauração validada. Não avançar Etapa 8.15/9.


## Consolidação Production — status em 22/12/2026

- Nenhuma feature/build QA nova. Migration SQL local revisada: seis arquivos aditivos, sem comandos destrutivos detectados. Checksum local não foi reconciliado com produção nesta sessão.
- Backup/restore scripts PowerShell parseiam sem erro; backup atualizado e restore real aguardam rotação da senha PostgreSQL e conexão segura. Neon's seis migrations e deploy Render permanecem pendentes.
- Editor original está na LoginScene/Production para login manual. Cliente adiciona UUID guard e rota sanitizada no erro; endpoint exato aguarda reprodução com o novo assembly compilado.
- Stable segue sem origin HTTPS configurado e sem acesso à chave privada oficial. Não publicar ou gerar chave substituta.


## Production 16/16 (22/12/2026)

- Backup oficial foi criado e restaurado em PostgreSQL 18.7 local descartável; dump preservado sob .local, com hash e contagens registrados no relatório técnico.
- As seis migrations pendentes foram ensaiadas em cópia restaurada e aplicadas em Production por prisma migrate deploy. Status 16/16; world_drops e preflight completo validados; contagens existentes preservadas.
- Build/testes backend: 45 aprovados, 0 falhos, 1 ignorado. Render ainda está no commit informado pelo proprietário até concluir push/deploy e health check.

### Atualizacao posterior — consolidacao Production (22/12/2026)

- Estado posterior descrito em `Documentation/IntegrationUnityBackendSchema-2026-12-22.md`: backup novo restaurado e validado, seis migrations aplicadas em Production (16/16), push fast-forward `main` para `d3dff4b`, health Render `ok` e rota nova de storage presente (401 sem autenticacao).
- Como `render.yaml` tem deploy automatico desligado e o SHA Live nao e exposto por health, a confirmacao final do deploy exige conferir `d3dff4b` no painel Render. Login, selecao e WorldScene continuam aguardando autenticacao manual e reproducao segura do erro UUID; nenhuma credencial foi usada pelo agente.

### Distribuicao Stable consolidada — 22/12/2026

- Neon Production rechecado: 16/16 migrations. Render health `ok`; a conclusao do deploy manual foi informada pelo proprietario, mas confirmar `941d5c4` como Live no Dashboard.
- Launcher Stable bloqueado por origem HTTPS oficial vazia e chave publica local invalida; chave privada correspondente nao foi localizada. Build Production local 1.0.34 foi preparada no Editor e aguarda execucao porque Unity esta ativo em Play Mode, sem janela acessivel para encerramento seguro.
- Procedimento, pontos de verificacao e instrucoes para liberar a build local/Stable: `Documentation/LauncherStable-ConsolidacaoProduction-2026-12-22.md`.

### Build Production local 1.0.34 — 22/12/2026

- Build Windows x64 do projeto Unity original concluida (5 cenas, Release, sem Development Build), endpoint Production validado e asset Development removido somente durante o empacotamento. O executavel foi aberto para o proprietario testar; janela observada em 1920x1080 fullscreen. Integridade local de 181 arquivos conferida por SHA-256.
- Nenhum catalogo Stable foi assinado/publicado. Launcher 1.1.2 permanece; origem HTTPS permanente e chave privada Stable correspondente continuam pendentes. Login e fluxo de personagem aguardam validacao manual.
### Runtime Production 1.0.34 — 22/12/2026

- Exe aberto diretamente, janela em 1920x1080 no monitor 1920x1080; login sem autenticacao automatica. Editor original reaberto no perfil Production e log confirma LoginScene/API Render.
- Endpoint de QA foi excluido do pacote final; asset de Development voltou ao projeto. SHA-256 verificados para 181 arquivos. Captura D3D12 indisponivel nesta sessao; revisao visual e fluxo de personagem continuam manuais.
- A build direta esta em `Builds/Production/UnityProduction-1.0.34/Artigo33.exe`. Launcher 1.1.2 nao foi reconfigurado nem distribuido por falta de origem HTTPS Stable e chave privada correspondente.
### Fechamento Production 1.0.34 — aprovacao manual (22/12/2026)

- O proprietario relatou funcionamento satisfatorio da build Production 1.0.34 e aprovou especificamente smartphone e ESC para sair. A aprovacao nao se estende a fluxos nao declarados como testados.
- Neon: 16/16, sem migrations pendentes; Render health `ok`, commit Live informado `941d5c4`. GitHub main estava em `941d5c4`, local em `86a208e` (dois commits Unity-build/documentacao a frente); nenhum novo backend esta nesses dois commits.
- Unity comunica-se por configuracao Production e LoginScene permanece manual. Health esta validado; a mensagem de conexao da sessao anterior e o erro UUID nao aparecem no Player.log atual e nao permitem diagnostico retroativo.
- Proximo item listado: proposta Etapa 8.15 `Auditoria e integracao economica`. O roadmap nao define escopo completo; detalhamento pendente, nao iniciar nem inferir funcionalidades.
- Launcher Stable continua bloqueado por origem HTTPS e chave confiada; plano de recuperacao/rotacao controlada esta documentado no relatorio dedicado.
### Situacao das etapas e sincronizacao — 22/12/2026

- Etapas 8.10 (catalogo), 8.11/8.11.1 (drops), 8.11.2 (Design System/cursor), 8.12 (lojas), 8.12.1 (menu ESC), 8.13 (trade) e 8.14 (armazenamento) estao implementadas no codigo consolidado; schema de Production cobre 16 migrations. Isso nao significa aprovacao manual feature por feature. Proprietario aprovou o teste geral da build 1.0.34 com destaque explicito para smartphone e ESC/sair.
- Negociacao multiplayer, lojas, drops, deposito, persistencia e sincronizacao remota nao foram declarados aprovados individualmente neste registro. Motion Matching 8.14.1/8.14.2 permanece experimental, desativado por padrao e sem superioridade visual ou multiplayer comprovados; Animator legado e fallback.
- `main` local/GitHub: `3b1cafd`; Render backend Live: `941d5c4` (confirmado pelo proprietario; os commits seguintes nao alteram backend); Neon `production/neondb`: 16 migrations, zero pendentes. Build direta Production 1.0.34 foi preservada no caminho registrado.
- O unico proximo titulo no roadmap e a proposta Etapa 8.15 — `Auditoria e integracao economica`; nao ha escopo completo escrito. Nao inventar nem iniciar a etapa.

### Avaliacao Launcher 1.1.3 e proposta 8.15 — 22/12/2026

- A distribuicao Stable foi auditada. O Publisher/Launcher espera uma origem HTTPS estatica com `stable/game.json`, `stable/launcher.json` e `stable/blobs/<SHA256>`. GitHub Releases permite assets abaixo de 2 GiB e ate 1000 assets por release, mas seus assets versionados nao fornecem diretamente a arvore mutavel esperada. A adaptacao requer mudanca do cliente/Publisher ou um host estatico existente. Fonte: [limites de GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases).
- O proprietario autorizou avaliar um repositorio publico dedicado, mantendo o repositorio de codigo sem mudanca de visibilidade. A criacao/publicacao remota ainda nao foi autorizada; binarios em repo publico ficariam acessiveis anonimamente.
- A origem HTTPS permanente ainda nao foi informada. Launcher 1.1.3 nao foi compilado nem publicado. A chave anterior nao foi localizada nos caminhos locais; a rotacao RSA foi autorizada, mas a nova chave precisa ser criada localmente com senha digitada no prompt seguro do Publisher, fora do Git.
- O codigo local do csproj declara Launcher 1.1.0, embora o Launcher distribuido historicamente seja referido como 1.1.2. Antes do build 1.1.3, confirmar versao do artefato/instalador e atualizar a versao do projeto, sem sobrescrever material preexistente.
- Analise detalhada proposta da Etapa 8.15 foi registrada em `Documentation/Launcher1.1.3-DistribuicaoStable-2026-12-22.md`. Ela e uma proposta derivada dos modulos existentes, nao uma aprovacao para iniciar a etapa.
- Atualizacao: o repo publico `thiagoefestoo/artigo33-distribution` ja existia; Pages em `main:/` responde HTTP 200 na origem autorizada. Codigo do projeto principal continua fora do repo dedicado.
- Publisher/Launcher agora suportam manifests assinados com base de asset em GitHub Releases; build Release dos dois projetos e sintaxe do uploader passam. Inno Setup 6.7.3 instalado. A staging 1.0.34 exclui dados internos e inclui aviso MIT do MotionMatchingByDreaw.
- A nova chave RSA foi gerada localmente e ACL protegida. Launcher/instalador 1.1.3 foram compilados; instalacao isolada retornou 0, versao 1.1.3.0. O par RSA ainda aguarda verificacao por prompt e os manifests nao foram produzidos/publicados; GitHub Pages e Releases nao receberam artefatos. A proposta da Etapa 8.15 segue sem implementacao.

### Distribuicao Stable publicada — Launcher 1.1.3 / jogo 1.0.34 — 22/12/2026

- Estado que substitui os bloqueios antigos registrados nesta secao: chave RSA confirmada localmente por prompt protegido; manifestos game 1.0.34 e launcher 1.1.3 assinados RSA-PSS/SHA-256 e verificados localmente.
- Pages `https://thiagoefestoo.github.io/artigo33-distribution/` publicado no repo dedicado publico `thiagoefestoo/artigo33-distribution`, commit `f5f9a88`. GET da raiz, catálogo game/launcher e manifests versionados: HTTP 200. Releases `game-1.0.34` e `launcher-1.1.3` contêm os assets esperados; requests Range retornaram 206.
- Launcher 1.1.3/Publisher compilaram Release sem erros/avisos; setup foi instalado em pasta isolada e a janela reportou servidor Production online. Chave pública estável versionada em `Launcher/App/public-stable-1.1.3.pem`; chave privada fica fora do Git em `%LOCALAPPDATA%\Artigo33\Signing\Stable-Launcher-1.1.3`.
- Teste ponta a ponta de instalar/iniciar pelo Launcher ainda não terminou: o jogo Production 1.0.34 já estava aberto e o Launcher bloqueou instalação com “Feche o Artigo33 antes de continuar.” O agente preservou o processo; após fechá-lo, clicar Instalar e depois Jogar na janela aberta. Não afirmar aprovação dessa parte antes do teste.
- O instalador não tem Authenticode por falta de certificado de code signing. Verificação RSA-PSS/SHA-256, hashes, tamanhos e validação do cliente permanecem ativos. Detalhes: `Documentation/Launcher1.1.3-Publicacao-Continuidade-2026-12-22.md`.
- Build Unity Production 1.0.34 foi reutilizada sem recompilar. Não houve mudança em Neon, Render, banco, contas, personagens ou migrations. Motion Matching permanece experimental/desativado por padrão, com Animator legado como fallback.
- A proposta 8.15 “Auditoria e integração econômica” não foi iniciada; seu escopo continua sendo o documento de proposta já registrado.

### Reteste do Launcher 1.1.3 — 22/12/2026

- Causa confirmada do bloqueio original: processo residual `Artigo33.exe` Production (PID 44804), sem janela, ainda vivo após o `Player.log` registrar o shutdown. Envio gracioso de encerramento ao PID exato encerrou-o. A rotina `EnsureStopped` não confundiu Unity Editor nem Launcher; a instalação subsequente passou com o Editor aberto. Sem defeito que justificasse publicar 1.1.4.
- A pasta de teste temporária tinha CR/LF em `folder.txt`, causando um caminho inválido na primeira tentativa. Regravada sem terminador e Launcher reiniciado.
- Instalação limpa 1.0.34 via **Instalar**: 181 arquivos do jogo + manifesto, estado “Pronto para jogar”; 181/181 hashes e tamanhos conferidos. **Jogar** iniciou o executável da pasta instalada. Login permaneceu manual.
- Requests Range de blob e instalador: 206. Manifesto alterado: rejeitado. Instalação/update em jogo aberto foi bloqueado; instalação com jogo fechado e Unity Editor aberto permitida; Launcher aberto não impediu a instalação.
- Retomada de download interrompido e atualização incremental sobre uma instalação anterior não foram simuladas. Continuidade detalhada: `Documentation/Launcher1.1.3-Publicacao-Continuidade-2026-12-22.md`.

### Etapa 8.15 — Auditoria e integração econômica (22/12/2026)

- Auditoria executada do saldo em mãos, BB/PIX, extratos, lojas, trocas, armazenamento, drops e rotas veiculares. Matriz, limitações e riscos: `Documentation/Etapa8.15-Auditoria-Economia-PIX.md`.
- PIX usa saldo bancário virtual em centavos e ledger próprio `BankTransfer`; carteira em mãos (`Character.money`) permanece separada. Sem depósitos/saques ou conversão carteira/BB implementados. Lojas negociam carteira; trocas transferem recursos sem criar moeda. Não foi encontrado fluxo financeiro veicular.
- Correção backend: limite explícito de `BIGINT` em PIX e prevenção de overflow de crédito destinatário; débito/crédito/histórico continuam na mesma transação. Nenhuma migration.
- PostgreSQL local isolado: build e validação Prisma aprovadas; suíte completa 46 aprovada, 0 reprovadas, 0 ignoradas. Cobertura de API inclui propriedade, entradas inválidas, idempotência/retry, concorrência, conservação e rollback. Sem operação com saldos ou contas Production.
- Homologação visual do PIX em Unity permanece pendente; também não houve teste real de dois clientes nem de notificação UI. Não houve publicação Render/Stable. Solicitar aprovação do proprietário após revisar resultados antes de deploy econômico.

#### Reteste integrado QA local — atualização de 22/12/2026

- A suíte continua em 46/46 (zero falhas/ignorados), build e schema válidos. Dois clientes QA 1.0.33 entraram simultaneamente na WorldScene conectada ao backend/PostgreSQL local isolado; as contas foram temporárias e removidas após os testes.
- Uma transferência REST enquanto os dois clientes estavam conectados atualizou os saldos e extratos de ambos no banco de teste. Uma segunda transferência, com o destinatário Unity fechado, ficou persistida e pendente; após nova autenticação REST, o recibo e os extratos foram encontrados. Nenhuma movimentação usou Production.
- O fluxo PIX pelo app BB e a notificação/atualização visual pelo cliente ainda não foram comprovados. O input automatizado não abriu o telefone e a captura de gameplay não mostra o banner. A 8.15 permanece incompleta; não publicar a correção econômica até completar a homologação e revisar os resultados.
- Registro detalhado e limites da evidência: `Documentation/Etapa8.15-Homologacao-PIX-Continuidade-2026-12-22.md`. A proposta 8.16 permanece sem início.

#### Preparação de homologação manual do proprietário — 22/12/2026

- Clientes QA 1.0.33 conectados simultaneamente à WorldScene no backend/PostgreSQL local isolado e mantidos abertos. A versão mantém as classes compiladas do app BB e do polling bancário idênticas à Production 1.0.34; não foi necessária nova build.
- Duas contas/personagens temporários locais têm saldo bancário confirmado de R$ 1.000,00 cada. Credenciais estão em arquivo local DPAPI ignorado pelo Git. A QA força fullscreen apesar dos argumentos de janela; alternar clientes com Alt+Tab.
- Aguardando homologação manual do proprietário do envio pelo BB, do banner de recebimento, saldos e extratos. O monitoramento posterior será read-only no banco QA local. Nenhuma publicação ou operação Production será iniciada antes da confirmação explícita.

### Etapa 8.15 — Reteste de homologação PIX (22/12/2026)

- Suíte repetida no PostgreSQL local isolado: 46 aprovados, zero falhas/ignorados; build backend e schema válidos.
- Neon Production consultado em modo de verificação somente leitura: 16 migrations, nenhuma pendente; Render `/health` respondeu `ok`.
- Testes de backend incluem dois usuários e sockets de presença, mas não são dois clientes Unity. Abertura, envio, extrato, atualização visual de saldo e notificação no app BB continuam sem validação runtime. Não usar saldo Production para homologar; a limitação QA de autenticação impede montar os dois clientes autorizados.
- Sem mudança em cliente/schema/dados e sem deploy. Publicação Production do código PIX segue pendente da homologação visual/multiplayer exigida.

### Etapa 8.15 — homologação manual aprovada e publicação (22/12/2026)

- O proprietário aprovou a transferência PIX de R$ 500,00 entre os clientes QA online: remetente `PixHom24cab5147`, destinatário `PixHom14cab5147`. Saldos R$ 1.000,00/1.000,00 → R$ 500,00/R$ 1.500,00, total preservado; comprovante e ambos extratos têm o ID `383aabdb-a879-42d4-9268-df441c45b408`.
- Conferência local read-only: a operação existe uma vez no banco isolado, 50.000 centavos, chaves corretas, saldos 50.000/150.000 centavos, total 200.000 e recibo reconhecido. O acknowledgment do cliente exige canvas/banner ativo e texto TMP populado; não há screenshot específico do banner.
- Build e schema backend passaram. Suíte com PostgreSQL nativo local: 46 aprovados, zero falhas, zero ignorados. Neon Production somente leitura 16/16; Render health `ok`. Sem migration ou alteração de cliente.
- Correção backend pronta para `main`; Render está com `autoDeployTrigger: off`, então o deploy precisa ser acionado manualmente após o push. Produção ainda não está atualizada até a confirmação do commit Live. Production 1.0.34, Launcher 1.1.3 e Stable permanecem sem mudança.
- Registro completo: `Documentation/Etapa8.15-Homologacao-PIX-Continuidade-2026-12-22.md`.

### Proposta Etapa 8.16 — Validação geral e publicação consolidada em produção

- Escopo proposto para avaliação, ainda sem implementação: `Documentation/Etapa8.16-Proposta-Validacao-Publicacao.md`.
- Gate P0 adicionado após reprodução QA de 22/12/2026: corrigir a ausência de Y nos snapshots de jogadores remotos antes de release. O backend guarda X/Z; `WorldPresence` força Y=1 apesar da gravidade/colisão local. A propriedade também consta no cliente Production 1.0.34, portanto a lacuna não é QA-only. A auditoria e limites de evidência estão em `Documentation/Etapa8.16-Auditoria-Posicao-Vertical-Multiplayer.md`; correção e homologação visual ainda não iniciadas.

#### Atualização de execução da Etapa 8.16 — 22/12/2026

- Protocolo `/world` v2 implementado no cliente e backend: X/Y/Z, delta vertical validado, snapshot/interpolação remotos em 3D, reconexão transitória em XYZ e poses/saída de veículo em XYZ. V1 permanece explícito para clientes legados. Limites e compatibilidade estão em `Documentation/Etapa8.16-ProtocoloMultiplayerVertical.md`.
- Backend build e Prisma schema aprovados. PostgreSQL nativo isolado: 47 aprovados, 0 falhas, 0 ignorados. Inclui serialização/snapshot Y, rejeição de Y inválido, compatibilidade v1 e testes econômicos/concorrentes. O teste PGlite continua com 1 caso ignorado por não suportar múltiplas conexões; a rodada nativa cobriu esse caso.
- Corrigido um erro adicional encontrado ao abrir os clientes QA: componentes Motion Matching experimentais inativos não devem executar `TrajectoryMaker` sem dataset. Ficam desativados enquanto o fallback original é usado; a configuração experimental permanece reversível.
- Build QA Development 1.0.35 compilada em `Builds/LocalQA/UnityQA-1.0.35-WorldVertical/Artigo33.exe`. Dois processos dessa build permanecem abertos e conectados ao backend QA local. Captura runtime em `Backend/.local/vertical-evidence/runtime-qa1035-final.png`; a cena está noturna, sem alteração de iluminação. As instâncias usam fullscreen; alternar com Alt+Tab.
- Após corrigir o setup (a janela B estava na LoginScene), dois clientes QA com contas distintas `Vert1` e `Vert2` entraram na WorldScene. Capturas recíprocas locais mostram ambos os avatares; instrumentação de ambos registrou Y da raiz local, Y do snapshot autoritativo e raiz remota em 0,080 m, com delta Y 0,000 m em repouso. Ainda não se considera concluída a homologação de deslocamento vertical dinâmico. Movimento, salto/queda, terreno elevado, veículos e reconexão continuam pendentes para homologação manual. A medida atual é do transform médio dos ossos dos pés (0,171–0,172 m), não da sola, portanto o limite provisório de 0,15 m deve ser recalibrado, sem offsets.
- QA local segue ativo. Sem migration, alteração em Neon/Render/Production, Stable ou dados persistentes. Production 1.0.34 e Launcher 1.1.3 permanecem intactos; etapa não publicada.

##### Revisão de fechamento e gate de publicação

- O proprietário confirmou a correção visual do avatar remoto parado nas duas janelas QA. Isso homologa somente o estado parado observado; não substitui os casos de movimentação, altura dinâmica, veículos e reconexão.
- Nesta revisão, a suíte repetida terminou com 46 aprovados, zero falhas e um ignorado (worker exige PostgreSQL nativo com conexões simultâneas). `npm run build` e `npm run schema:validate` passaram. A execução nativa anterior de 47/0/0 continua registrada separadamente e não conta como teste Unity de runtime.
- O setup de dois clientes não estava ativo: havia um processo QA na LoginScene e `health: ok` local; não houve evidência de dois jogadores simultaneamente no mundo. Movimento recíproco, altura dinâmica em ambiente temporário, condução/saída e reconexão continuam pendentes. A notificação PIX também não foi observada nesta revisão.
- Retomada de download interrompido e atualização incremental do Launcher seguem pendentes. O health endpoint Render não informa SHA Live. Não houve build Production, push, deploy Render ou publicação Stable. Production 1.0.34 e Launcher 1.1.3 permanecem; a Etapa 8.16 ainda não está aprovada para publicação.

##### Execução final posterior — relato do proprietário e QA temporário

- Relato do proprietário registrado: checklist manual anterior (movimentação recíproca, veículos, reconexão e observação dos remotos) marcado concluído. Isso permanece distinto de resultados automatizados/instrumentados. A correção de repouso foi confirmada nas duas perspectivas.
- Foi recompilada apenas a QA Development 1.0.35 com scaffold opt-in `-a33-qa-vertical-ramp`: plataforma/rampa temporária 2,4 m por 8 m, criada em runtime e ausente de Release. O mapa/WorldScene oficial não foi alterado. PID 14628 Vert1 e PID 30308 Vert2 ficaram simultaneamente na WorldScene QA local. Capturas locais estão em `Backend/.local/vertical-evidence/`.
- A tentativa de automação de input não demonstrou travessia da rampa; logs instrumentados mantiveram Y=0,080 m. A subida/descida/aterrissagem exige confirmação manual do proprietário. Protocolo v1/v2 foi aprovado no teste automatizado; não foi feita matriz runtime entre executáveis de versões distintas.
- Banner PIX recebido validado visualmente no Vert2. Para o teste QA, 1 centavo foi enviado e devolvido; cada saldo bancário permaneceu em 100.000 centavos. Evidência PNG local e IDs da operação constam na continuidade da Etapa 8.16.
- `npm test`: 46 pass, 0 fail, 1 skipped; `npm run build` e `npm run schema:validate` passaram. O Render health permanece `ok`, sem revision/SHA no corpo.
- Launcher resume e update incremental não executados. Até validar manualmente o trajeto vertical e confirmar o backend compatível Live, não compilar Production 1.0.35, sincronizar commits de release, publicar Render, GitHub Release ou Stable. Production 1.0.34 e Launcher 1.1.3 preservados.

##### Estado após homologação vertical e candidata Production 1.0.35 — 22/12/2026

- O proprietário confirmou a homologação manual de subida, descida, plataforma, queda e aterrissagem nos dois clientes QA 1.0.35, sem flutuação. Também confirmou a notificação visual de recebimento PIX. Registros são classificados como relato manual.
- Logs instrumentados corroboram ascensão/descida de Vert2 e recepção por Vert1 (Y 0,08–2,56 m). O trajeto vertical reverso não aparece nos logs; é coberto pelo relato do proprietário.
- QA 1.0.33/v1 e QA 1.0.35/v2 foram executados simultaneamente no backend isolado; ambos chegaram à WorldScene e viram o outro personagem. Não houve movimento vertical entre versões nessa matriz. Compatibilidade automatizada v1/v2 permanece aprovada.
- Candidata Release Production 1.0.35 compilada no projeto original e inspecionada: 5 cenas, 141.926.301 bytes; nenhuma string localhost, conta QA ou flag da rampa na pasta. A scaffold não entra em Release. Build Production 1.0.34 preservada.
- O SHA do backend v2 Live precisa ser confirmado no Render; `/health` só retorna `ok`. Launcher resume/incremental seguem sem teste numa candidata isolada. Portanto 1.0.35 não foi enviada nem Stable atualizado; nenhum dado/migration Production foi alterado. Continuidade: `Documentation/Etapa8.16-Continuidade-2026-12-22.md`.

### Revisão da reincidência vertical e release candidata — 22/12/2026

- Diagnóstico: a regressão relatada corresponde ao uso misto v1/v2. O protocolo legado não transmite Y; snapshots v1 levam o Y legado 1 m. A evidência v2 anterior mostrou o estado vertical local/servidor/remoto acompanhando 0,08→2,56→0,08 m. Não há evidência de divergência estrutural persistente no pipeline v2, mas a homologação anterior do proprietário foi revogada.
- Correção: `/world` agora exige `X-World-Protocol: 2`; clientes sem cabeçalho ou v1 recebem close 4005 (atualização necessária), sem criar snapshots ambíguos. O cliente v2 rejeita snapshots de protocolo divergente e informa a necessidade de atualizar. A mudança exige corte coordenado: o backend v2-only torna o cliente 1.0.34 incompatível até atualizar para 1.0.35.
- Testes: backend compilado, Prisma schema válido; suíte em PostgreSQL nativo local temporário descartável: 47 aprovados, 0 falhas, 0 ignorados. Cobertura confirma v2 e rejeita clientes sem cabeçalho e v1. Banco de teste temporário removido. A evidência de trajetória v2 existente é anterior ao gate e continua cobrindo o caminho XYZ, inalterado por esta correção.
- QA: build Development 1.0.35 client A e client B com `ProductName` isolado para sessão local foram compilados. As duas janelas estão disponíveis, mas a repetição autenticada simultânea na execução atual não foi concluída por bloqueio de foco/input no desktop automatizado. Não contar como runtime revalidado nesta rodada.
- Release: Production 1.0.35 foi recompilada em Release, 5 cenas, 141.927.311 bytes; Production 1.0.34 preservada. Scaffold QA permanece Development-only. Nenhuma migration, deploy, push ou catálogo Stable publicado nesta rodada.
- Portão: requer concluir/registrar a execução multiplayer autenticada da build v2 e deploy manual do backend no Render. Não publicar cliente Stable antes de o SHA do backend v2 estar Live e health/schema compatíveis. Launcher resume e atualização incremental seguem pendentes.
### Runtime QA pareado após a correção — 22/12/2026

- Foram encerradas as instâncias mistas anteriores. Iniciadas duas builds QA 1.0.35 v2 no backend `127.0.0.1:3000`: PID 37484 (`Vert1-776bcad3`) e PID 21692 (`Vert2-776bcad3`, ProductName QA isolado para separar sessão local). Ambos autenticaram, entraram na WorldScene e cada log instrumentado registrou Y local/servidor/remoto em 0,080 m em repouso; a captura `Backend/.local/v2-pair-a-runtime.png` mostra o outro avatar e scaffold. Processos permanecem abertos.
- Teclas sintéticas de movimento não deslocaram o avatar nesta rodada; não conto subida/queda dinâmica nova como testada. O trajeto v2 instrumentado anterior permanece evidência histórica, mas o proprietário revogou sua homologação e a repetição manual bilateral ainda é exigida. A atualização agora tem duas janelas v2 prontas para input físico.

##### Integração experimental Motion Matching — QA 1.0.36 — 22/12/2026

- O proprietário autorizou avaliar e integrar MxM 2.3.2 antes de retomar a publicação Production 1.0.35. Código adaptador, configuração reversível e prefab foram preparados no rig atual; Animator anterior permanece fallback e camada de upper body. Física/multiplayer continuam sob os controladores e snapshots XYZ existentes; root motion permanece desligado.
- Compilação Unity e duas builds locais QA 1.0.36 concluídas. Dataset de demonstração: 195 clipes/65.897 poses, retarget para Avatar ARTIGO33 sem avaliação visual. Dependência licenciada MxM não está no Git.
- Os dois clientes estão abertos, lado a lado na LoginScene, mas não autenticados. O runtime de Motion Matching, multiplayer visual, rampa, veículos, reconexão e desempenho seguem pendentes. Não aprovar visualmente nem publicar antes da homologação manual.
- Production 1.0.34, candidata 1.0.35, backend, Neon, migrations, Launcher e Stable não foram alterados. Detalhes e caminhos em `Documentation/Etapa8.16-MotionMatching-MxM-2026-12-22.md`.

##### Runtime pareado MxM e candidata Production — 22/12/2026

- Dois clientes QA 1.0.36 v2 chegaram à WorldScene com contas descartáveis locais. O bridge confirmou MxM ativo nos Animator visuais local e remoto; controlador físico, CharacterController, gravidade e rede XYZ permaneceram responsáveis pelo movimento, com root motion desligado.
- O percurso QA pelo controlador real cobriu parada/idle, caminhada, corrida, giros/direções, rampa/plataforma temporária, queda e aterrissagem. Y local/remoto variou 0,08–2,56–0,08 m nos dois lados; no final ambos repousaram em Y=0,08 m. Captura: `Documentation/Etapa8.16-2026-12-22/Evidence/mxm-world-runtime-final.png`. Veículos com MxM não foram testados nesta rodada; este não é teste Production.
- Release Production 1.0.36 compilada no projeto Unity original: Windows x64, sem `Development Build`, quatro cenas oficiais, 206.985.375 bytes. Busca na saída não encontrou localhost nem marcadores QA conhecidos. Rampa/harness depende de Editor/Development e não está na lista de cenas Release. Build Production 1.0.34 preservada.
- MxM 2.3.2/dataset foram importados sob licença local; fontes e dados do Asset Store não serão adicionados ao Git nem distribuídos como assets independentes. A Release incorpora apenas conteúdo do jogo. Detalhes em `Documentation/Etapa8.16-2026-12-22/Production-1.0.36-MxM.md`.
- Stable permanece bloqueado: `render.yaml` desliga deploy automático e `/health` não expõe SHA Live. A alteração remove o hook pre-deploy Prisma para respeitar a proibição de migrations nesta publicação; o Render Dashboard precisa publicar o commit e confirmar o SHA v2 Live. Nenhuma migration, alteração de banco ou publicação Stable foi feita. Launcher 1.1.3 permanece; retomada e atualização incremental não foram testadas.

##### Correção dos braços MxM e ciclo de veículo — 22/12/2026

- Causa: a máscara do layer MxM incluía braços/cabeça e `BodyAnimation` deixava de alimentar parâmetros do Animator ARTIGO33 enquanto MxM estava ativo. Aplicada máscara de locomoção MxM sem braços/cabeça; o Animator original mantém idle/balanço dos braços nos dois lados. Nenhuma rotação artificial foi adicionada. MxM suspende a trajetória antes dos clips de veículo e retorna após sair.
- QA 1.0.36 pareado no backend local: caminhada, corrida, giros e paradas, MxM ativo em Animator local/remoto; instrumentação mostrou variação angular nos braços locais e remotos. Cenário plano permaneceu em Y=0,080 m. A validação vertical dinâmica anterior continua preservada e sem alterações no protocolo.
- O ciclo de veículo válido confirmou lease do servidor, reserva local `clear`, sentado, dirigindo, saída solicitada/concluída e `mxm-resumed=True`. Tentativas anteriores foram invalidadas por janela sem foco e posição temporária QA antiga abaixo do terreno; processo local reiniciado, sem tocar Production.
- Production 1.0.36 foi recompilada como Release Windows x64, quatro cenas oficiais, 207.001.194 bytes. Harness/rampa QA permanece `DEVELOPMENT_BUILD`-only e fora da lista Release. A candidata não foi publicada.
- `origin/main` ainda termina em `12efaf45b6402b28b531f648a3a29dbac74e69cc`; deploy manual Render continua necessário. O manifesto declarativo não contém `preDeployCommand`, mas a configuração separada do Dashboard não foi inspecionada. Stable segue bloqueado até confirmar o SHA v2 Live e testar distribuição incremental/retomada.
- Relatório e telemetria filtrada sem credenciais: `Documentation/Etapa8.16-2026-12-22/MxM-Arms-Vehicle-QA.md` e `Evidence/mxm-arms-qa-client-*-telemetry.txt`.

### Etapa 8.16 — handoff dos clips de veículo e candidata Production 1.0.36

- Os clips e estados originais `Entering Car`/`Exiting Car` foram confirmados no `Driver.controller` e permanecem usados pelo `VehicleDriver`. O MxM é suspenso antes da troca para o controller de motorista e retomado após `Release`; telemetria QA anterior confirma entrada, condução, saída e retomada. Consulte `Documentation/Etapa8.16-VehicleAnimation-Production1.0.36.md`.
- O prefab compartilhado mantém os seis offsets de `A33ManualArmPose` em zero, preservando a pose de mira.
- Production 1.0.36 foi recompilada como Release Windows x64 (4 cenas, 206.988.393 bytes; SHA-256 do executável `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`). A candidata permanece local.
- `/health` Render está `ok`, mas não divulga SHA Live; `render.yaml` exige Manual Deploy. Stable continua em 1.0.34/Launcher 1.1.3. Retomada e atualização incremental não foram testadas; não houve publicação nem migration.
### Publicação Stable Production 1.0.36 concluída — 23/12/2026

- Render `artigo33-api` Live em `577df79` (SHA informado/confirmado no Dashboard pelo proprietário), health `ok`; sem migrations. Neon e dados não foram alterados.
- GitHub Release `game-1.0.36` publicado com 176 assets imutáveis (181 arquivos/176 hashes únicos no manifesto). Pages `stable/game.json` live em 1.0.36; Launcher segue 1.1.3. Manifesto live RSA-PSS/SHA-256 validado; commit Pages `d0dedc3`.
- Atualizador real reutilizou 174 arquivos da instalação 1.0.34, baixou 7 e retomou fragmento Range de 1 MiB; todos os hashes finais foram verificados. HTTPS Range retornou 206. Build Release cumulativa existente: 4 cenas, 206.988.393 bytes; SHA-256 exe `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`.
- Rollback é coordenado: para cliente 1.0.34, reverter backend ao commit anterior ao gate v2 (`e51b91e^`) e só então retornar catálogo game a 1.0.34. Detalhes: `Documentation/Etapa8.16-Production-1.0.36-Publicacao.md`.

### Reprovação do MxM e rollback seletivo — candidata 1.0.37

- O proprietário reprovou MxM 2.3.2 após teste Stable. A integração do MxM e ferramentas/preview exclusivos foram removidos seletivamente; a pilha Animator ARTIGO33 e animações de veículo foram restauradas do checkpoint `86e83da`. Controllers `A33Locomotion78/76H`, `Driver.controller` e clips `Entering Car`/`Exiting Car` conferidos com blobs idênticos ao checkpoint.
- `WorldPresence`/backend e protocolo XYZ não foram alterados. Unity compilou candidata Production 1.0.37 (Release x64, quatro cenas, 141.906.206 bytes), ainda não executada em runtime nem publicada.
- Na etapa inicial da execução, as capturas QA eram escuras e não comprovaram mira ou animações de veículo. O proprietário autorizou publicar após smoke test e fará esses testes manualmente; o status final está registrado abaixo. Render não foi alterado (SHA informado `577df79`). Detalhes: `Documentation/Etapa8.16-Rollback-MxM-1.0.37-2026-12-22.md`.
- Atualização após autorização do proprietário: Production 1.0.37 foi publicada em `game-1.0.37`, catálogo Stable HTTPS em 1.0.37, Launcher 1.1.3. RSA-PSS/SHA-256, 180 entradas/175 hashes, tamanhos e digests dos assets conferidos; download integral de blob e Range 206 validados. Smoke test: processo iniciou e fechou normalmente.
- O proprietário dispensou validação visual automatizada e fará a homologação manual pelo Launcher. Mira, movimentação visual detalhada e animações de entrada/saída de veículo permanecem pendentes, não aprovadas. Backend Render segue SHA informado `577df79`; nenhuma migration ou alteração em Neon.

### Escala visual do personagem — Production 1.0.38

- Escala uniforme 90% aplicada somente à raiz visual compartilhada do prefab; local e remoto usam o mesmo visual. Corpo/animações originais preservados. Física, collider, câmera, veículos e protocolo não foram modificados; MxM continua removido.
- Smoke test da candidata aprovado. Production 1.0.38 publicada em GitHub Releases e Stable; 180 entradas, 175 blobs únicos, RSA-PSS/SHA-256, hashes e amostra HTTPS verificados, Range 206. Homologação visual de tamanho e posição dos pés aguarda o proprietário. Release 1.0.37 permanece para rollback. Detalhes: `Documentation/Etapa8.16-EscalaPersonagem-Production-1.0.38.md`.

### Etapa 8.16 — pacotes de locomoção normal e pistola — candidata Production 1.0.39

- Os FBXs usados foram importados como Humanoid (`CreateFromThisModel`); clips referenciados têm `isHumanMotion=true` e Avatars válidos. `ArmatureAvatar` permanece válido; o prefab visual segue em escala uniforme 0,9.
- Árvores 2D instaladas em `A33Locomotion78` e `A33Locomotion78_SmartphoneTransformMaskTest`, preservando camadas de mira, pose da pistola e smartphone. `IsEquipped` alterna suavemente entre árvores normal e pistola nos presenters local/remoto. Root Motion, controle físico e protocolo XYZ não mudaram.
- O ciclo `Run_S` anterior segue para ré, ausente no pacote normal. Pistola usa idle, walk/run frontal e reverso, strafe e arcos diagonais. Clipes discretos de giro, salto e ajoelhar não foram conectados sem gatilho/estado correspondente; não há clipes dedicados de partida/parada.
- Release Windows x64 1.0.39 compilada; smoke test básico (12 s, saída normal) aprovado. Homologação visual manual segue com o proprietário. Release 1.0.38 é o rollback.
- Stable publicado: GitHub Release `game-1.0.39`, catálogo Pages live 1.0.39 (Pages commit `f3329de`), Launcher 1.1.3. Manifestos live/versionados válidos RSA-PSS/SHA-256; 180 arquivos, 175 assets únicos, digests GitHub conferidos, download de amostra hash-validado e Range 206/65.536 bytes. Render `577df79`, Neon e dados persistentes sem alterações; nenhuma migration. Release 1.0.38 preservada. Detalhes: `Documentation/Etapa8.16-LocomotionPacks-Production-1.0.39.md`.

### Reprovação da locomocao 1.0.39 e rollback seletivo — candidata 1.0.40

- O proprietário reprovou a locomocao de 1.0.39. Os controllers `A33Locomotion78` e `A33Locomotion78_SmartphoneTransformMaskTest` foram restaurados byte a byte de `c48b9b5`; os clips FBX adicionados ao commit 1.0.39 foram removidos do source rastreado. Os arquivos que ja existiam no workspace, fora do commit de integracao, foram preservados.
- Scale visual 0,9, clips/mira/veiculos originais, protocolo XYZ e funcionalidades anteriores preservados; Motion Matching segue desativado/ausente. Candidata Production 1.0.40 compilada e smoke test de abertura/fechamento passou. 1.0.38 preservada para rollback.
- Production 1.0.40 publicada no GitHub Release `game-1.0.40`; Stable Pages live 1.0.40 (Pages commit `645e872`), Launcher 1.1.3. RSA-PSS/SHA-256 valido; 180 arquivos/175 assets, sem digest ausente ou divergente; download HTTPS amostrado com SHA correto e Range 206/65.536 bytes. Render `577df79`, Neon e dados nao alterados; sem migration. Release 1.0.38 permanece disponivel para rollback.

### Production 1.0.41 — efeitos audiovisuais de disparo

- Ajuste visual pontual: burst de muzzle flash breve, alcance de luz aumentado moderadamente, recoil visual reversível levemente reforçado e microvibração render-only de 65 ms, com posição/rotação da câmera restauradas ao fim de cada render. Tiros remotos confirmados usam o mesmo flash e clip da arma.
- Dano, precisão, cadência, trajetória, física, regras de combate, animações de veículo, escala 0,9 e protocolo não foram alterados. Release x64 compilada no Unity 6000.6.1f1, 4 cenas oficiais, 141.911.032 bytes, sem Development Build. Smoke: abriu, permaneceu ativo por 12 s e saiu normalmente (exit 0).
- 1.0.40 permanece como rollback. Render/Neon/dados/migrations sem alteração. Testes visuais e multiplayer foram dispensados e não são declarados aprovados. O catálogo Stable aguarda assinatura local, upload dos assets e atualização atômica de Pages.
### Stable Production 1.0.41 publicada — efeitos audiovisuais de disparo

- Publicação concluída em `game-1.0.41`; Launcher 1.1.3. Pages commit `0676569`; manifesto Stable público e manifesto versionado validados RSA-PSS/SHA-256.
- 180 caminhos no manifesto, 175 blobs únicos; os 175 assets do GitHub Release conferem em nomes, tamanhos e SHA-256. Download HTTPS do executável validou SHA-256 `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`; HTTP Range retornou 206/65.536 bytes.
- Smoke de Production 1.0.41 passou. 1.0.40 mantida para rollback. Visual/multiplayer automatizados dispensados; homologação manual do proprietário pendente. Render `577df79`, Neon e dados persistentes preservados; sem migrations.
### Production 1.0.42 — refinamento audiovisual dos disparos

- Partindo dos valores homologados em 1.0.41: recoil dos braços 4,2 → 5,46 (+30%); amplitude da câmera +40% (3,5 → 4,9 mm, 0,22 → 0,308° e roll 0,08 → 0,112°); flash +20% (0,30 → 0,36 e núcleo 0,15 → 0,18). Reação curta do tórax acompanha o envelope de recoil e é restaurada junto à pose Humanoid a cada frame, sem acúmulo.
- Build Release x64: Unity 6000.6.1f1, 4 cenas, 141.911.034 bytes, sem Development Build. Smoke: ativo por 12 s, encerrado normalmente (exit 0). Testes visuais e multiplayer automatizados dispensados pelo proprietário.
- 1.0.41 permanece para rollback. Sem alterações em backend, Render, Neon, dados, protocolo ou migrations. Assinatura/publicação Stable em andamento.
### Stable Production 1.0.42 publicada

- GitHub Release `game-1.0.42` e Stable Pages commit `1b4a205`; Launcher 1.1.3. Manifesto público assinado RSA-PSS/SHA-256 validado.
- 180 caminhos/175 blobs; 175 assets no Release, 0 ausentes e 0 divergências de tamanho/digest. Download HTTPS do exe: 667.136 bytes, SHA-256 confere; Range 206 com 65.536 bytes. Production 1.0.41 permanece rollback.
- Smoke test aprovado; validação visual/multiplayer automatizada dispensada, homologação do proprietário pendente. Render/Neon/dados persistentes sem alteração; nenhuma migration.

### Production 1.0.43 — reação ao disparo (23/12/2026)

- Tronco de 1,4° para 1,82° (+30%) no mesmo ciclo de recoil local e remoto. Screen Shake local +15% nos três componentes, mantendo 65 ms e restauração da câmera após renderizar.
- Sem mudanças em braços, mira, efeitos de boca, Animator, BodyAnimation, locomoção, escala 0,9, física, rede ou serviços. Sem migrações.
- Unity 6000.6.1f1 Release Windows x64, quatro cenas, 141.911.032 bytes. Smoke sem login por mais de 12 s, fechamento normal via WM_CLOSE (código 0).
- Homologar conforto em rajadas e reação local/remota após reconexão. Stable 1.0.42 preservada para rollback. Manifesto RSA-PSS/SHA-256 e 180 hashes locais validados.
- Publicada no Launcher Stable 1.1.3. Release game-1.0.43, Pages 19209fe, código 64b4f0e. Catálogo público idêntico ao assinado, RSA-PSS/SHA-256 válido. 175 arquivos únicos com tamanho e digest conferidos. Download do executável validado por SHA-256 e Range HTTP 206 de 65.536 bytes. Homologação manual pendente.

### Etapa 9.1 — candidata 1.0.44 (23/12/2026)

Base Stable 1.0.43 em `02dba8e`. Apenas backend. Civil mantém o código UNEMPLOYED e nível geral inicial 1. POLICE, CRIMINAL e BUSINESS representam Policial, Bandido e Empresário. Civil pode permanecer sem formação indefinidamente. Nível de carreira 0 enquanto Civil, 1 no ingresso, patente 0 indica ausência de patente.

- Formação desde o nível 1. Troca invalida a tentativa anterior sem alterar XP geral. Ingresso permanente exige nível geral 10 ou superior, objetivos e aprovação final, sem tempo mínimo.
- Operações internas com propriedade, bloqueio por personagem e histórico transacional. XP geral mantém a curva existente. XP cumulativo de classe independente, oito patentes por classe com requisitos de XP e missões distintas. Dois identificadores opcionais de facção sem conteúdo.
- Configuração de objetivos, missões e patentes vazia por padrão. Ingresso e promoções permanecem bloqueados até autorização do conteúdo. Sem rotas novas, cliente, mapa ou interfaces.
- Build e validação Prisma aprovados. PostgreSQL nativo descartável e teste de migração com dados existentes, 48/48 testes aprovados. Sem homologação multiplayer em clientes reais.
- Pendente de autorização para QA e implantação. Conferir backup e rollback antes de aplicar `20261223000100_character_training` e só depois implantar o backend. Não remover colunas com progresso salvo. Nenhuma alteração em Neon, Render ou Launcher Stable.
## 9.2 — Missões no backend · candidata 1.0.44

- Catálogo interno vazio até aprovação do conteúdo. Usar chaves novas ao mudar objetivos ou recompensas. Sem rotas públicas.
- Missões gerais e de classe são únicas por personagem. Formação e prova final usam a tentativa da 9.1. Trocar de formação invalida o progresso anterior. Estados persistidos ACTIVE, READY e COMPLETED.
- Eventos do servidor validam dono, classe, formação, nível e objetivos na transação. XP geral opcional de 100 nas missões gerais e de classe. XP de classe conforme regras da 9.1. A prova final permite ingresso a partir do nível 10 com formação completa.
- Build, Prisma e 50/50 testes locais aprovados em PostgreSQL nativo descartável. Reconexão e multiplayer em clientes reais ainda não homologados.
- QA e implantação pendentes. Verificar backup e rollback antes de aplicar 20261223000200_missions após a migration da 9.1. Preservar MissionRun em reversão do backend. Sem aplicação no Neon ou publicação em Render e Stable.

## Diagnóstico Neon do checker (23/12/2026)

- O checker oficial autentica nos endpoints direto e pooled, valida identidade e checksums. Adicionado diagnóstico sanitizado que percorre `cause` e `AggregateError.errors`; o relatório agora nomeia migrations pendentes.
- `neon:check`: 16 aplicadas, checksums válidos, sem falha/inconsistência; pendem `20261223000100_character_training` e `20261223000200_missions` (etapas 9.1 e 9.2). Nenhuma migration foi executada.
- Build aprovado. Testes: 49 aprovados, 0 falhas, 1 ignorado (concorrência exige PostgreSQL local). Backup não iniciado porque checker reporta migrations pendentes e não foi validada restauração atual nesta tarefa.

## 23/12/2026 — 1.0.44 em validação local sobre 241b071

- Production permanece em 1.0.43 (origin/main 02dba8e). Sem escrita no Neon, push, deploy Render, build Unity, assinatura ou publicação. Nenhuma alteração de senha. O host de Backend/.env corresponde ao host Production do script oficial. Sonda Prisma e duas execuções de neon:check passaram, com 16 migrations válidas e duas pendentes. Falha intermitente anterior não reproduzida, causa não determinada.
- Executei pg_dump diretamente antes de identificar a exigência de confirmação de rotação no script oficial. Cópia diagnóstica local production-1044-1798041012085.dump com SHA-256 ae65db87cb205f3d4bc92ef3585c245736fbe6d21dba44893207956511f01b54. Esta cópia não satisfaz o procedimento de publicação.
- Restauração PostgreSQL 18.7 em loopback revelou finais de linha mistos em character_training. Normalizado conforme o blob Git e fixado LF nas migrations sem alterar SQL ou flexibilizar o checker. Nova restauração com 16 migrations, aplicação exclusiva de 20261223000100_character_training e 20261223000200_missions, 18 checksums válidos e conteúdo anterior de characters preservado. Instâncias temporárias encerradas e removidas.
- Build backend e schema Prisma aprovados. 50/50 testes em banco nativo separado, inclusive concorrência. Assets, Packages e ProjectSettings versionados idênticos a 02dba8e. Cópias locais de 42 arquivos conferidas em Backend/.local/unpublished-241b071. Editor original preservado. Compatibilidade parcial. O novo trigger restringe mudanças de carreira, sem chamadas ao método transition no backend 1.0.43. Rollback real e multiplayer não homologados.
- Bloqueios para publicação incluem comprovar rotação PostgreSQL e atualização no Render e .env, confirmar rotação Alpha e proteção privada. Repetir backup e restauração oficiais após confirmação. Validar rollback antes de migrar Production. Preservar dados de treinamento e MissionRun. Confirmar acesso ao deploy Render, que não é automático.

## 23/12/2026 — Pré-publicação 1.0.44 sobre 373c7da

- Sem recompilar o jogo. Smoke headless de 10 s sem erro, encerrado pelo teste. Windows x64, Unity 6000.6.1f1, versão interna 1.0.44, 879 blocos UnityFS descompactados, endpoint Production e cenas LoginScene, CharacterSelectionScene, CharacterCreationScene e WorldScene em ordem. Sem validação gráfica, login ou multiplayer.
- Publisher Release compilado sem avisos. Launcher/out/preflight-1.0.44 contém inventory.json e 175 blobs SHA-256 verificados para 180 arquivos (141673418 bytes), sem assinatura ou índice novo. O pack oficial deve revalidar a fonte e usar o histórico Stable original. Manifestos públicos 1.0.43 e Launcher 1.1.3 verificados com RSA-PSS. Rollback local 180/180, diferenças na 1.0.44 apenas em boot.config e data.unity3d. Cópias locais preservadas 42/42.
- Backup artigo33-production-20261223-125933.dump SHA-256 54F3BF248F390FDF8E2E4C7ED16ECE598A261A59A244C6798B5906EDA9F7C91D. Restore-Verify em PostgreSQL 18.7 SCRAM loopback, 34 tabelas, 16 checksums. Prisma deploy local das duas pendências, 18 checksums válidos. A comparação inicial de personagens incluiu colunas novas. Repetição limitada às colunas anteriores confirmou igualdade nas 33 tabelas de dados. Instâncias encerradas, diretórios privados Backend/.local/check44-* mantidos sem exclusão.
- Backend 02dba8e com Prisma anterior e backend atual passaram assertSchemaCompatibility e leitura dos dois perfis com resultados iguais na cópia migrada. Escrita SQL sem mudança de carreira revertida. O trigger impede transição direta do teste legado, sem chamada no runtime anterior. Não desfazer migrations nem apagar MissionRun ou treinamento no rollback. Reconexão e sessões reais não validadas.
- origin/main 02dba8e, Render /health ok, Neon direto e pooled com 16 aplicadas e duas pendentes. Sem alteração remota. Confirmar rotação prévia do PostgreSQL e configuração do Render, modo privado e convite específico. PasswordRecovery só possui entrega exercitada em teste. Exigir procedimento administrativo autorizado com identidade verificada, entrega privada de uso único, rotação da senha exposta e invalidação de sessões antes de migrar. Sem assinatura, publicação ou sincronização do Editor.
