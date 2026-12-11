# ARTIGO33 · Fase 1

Para publicar na Render e configurar os perfis de API do Unity, use o [guia atualizado da Fase 2](FASE-2.md).

O projeto Unity 6.6 permanece na raiz com o URP instalado. O cliente usa UnityWebRequest para acessar o serviço REST em `Backend/`. O NestJS usa Prisma com o adaptador PostgreSQL e executa as migrations versionadas por uma conexão direta.

## Desenvolvimento no Windows

1. Abra a raiz no Unity `6000.6.1f1`.
2. Em `Backend/`, execute `npm.cmd ci`.
3. Copie `.env.example` para `.env`. Configure um banco PostgreSQL de desenvolvimento, dois segredos JWT distintos e a porta. Para gerar cada segredo, execute `node -e "console.log(require('node:crypto').randomBytes(48).toString('base64url'))"`.
4. Execute `npm.cmd run schema:validate`, `npm.cmd run build`, `npm.cmd run migrate:deploy` e `npm.cmd start`. A porta padrão é 3000.
5. Execute `Invoke-RestMethod http://127.0.0.1:3000/health`. O serviço consulta o banco e responde com `{"status":"ok"}`; falha de conexão retorna HTTP 503.
6. Abra `Assets/Artigo33/Scenes/LoginScene.unity` e inicie o Play Mode. Cadastre uma conta, crie e selecione um personagem. A cena seguinte exibe o nível, o XP e o saldo reais. Movimente-se com WASD. Para conferir a retomada da sessão no Windows, pare o Play Mode e abra a cena de login novamente.

O Editor e builds de desenvolvimento usam `http://127.0.0.1:3000` quando a URL está vazia. Para uma API hospedada, crie o asset pelo menu **Assets → Create → ARTIGO33 → Configuração da API**, salve como `Assets/Artigo33/Resources/Artigo33Api.asset` e preencha a URL HTTPS pública. O fechamento do Editor preserva o refresh token criptografado pelo DPAPI do usuário do Windows. O access token fica em memória. Em outras plataformas, a sessão desta fase dura enquanto o jogo permanece aberto.

O fluxo de jogo usa quatro cenas registradas no Build Settings. Os controles das telas são criados no Play Mode. `WorldScene` contém uma área de teste URP para movimentação e verificação do HUD.

## GitHub, Neon e Render

