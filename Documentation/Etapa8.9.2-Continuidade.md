# Etapa 8.9.2 — autenticação interativa por execução

Base: `463ce47`. Os códigos e leituras desta etapa ficaram em QA/desenvolvimento. Nenhuma conta/personagem foi criada, nenhum dado foi excluído, e não houve alteração de Render ou Neon.

## Causa e correção

- Causa: `TokenManager` guardava o refresh token protegido por DPAPI em `Application.persistentDataPath`. `LoginSceneController.Start()` e a tela legada `MainMenuController` chamavam `AuthManager.Restore()`, que consultava o perfil e entrava na seleção sem o jogador digitar as credenciais.
- Agora `Restore()` sempre descarta sessão: não lê token de disco, remove arquivos legados `artigo33-session-*.dat*` e retorna falso. `Save()` mantém access/refresh apenas em memória; renovação de access token durante a execução continua usando o refresh token em memória. `Clear()` apaga a sessão da memória.
- `LoginSceneView.Awake()` esvazia e-mail, usuário de cadastro e senha sem alterar tema/layout. Logout/Desconectar revoga a sessão no servidor e limpa localmente. Sair tenta logout e limpa em `finally`; se a rede não permitir logout, o executável fecha sem deixar token local.
- `GameManager` redireciona seleção, criação e mundo ao Login se não houver uma sessão em memória. O servidor continua sendo a autoridade: endpoints exigem bearer válido, login valida e-mail/senha, e o handshake de mundo valida o token e personagem.

## Neon, somente leitura (21/12/2026)

Branches consultadas no projeto `artigo33`:

| Ambiente | Branch | Usuários | Personagens | Linhas de inventário | Contas bancárias | Migrations aplicadas | Urban Profile |
|---|---|---:|---:|---:|---:|---:|---|
| QA | `qa-urban-profile` | 3 | 2 | 1 | 4 | 11 | Aplicado; migration `20261220000900_urban_profile` confirmada |
| Produção | `production` | 3 | 2 | 1 | 2 | 10 | Pendente; coluna `career` ainda ausente |

A branch `backup-pre-urban-profile` permanece no Neon; não foi alterada. O banco `a33_restore7_20261220` também não foi usado. Todas as consultas de contagem/migration foram executadas em transação read-only e revertidas.

`refresh_tokens` armazena somente o hash dos tokens. Contagem observada: QA 91 registros/8 ativos não revogados e não expirados; produção 87/7. Cadastro usa Argon2id para `password_hash`. Os 8/7 são sessões anteriores existentes e não foram revogadas nesta inspeção. A versão nova não consegue consumi-las de outra execução porque os tokens não são mais persistidos pelo cliente.

O arquivo `.env.qa` aponta para QA/neondb, com host pooler e host direto esperados correspondentes à branch QA. `Backend/.env` foi mapeado pela API Neon para production/neondb. O endpoint Render `https://artigo33.onrender.com/health` respondeu `ok`. O estado de produção segue no último deploy conhecido, commit `a34a90e`; esta etapa não publicou backend nem schema. Urban Profile requer migration e backend de versão compatível antes de existir em produção.

## Testes executados

- Probe local de sessão passou: arquivo legado sintético removido; `Restore()` não autenticou; tokens sintéticos foram mantidos em memória após `Save()` sem arquivo criado; `Clear()` removeu a sessão. Nenhum token real foi usado no probe.
- QA API: `GET /characters` sem autenticação retornou 401; senha incorreta retornou 401. Os dois fixtures locais de teste também retornaram 401; consulta read-only confirmou que seus e-mails não existem na branch `qa-urban-profile`. Não foram feitas tentativas adicionais nem criadas contas. Login válido, refresh/reconexão, personagem, inventário e entrada na WorldScene precisam de credenciais QA válidas do proprietário.
- Unity 6.6 compilou QA Windows x64 1.0.15, cinco cenas. Publisher local assinou o catálogo 1.0.15 com 315 arquivos; todos os blobs existem e o SHA-256 do executável confere com a entrada do manifesto.
- Backend QA permanece saudável em `127.0.0.1:3001`; distribuição HTTPS local em `localhost:18443`; Launcher QA 1.1.2.
- Não executados nesta etapa: abertura/fechamento real do jogo, inspeção visual dos campos vazios em Play Mode, atualização e botão Jogar no Launcher, login válido, retorno entre cenas, logout HTTP manual, encerramento inesperado real e reconexão de WorldScene. A falha dos fixtures não foi substituída por uma conta nova.

## Teste manual da QA 1.0.15

No Launcher QA 1.1.2, clique **Instalar** e depois **Jogar**. Confirme que LoginScene apresenta e-mail e senha vazios. Use credenciais válidas já existentes em QA sem compartilhá-las no chat; teste depois senha incorreta. Volte à seleção e confirme que a sessão permanece na execução atual. Use ESC → Desconectar, confirme LoginScene vazia, feche o jogo (inclusive pelo Gerenciador de Tarefas) e abra novamente; a próxima execução deve voltar ao login. Não reutilize o executável 1.0.14 para validar a regra, pois ele ainda contém restauração automática.

Infraestrutura continua configurável para futura migração à Altare. Nenhuma publicação, migration ou push foi executado.
