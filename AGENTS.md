# Artigo33

## Multiplayer online

- Todas as funcionalidades atuais e futuras devem ser compatíveis com multiplayer online. Ao alterar uma funcionalidade, revise seu comportamento para o jogador local, jogadores remotos e reconexões.
- Reutilize a rede, a autenticação e os identificadores do projeto. O servidor valida propriedade, permissões e comandos e determina o estado compartilhado, incluindo movimento, combate, inventário, equipamentos e tempo do mundo. Predição local deve admitir reconciliação. Nunca use PlayerPrefs ou o relógio do cliente como autoridade online.
- Somente o dono local lê entrada, controla câmera e cursor ou abre TAB, smartphone e inventário. Mantenha telas, conteúdo privado, preferências e calibrações no cliente do dono. Replique apenas o estado público necessário para representar ações e equipamentos.
- Instâncias remotas consomem estados confirmados, sem executar comandos locais. Preserve Animator, IK e calibrações. Isole simulações offline e nunca as promova automaticamente a estado online após falhas de conexão.
- Informe lacunas de sincronização, migrações e dependências de implantação. Não trate validação local como comprovação multiplayer.
