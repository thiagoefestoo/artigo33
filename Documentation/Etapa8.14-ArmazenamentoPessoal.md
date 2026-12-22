# Etapa 8.14 — Sistema central de armazenamento pessoal e depósitos

## Resultado técnico

- Migration aditiva `20261221000500_personal_storage` aplicada somente na branch QA `qa-urban-profile`, banco `neondb`. Prisma informou 16 migrations aplicadas e nenhuma pendente após a operação. Produção não foi alterada.
- `StoragePoint`, `StorageContainer`, `StorageItem`, `StoragePermission` e `StorageOperation` compõem o modelo; conteúdo é separado da definição do item e reutiliza o catálogo central.
- O backend valida personagem autenticado, propriedade, ponto ativo, posição observada pelo servidor, raio, item armazenável, quantidade, capacidade por slots/peso, equipamento, idempotência e concorrência. Depósito/retirada e histórico são gravados transacionalmente. O endpoint de histórico é restrito ao proprietário.
- Configuração QA `qa.personal.deposit`: ponto temporário ativo em `(0,0,0)`, raio 4,5 m, 30 pilhas/50 kg. A posição é configurável; não é compilada como coordenada fixa no cliente. O sincronizador recusa qualquer ambiente que não seja QA e não apaga definições.
- Cliente Unity: `StorageDefinition`, janela administrativa do Editor (`ARTIGO33 > Economia > Catálogo de Armazenamentos`) e interface de dois painéis no mundo, integrada à prioridade de interação existente. Cursor/foco utiliza o gerenciador existente; ESC fecha primeiro o depósito. Multiplayer não é pausado.

## Evidências e limites

- `npm run build` do backend aprovado.
- Suíte Node/PostgreSQL isolado: 45 aprovados, 0 falhos, 1 ignorado (teste PostgreSQL nativo com workers/conexões concorrentes). O teste novo cobre depósito/retirada, repetição idempotente, ID reutilizado com payload conflitante, acesso não autenticado/não proprietário, item protegido, raio, capacidade, concorrência e histórico; limpa somente as fixtures próprias.
- Sincronização QA confirmou o destino `qa-urban-profile/neondb` e não alterou proprietários, conteúdo existente ou removeu pontos. `migrate:qa` confirmou 16 migrations e nenhuma pendente.
- Unity Windows x64 QA 1.0.33 compilada a partir do clone local de build (5 cenas; `Builds/LauncherStable/Test/UnityQA-1.0.33/`). A compilação passou após corrigir um initializer de quantidade. O Editor principal permaneceu aberto.
- A interface não foi validada em runtime: autenticação QA continua sendo bloqueio conhecido. Não declarar revisão visual, clique real ou multiplayer manual aprovados.
- A atualização do catálogo QA não foi assinada. A chave privada QA existente não foi localizada; a versão do Launcher 1.1.2 confia na chave pública já embutida. A build local, portanto, ainda não está disponível para atualizar pelo Launcher.

## Produção e publicação

Nenhuma migration, escrita em banco, deploy Render ou publicação Stable ocorreu nesta etapa. Último estado documentado antes dela: produção com 10 migrations e cinco pendentes (Urban Profile, Item Catalog, World Item Drops, Central Stores e Player Trade); esta etapa acrescentaria a migration de Storage. Esse número de produção não foi reconsultado e deve ser verificado antes de qualquer mudança.

O pedido posterior de enviar atualizações para produção não remove os bloqueios de segurança: falta localizar/restaurar a chave privada de assinatura compatível com o Launcher atual e validar backup/restauração recente de produção; permanecem as pendências de autenticação e validação manual já registradas. Não foi seguro migrar nem publicar. Para destravar o catálogo QA, indicar apenas o caminho local da chave privada QA criptografada — nunca enviar chave ou senha no chat. Produção requer chave Stable correspondente, backup restaurável e revisão individual das migrations antes de deploy.

## Teste manual futuro

Depois de recuperar a chave de assinatura QA e publicar o catálogo local, iniciar o ambiente QA pelo script existente, entrar em personagem no cliente 1.0.33, aproximar-se do ponto configurado e pressionar E. Validar dois painéis, depósito/retirada, fechamento por ESC, cursor e restauração dos controles. A autenticação deve ser resolvida antes dessa validação.

