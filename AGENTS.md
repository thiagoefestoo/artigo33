# Artigo33

## Multiplayer online

- Todas as funcionalidades atuais e futuras devem ser compatíveis com multiplayer online. Ao alterar uma funcionalidade, revise seu comportamento para o jogador local, jogadores remotos e reconexões.
- Reutilize a rede, a autenticação e os identificadores do projeto. O servidor valida propriedade, permissões e comandos e determina o estado compartilhado, incluindo movimento, combate, inventário, equipamentos e tempo do mundo. Predição local deve admitir reconciliação. Nunca use PlayerPrefs ou o relógio do cliente como autoridade online.
- Somente o dono local lê entrada, controla câmera e cursor ou abre TAB, smartphone e inventário. Mantenha telas, conteúdo privado, preferências e calibrações no cliente do dono. Replique apenas o estado público necessário para representar ações e equipamentos.
- Instâncias remotas consomem estados confirmados, sem executar comandos locais. Preserve Animator, IK e calibrações. Isole simulações offline e nunca as promova automaticamente a estado online após falhas de conexão.
- Informe lacunas de sincronização, migrações e dependências de implantação. Não trate validação local como comprovação multiplayer.
- O smartphone existente foi aprovado pelo proprietário. Preserve seu shell, dimensões, cores, tipografia, apps, navegação, atalhos e animações; só acrescente acesso a recursos quando explicitamente autorizado, sem reformular os elementos existentes.

## Direção permanente do projeto

- O ARTIGO33 é um RPG online de mundo aberto com identidade, regras e sistemas próprios. Desenvolva uma cidade persistente e integrada com economia, progressão, profissões, estabelecimentos, veículos, propriedades, inventário, comércio, organizações, territórios e interações sociais; não copie marcas, interfaces, assets ou sistemas proprietários de outros jogos.
- Estabelecimentos, itens, saldos, lojas e demais dados compartilhados devem usar definições centrais e validação autoritativa do servidor. Toda interface nova fora do smartphone reutiliza `Artigo33UiTheme` e `Artigo33WorldUi`; o smartphone conserva sua identidade visual aprovada.
- Interfaces e sistemas já aprovados não devem receber reformulação visual ou funcional sem autorização expressa. Novos recursos devem se integrar aos componentes existentes sem mudar sua apresentação aprovada; qualquer correção visual deve ficar limitada ao componente autorizado e manter seu comportamento.

## Contas fixas de teste

- Reutilize as contas e personagens já existentes no PostgreSQL isolado. Use preferencialmente os dois fixtures `game-test-account.json` e `game-test-account-2.json` mantidos em `%TEMP%\Artigo33LauncherTestSecrets`; leia credenciais somente em memória e nunca as copie para o repositório, comandos registrados ou relatórios.
- Não crie contas ou personagens para cada execução, não exclua fixtures existentes e não use contas do Neon oficial em testes locais. Justifique e obtenha autorização antes de criar outro fixture.
- Mantenha perfis de cliente separados por instância durante testes simultâneos e confirme que cada sessão usa conta e personagem distintos.
- Conta adicional de QA autorizada em 21/12/2026: reutilize `%TEMP%\Artigo33LauncherTestSecrets\qa-account-8.6.1.json` para testes de autenticação. Ela ainda não tem personagem; não crie um sem autorização explícita. Não crie outra conta em execuções futuras sem justificativa e autorização.

## Ambientes e publicação

- Development é para Unity Editor, backend local e banco PostgreSQL isolado ou uma branch Neon de desenvolvimento identificada e confirmada. Nunca permita que testes locais escrevam no Neon oficial. Antes de operações com dados, confirme o destino efetivo do processo e não confie apenas na URL do cliente.
- Stable é o canal Windows x64 dos jogadores: backend público autorizado, Neon oficial, HTTPS/WSS e atualizações assinadas. Só configurações Release podem usar os endpoints Stable; builds de QA/Development não podem ser publicadas nesse canal.
- O projeto Unity principal em `Assets/` é a fonte oficial de código, cenas e interfaces. Builds/clones servem apenas como artefatos derivados de teste ou publicação.
- Construção de ruas, casas, prédios e demais partes da cidade é manual pelo proprietário usando ProBuilder. Não gerar a cidade automaticamente nem editar os 18 agrupamentos sem solicitação.
- Atualizações Stable são preparadas pelo Publisher e consumidas pelo Launcher. Preserve hashes SHA-256, assinatura RSA-PSS/SHA-256, HTTPS e a publicação atômica do índice; nunca distribuir chaves privadas.
- O acesso privado da Alpha deve ser ativado por configuração segura no backend e incluir somente convidados. Nunca colocar listas privadas ou credenciais no Git, cliente ou chat.

## Autenticação do cliente

- Toda inicialização do executável começa na tela de login com e-mail e senha vazios. Nunca guardar senha, access token ou refresh token entre execuções; tokens podem existir somente em memória durante a sessão ativa para renovação e reconexão.
- O retorno à seleção mantém a sessão em memória. Desconectar e sair fazem logout best-effort e limpam a sessão local; encerramentos inesperados não podem deixar credenciais locais utilizáveis no próximo processo.
- O Launcher só instala, atualiza, verifica e inicia o executável. O backend valida credenciais e autorização; cenas de seleção, criação ou mundo não devem aceitar navegação sem sessão autenticada.
- Respostas genéricas de login podem representar credencial inválida ou bloqueio pela allowlist privada. Não desligue a Alpha privada para diagnosticar; verifique o convite específico no serviço e não peça nem escreva senhas no chat, código, logs ou commits. A senha exposta anteriormente deve ser rotacionada antes de publicar.

## Publicação, fullscreen e negociação

- O cliente inicia cada processo em fullscreen sem bordas na resolução nativa. Preferências antigas de modo janela não substituem o padrão no próximo processo; alterações manuais permanecem válidas durante a sessão.
- QA permanece isolado. Builds QA usam somente endpoints QA; o Launcher Stable e builds Production usam somente endpoints Production. O cliente nunca acessa PostgreSQL diretamente.
- Fluxo permanente: implementar, testar, validar QA, corrigir, obter aprovação manual quando necessária, conferir migrações/backup/rollback, migrar e publicar backend Production, validar serviços, produzir build Production, assinar/publicar catálogo Stable, validar Launcher e registrar checkpoint. Não publicar com falha crítica ou aprovação pendente.
- Comércio direto entre jogadores é sempre servidor-autoritativo, transacional, versionado, bilateral e idempotente. Posição vem da sessão multiplayer validada pelo servidor; não aceitar posição de trade do cliente. Cada novo fluxo deve cancelar negociações ao desconectar, morrer, trocar personagem, exceder o alcance ou expirar.
