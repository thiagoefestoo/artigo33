# ARTIGO33 · Fase 2

O backend está preparado para publicar na Render com PostgreSQL do Neon. A publicação e os testes de produção aguardam a configuração do destino. A Fase 1 documenta o contrato da API. Para produção, siga os comandos desta fase.

## Configuração necessária

| Variável | Valor e local |
| --- | --- |
| `DATABASE_URL` | URL **pooled** do Neon. O host tem sufixo `-pooler` no primeiro segmento. Configure no ambiente da Render e no terminal de verificação. |
| `DIRECT_URL` | URL **direta** do mesmo endpoint e banco. O pre-deploy usa essa conexão para migrations. Configure na Render e no terminal de verificação. |
| `NEON_EXPECTED_HOST` | Somente o hostname direto copiado da branch Neon escolhida. Confirme a branch no painel do Neon antes de preencher. |
| `JWT_SECRET` | Segredo do access token. O Blueprint gera o valor na Render. No cadastro manual, gere um segredo aleatório de pelo menos 32 caracteres. |
| `JWT_REFRESH_SECRET` | Segredo distinto para o refresh token. A configuração segue o mesmo fluxo do access token. |
| `NODE_ENV` | `production` no serviço Render. Definido no Blueprint e na imagem Docker. |
| `PORT` | Fornecida pela Render. Em execução local o padrão é 3000. |
| `TRUST_PROXY_HOPS` | O Blueprint usa `1` para o proxy imediatamente à frente da aplicação. Em acesso local direto, use `0`. Confira a topologia se houver intermediários adicionais. |
| `ARTIGO33_PRODUCTION_API_URL` | Origem pública HTTPS do serviço, usada pelo teste automatizado. Use a mesma origem no asset Unity de produção. |

Na inspeção local desta fase, `DATABASE_URL`, `DIRECT_URL`, `NEON_EXPECTED_HOST`, `JWT_SECRET`, `JWT_REFRESH_SECRET` e `ARTIGO33_PRODUCTION_API_URL` estavam ausentes. Use o ambiente do processo ou `Backend/.env`, que está ignorado pelo Git. A Render recebe os valores pelas configurações do serviço. O Unity recebe somente a origem pública.

## Neon