1. Versione `Backend/`, `Assets/Artigo33/`, `Documentation/` e o Build Settings junto ao projeto Unity. Inclua `Backend/package-lock.json` e as migrations. O repositório já possui um remoto `origin`. Publique o código na branch que o serviço acompanhará.
2. No Neon, crie um banco ou uma branch dedicada a esta fase. No painel **Connect**, copie a URL pooled para `DATABASE_URL` e a URL direta para `DIRECT_URL`. Preserve os parâmetros TLS do Neon. O host pooled contém `-pooler`. O banco deve estar vazio ou já possuir o histórico de migrations deste backend. [Conexão com Neon](https://neon.com/docs/connect/connect-from-any-app)
3. No Render, crie um **Web Service**, conecte o GitHub, selecione a branch e escolha o runtime **Docker**. Use `Backend` como Root Directory, `./Dockerfile` como Dockerfile Path e `/health` como Health Check Path. [Docker na Render](https://render.com/docs/docker)
4. Em **Environment**, configure `DATABASE_URL`, `DIRECT_URL`, `JWT_SECRET`, `JWT_REFRESH_SECRET` e `NODE_ENV=production`. Use o `PORT` fornecido pela Render. Ajuste `TRUST_PROXY_HOPS` à quantidade de proxies confiáveis no caminho. Durante testes locais mantenha `0`. Sem a configuração do proxy, os limites por IP no serviço podem agrupar clientes que chegam pelo mesmo proxy.
5. Inicie o deploy pelo painel. O Docker compila a aplicação e o comando de entrada executa `prisma migrate deploy` antes de iniciar o servidor em `0.0.0.0`. Em serviços com pre-deploy, configure `npm run migrate:deploy` como comando de pre-deploy e `npm start` como Docker Command para executar as migrations uma vez por deploy. Confira nos logs se as duas migrations foram aplicadas e se o serviço iniciou.
6. Faça um GET na URL pública em `/health`. Use uma branch de homologação para os testes que criam dados. Configure essa URL no Unity e repita o fluxo de login, criação, seleção e HUD.

Os segredos e as connection strings ficam no ambiente do backend. A Unity recebe somente a URL pública da API e os tokens da própria sessão.

## API REST

Enviar JSON nas requisições com corpo. As rotas protegidas requerem `Authorization: Bearer <accessToken>`.

| Método e caminho | Corpo ou resultado |
| --- | --- |
| POST /auth/register | `email`, `username`, `password`. Retorna os tokens e a validade do access token em segundos. |
| POST /auth/login | `email`, `password`. Retorna os tokens. |
| POST /auth/refresh | `refreshToken`. Expede um novo par e revoga o refresh anterior. |
| POST /auth/logout | `refreshToken`. Revoga a sessão. Resposta 204. |
| GET /auth/me | Perfil autenticado e UUID do personagem selecionado. |
| GET /characters | Lista dos personagens da conta. |
| POST /characters | `name` e `appearance` com `body`, `hair` (inteiros de 0 a 31) e `outfitColor` (`#RRGGBB`). |
| GET /characters/:id | Personagem da conta. |
| PATCH /characters/:id | `appearance` com os mesmos campos da criação. |
| POST /characters/:id/select | Persiste a seleção para a conta. |
| DELETE /characters/:id | Exclui o personagem e libera o slot. Resposta 204. |
| GET /progression/:characterId | `level`, `currentXp`, `totalXp`, `xpToNextLevel`. |
| GET /progression/:characterId/history | Até 100 eventos recentes de XP. |
| GET /economy/:characterId | `money`, inteiro em unidades da moeda do jogo. |
| GET /economy/:characterId/transactions | Até 100 operações recentes com valor positivo e tipo CREDIT ou DEBIT. |
| GET /inventory/:characterId | Quantidades e metadados de itens, incluindo categorias de vestuário e equipamento. |
| GET /health | Estado da conexão de runtime com o banco. |

Os erros retornam `statusCode`, `code` e `message`. Erros de validação incluem a lista de erros em `details`. Um UUID de outra conta retorna 404. A API rejeita campos extras em operações de escrita. O rate limiting é por IP e fica em memória por instância.

## Autoridade do backend

- As contas são privadas. A API expõe campos explícitos do perfil e dos personagens e mantém hashes e tokens armazenados fora das respostas.
- O access token expira em 10 minutos. A sessão tem validade máxima de 30 dias e revogação no logout. A reutilização de refresh token rotacionado revoga a família da sessão.
- Cada personagem começa no nível 1 e precisa de `nível × 100` XP para avançar. `Progression.award` usa valores definidos no servidor, guarda o histórico e retorna os níveis alcançados para futura entrega de recompensas.
- `Economy.post` grava saldo e lançamento juntos. Débitos exigem saldo disponível. `Inventory.acquire` acumula quantidades de itens previamente cadastrados. Os três métodos são internos ao backend e podem ser chamados por futuros módulos confiáveis após verificarem seus eventos de jogo.
- UUIDs identificam contas, personagens, itens e sessões. O cliente pode solicitar operações autenticadas de conta e personagem. Uma futura camada multiplayer pode usar esses IDs e acionar os serviços internos a partir de eventos validados pelo servidor autoritativo.
- `PasswordRecovery` prepara a integração de email via `PasswordResetDelivery`. O token de uso único expira em 15 minutos, é armazenado como hash e a troca de senha revoga as sessões. O envio e as rotas de recuperação dependem da integração futura.

## Testes

Após `npm.cmd run build`, rode `npm.cmd test` dentro de `Backend/`. A suíte aplica as migrations em PostgreSQL local via PGlite, usa HTTP real e executa créditos, débitos e XP pelos serviços internos. Para repetir com PostgreSQL ou Neon, configure `ARTIGO33_E2E_DIRECT_URL` e opcionalmente `ARTIGO33_E2E_DATABASE_URL` apontando para uma branch descartável. A suíte aplica migrations e cria e remove contas, personagens e itens de teste nesse banco.
