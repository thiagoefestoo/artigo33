# Artigo33

## Multiplayer online

- Todas as funcionalidades atuais e futuras devem ser compatíveis com multiplayer online. Ao alterar uma funcionalidade, revise seu comportamento para o jogador local, jogadores remotos e reconexões.
- Reutilize a rede, a autenticação e os identificadores do projeto. O servidor valida propriedade, permissões e comandos e determina o estado compartilhado, incluindo movimento, combate, inventário, equipamentos e tempo do mundo. Predição local deve admitir reconciliação. Nunca use PlayerPrefs ou o relógio do cliente como autoridade online.
- Somente o dono local lê entrada, controla câmera e cursor ou abre TAB, smartphone e inventário. Mantenha telas, conteúdo privado, preferências e calibrações no cliente do dono. Replique apenas o estado público necessário para representar ações e equipamentos.
- Instâncias remotas consomem estados confirmados, sem executar comandos locais. Preserve Animator, IK e calibrações. Isole simulações offline e nunca as promova automaticamente a estado online após falhas de conexão.
- Informe lacunas de sincronização, migrações e dependências de implantação. Não trate validação local como comprovação multiplayer.

## Contas fixas de teste

- Reutilize as contas e personagens já existentes no PostgreSQL isolado. Use preferencialmente os dois fixtures `game-test-account.json` e `game-test-account-2.json` mantidos em `%TEMP%\Artigo33LauncherTestSecrets`; leia credenciais somente em memória e nunca as copie para o repositório, comandos registrados ou relatórios.
- Não crie contas ou personagens para cada execução, não exclua fixtures existentes e não use contas do Neon oficial em testes locais. Justifique e obtenha autorização antes de criar outro fixture.
- Mantenha perfis de cliente separados por instância durante testes simultâneos e confirme que cada sessão usa conta e personagem distintos.
- Conta adicional de QA autorizada em 21/12/2026: reutilize `%TEMP%\Artigo33LauncherTestSecrets\qa-account-8.6.1.json` para testes de autenticação. Ela ainda não tem personagem; não crie um sem autorização explícita. Não crie outra conta em execuções futuras sem justificativa e autorização.