1. No painel do Neon, escolha uma branch dedicada ao ARTIGO33 e confirme o banco. Abra **Connect** e copie a URL pooled para `DATABASE_URL` e a direta para `DIRECT_URL`. Preserve os parâmetros TLS, incluindo `sslmode=require`. [Conexão com Neon](https://neon.com/docs/connect/connect-from-any-app)
2. Em `Backend/`, execute `npm.cmd ci` e `npm.cmd run build`. Em seguida, rode `npm.cmd run neon:check`. A verificação é somente leitura. Ela testa as duas conexões, confere o histórico e os checksums das migrations e informa quantas estão pendentes. Um primeiro deploy requer o schema `public` sem tabelas de aplicação preexistentes. Migrations desconhecidas, incompletas ou divergentes bloqueiam a execução.
3. A Render executa `npm run neon:deploy` no pre-deploy. Para aplicar manualmente no destino já confirmado, execute `npm.cmd run neon:deploy`. O comando roda a inspeção, chama `prisma migrate deploy` pela conexão direta com TLS e confirma o histórico e as tabelas pelo endpoint pooled. Os logs exibem o resultado e as contagens.
4. Para repetir a verificação sem aplicar alterações, execute `npm.cmd run neon:verify` no mesmo ambiente.

Foram revisadas as migrations `20261211000100_initial` e `20261211000200_password_recovery`. A primeira cria as sete tabelas do jogo, chaves, índices, restrições e a validação de propriedade na seleção. A segunda adiciona `password_reset_tokens`. A inspeção de produção confirma as oito tabelas e o histórico Prisma. Os arquivos SQL versionados permanecem os mesmos.

A migration local `20261211000300_operations` adiciona a nona tabela, `operations`. O executor interno usa essa tabela para registrar intenções, retomar operações pendentes e devolver o resultado confirmado. Compras e recompensas compostas compartilham uma transação. Esta versão foi testada localmente. Para uma publicação futura, aplique a migration autorizada antes de iniciar a versão que contém o executor.

### Contratos internos do executor

- A mesma intenção com conteúdo equivalente recupera o recibo original. Reutilizar a chave com outro conteúdo retorna `409`. Um identificador malformado retorna `400`. As validações internas de valor, quantidade e motivo de XP continuam rejeitando entradas inválidas antes do registro de uma intenção nova.
- Saldo fora do limite, estoque acumulado fora do limite e limite de XP resultam em `409`. Item, personagem ou conta ausente na execução resulta em `404`. A rejeição definitiva encerra apenas aquela intenção. Adicionar saldo depois de uma recusa não transforma o pedido anterior em uma cobrança automática.
- Uma operação pendente mantém o UUID original e o chamador recebe `503` quando ainda não há recibo terminal. Conflitos PostgreSQL `40001` e `40P01` admitem até quatro tentativas na mesma execução. Falhas transitórias não resolvidas usam intervalos de 1, 2, 4 e 8 segundos antes da próxima execução. A quinta falha suspende a execução automática.
- Erros inesperados também suspendem a execução automática. O registro permanece `PENDING` e pode ser retomado por um operador autorizado via serviço interno após corrigir a causa. A retomada reutiliza a mesma intenção e não altera recibos terminais. Os logs registram identificação da operação, categoria, códigos e frames técnicos sem incluir mensagens do driver ou o conteúdo da solicitação.
- As rotas públicas de leitura e os contratos usados pelo Unity permanecem iguais. A retomada de operações não tem endpoint público.

## Publicação na Render

1. Publique a branch que contém `render.yaml` na raiz, `Backend/`, os assets do Unity e a documentação. Revise os arquivos incluídos e mantenha os segredos no ambiente.
2. No painel da Render, crie um **Blueprint** a partir desse repositório e selecione a branch. Revise o plano **Starter**, que é pago e permite executar o pre-deploy. O Blueprint mantém o deploy automático desativado. [Blueprint da Render](https://render.com/docs/blueprint-spec)
3. Forneça no painel as duas URLs do Neon e o hostname direto confirmado. A Render gera os segredos JWT declarados no Blueprint.
4. Inicie o deploy. Confira o resultado do pre-deploy, o início do processo e o health check da URL pública. [Pre-deploy e health check na Render](https://render.com/docs/deploys)

Se criar o serviço manualmente, replique estes valores.

| Parâmetro | Valor |
| --- | --- |
| Serviço | Web Service com runtime **Docker** |
| Root Directory | `Backend` |
| Dockerfile Path | `./Dockerfile` |
| Docker Build Context | `.` relativo à pasta `Backend` |
| Build | O Dockerfile executa `npm ci`, `npm run build` e remove dependências de desenvolvimento |
| Pre-Deploy Command | `npm run neon:deploy` |
| Start | O CMD do Dockerfile executa `node dist/main.js`. Se o serviço usa um comando de inicialização explícito, use `npm run start:prod` dentro de `Backend/`. |
| Health Check Path | `/health` |

O build compila `Backend/src/main.ts` para `Backend/dist/main.js`. Para validar a inicialização local com um banco de desenvolvimento configurado, execute `npm.cmd run build` e `npm.cmd run start:prod` dentro de `Backend/`.

O Node escuta em `0.0.0.0` e lê `PORT`. `GET /health` verifica o acesso à tabela `users` pela conexão pooled e responde HTTP 200 com `{"status":"ok"}` quando a consulta funciona, ou HTTP 503 em caso de falha. Em um plano sem pre-deploy, aplique e verifique as migrations manualmente no destino confirmado antes de iniciar o serviço.

## Validação da produção

1. Configure `ARTIGO33_PRODUCTION_API_URL` com a origem publicada. Confira `/health` em HTTPS. Em PowerShell, com a URL no ambiente do processo, use `Invoke-RestMethod ($env:ARTIGO33_PRODUCTION_API_URL.TrimEnd('/') + '/health')`.
2. Em `Backend/`, execute `npm.cmd run test:production` com as duas URLs Neon e `NEON_EXPECTED_HOST`. O teste faz requisições HTTPS reais, registra duas contas de teste, faz login e refresh, cria e seleciona um personagem e consulta XP e saldo. Também verifica a rejeição de acesso por outra conta e de campos financeiros enviados pelo cliente. Uma consulta SQL somente leitura no endpoint direto confere os dados e a presença de hash Argon2id. O teste revoga as sessões que cria e preserva os registros de teste. Execute em uma janela aprovada para gravar esses registros ou em um serviço de homologação conectado ao Neon.
3. Verifique também o cliente Unity conforme o fluxo abaixo. O resultado do teste HTTP automatizado e a execução do Unity são verificações distintas.

### Diagnóstico de HTTP 503

Na Render Free, use a sondagem HTTPS do próprio serviço. Antes do deploy manual do commit de diagnóstico, confira em **Settings** que os comandos de build e start do serviço fazem somente instalação, compilação e inicialização. A sondagem não executa migrations.

```sh
curl -i 'https://artigo33.onrender.com/health?diagnostics=1'
```

Em **Render → serviço → Logs**, filtre por `database_health_probe` no horário da chamada. A sondagem usa o Prisma da aplicação e a conexão pooled. A etapa `connectivity` executa `SELECT 1`. A etapa `users_read_access` executa `SELECT 1 FROM public.users LIMIT 0` para verificar a existência e a permissão de leitura sem carregar registros. Se a primeira etapa falhar, a segunda não é executada. Uma falha registra a categoria e os códigos reconhecidos. A mensagem pública do `/health` permanece genérica e a sondagem adicional roda no máximo uma vez por minuto por instância.

Para ambientes com Shell disponível, também é possível usar a verificação abaixo.

1. No painel da Render, abra **Events** e confira se o deploy ativo executou `npm run neon:deploy`. Em **Logs**, repita `GET /health` e busque `database_health_failed`. O código da fase de diagnóstico registra apenas identificadores de erro. A resposta pública continua genérica. [Logs na Render](https://render.com/docs/logging)
2. Em **Environment**, confira a presença de `DATABASE_URL`, `DIRECT_URL` e `NEON_EXPECTED_HOST`. Compare privadamente os valores com o painel **Connect** do Neon na branch selecionada. As duas URLs devem usar o mesmo banco, TLS e o mesmo endpoint lógico. `DATABASE_URL` usa o host com `-pooler`, e `NEON_EXPECTED_HOST` contém apenas o hostname direto. [Conexão com Neon](https://neon.com/docs/connect/connect-from-any-app)
3. No Shell do serviço, dentro da pasta do backend e com o build disponível, execute `npm run neon:probe`. Ele usa o mesmo Prisma e a mesma conexão pooled do processo da API. Primeiro executa `SELECT 1`, depois verifica `public.users`. Execute também `npm run neon:verify` para conferir, sem escrita, o histórico das migrations na conexão direta e a leitura das tabelas na pooled.
4. Se `SELECT 1` passar e a consulta à tabela retornar `42P01`, confirme o banco e o histórico das migrations. Se o destino estiver correto e as migrations estiverem pendentes, aplique as migrations versionadas com `npm run neon:deploy` após confirmar o alvo. Se retornar `42501`, confira a permissão de leitura do papel usado no runtime. Para códigos de autenticação, rede ou TLS, investigue a configuração e o acesso antes de aplicar migrations. [Códigos PostgreSQL](https://www.postgresql.org/docs/current/errcodes-appendix.html) · [Códigos Prisma](https://www.prisma.io/docs/orm/reference/error-reference)

No deploy anterior à inclusão de `neon:probe`, o Shell da Render pode executar a mesma sondagem com o Prisma compilado. Dentro da pasta do backend, rode o comando abaixo e depois `npm run neon:verify`. As duas operações são somente leitura.

```sh
node <<'NODE'
require('reflect-metadata');
const { Database } = require('./dist/database');
if (!process.env.DATABASE_URL) throw new Error('DATABASE_URL ausente');
const db = new Database();
let step = 'SELECT 1';
(async () => {
  try {
    await db.$queryRaw`SELECT 1`;
    console.log('Conexão pooled OK');
    step = 'public.users';
    await db.$queryRaw`SELECT 1 FROM public.users LIMIT 0`;
    console.log('Leitura de public.users OK');
  } catch (error) {
    const codes = [error.code, error.errorCode, error.meta?.code,
      error.meta?.driverAdapterError?.cause?.originalCode]
      .filter(value => typeof value === 'string' && /^[A-Z0-9]{5}$/.test(value));
    console.error(step, [...new Set(codes)]);
    process.exitCode = 1;
  } finally {
    await db.$disconnect();
  }
})();
NODE
```

## Unity

- **Desenvolvimento.** `Assets/Artigo33/Resources/Artigo33ApiDevelopment.asset` usa `http://127.0.0.1:3000`. O Editor e o Development Build usam esse perfil por padrão. O HTTP fica limitado ao loopback no código de configuração. [Configuração HTTP para desenvolvimento no Unity](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/insecurehttpoption/developmentonly)
- **Produção.** Preencha `Assets/Artigo33/Resources/Artigo33ApiProduction.asset` no Inspector com a origem HTTPS publicada. Salve o asset e crie um build com **Development Build** desmarcado. A validação interrompe a compilação do Player se a origem estiver vazia, for loopback ou usar um endereço sem HTTPS. Para testar no Editor, inicie o Unity com `ARTIGO33_USE_PRODUCTION_API=1` no ambiente do processo.
- No Player de produção, abra `LoginScene`, registre ou entre com uma conta de teste, crie e selecione um personagem e confirme o HUD na `WorldScene`. Reabra para testar a renovação da sessão no Windows. A persistência DPAPI usa um arquivo separado por origem da API. Sessões antigas do arquivo compartilhado exigem novo login.

## Estado desta entrega

A revisão cobriu o schema, as duas migrations, o Dockerfile, as rotas REST e o health check. Passaram `npm run schema:validate`, `npm run build`, três testes da proteção de destino do Neon e a verificação local das referências do Blueprint YAML. O Unity em batch confirmou o perfil de desenvolvimento e o bloqueio de um build de produção sem origem HTTPS configurada. O Dockerfile foi revisado em código. O build da imagem na Render, o histórico real do Neon, o teste HTTP de produção e a comunicação do Unity com a URL publicada permanecem pendentes.
