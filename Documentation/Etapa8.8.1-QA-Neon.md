# Etapa 8.8.1 — QA Neon e publicação

Atualizado em 21/12/2026. Origem: checkpoint `43cd976`.

## QA concluída

- A API Neon autenticou com a chave atualizada. Projeto `artigo33`; `production` é a branch primária, e `backup-pre-urban-profile` e `qa-urban-profile` são branches distintas derivadas dela. QA e backup são não primárias. Os três endpoints e bancos `neondb` foram identificados; `Backend/.env.qa` foi criado com a conexão da QA, sem imprimir segredo, e é ignorado pelo Git.
- Antes da migração, production, backup e QA tinham as mesmas 10 migrations, checksums, 18 tabelas e contagens. A branch de recuperação permanece intacta e corresponde ao estado de production observado.
- `prisma migrate status` na QA mostrou somente `20261220000900_urban_profile` pendente. `prisma migrate deploy` aplicou-a com sucesso; novo status: schema atualizado, 11/11 migrations.
- Pós-migração: checksum da nova migration igual ao arquivo local; checksums anteriores preservados; contagens das tabelas existentes inalteradas; CareerChange, CareerMission e CriminalRecord criadas vazias. Os dois personagens existentes receberam os valores padrão de carreira, status e habilidades; nenhuma conta/personagem foi criado ou removido.
- Build backend passou. Suíte local: 40 aprovados, 0 reprovados, 1 ignorado (teste nativo dedicado). `neon:verify` contra QA confirmou conexões direta/pooled, 11 migrations, 0 pendentes e tabelas esperadas.
- O teste PostgreSQL real de leitura verificou histórico, checksums, contagens e defaults na QA. O smoke HTTP local de `/health` na QA retornou 200. Isso não cobre login autenticado nem leitura HTTP do Meu Perfil com uma sessão real.

## Recuperação e produção

- A branch `backup-pre-urban-profile` foi verificada em modo somente leitura contra production e preservada. Ela é um snapshot dentro do Neon, não dump independente. O procedimento de reversão é apontar os URLs pooled/direct do serviço para o endpoint dessa branch e alinhar `NEON_EXPECTED_HOST`; não fiz failover no Render. As contagens e histórico iguais foram observados antes da migração QA.
- Production permanece com 10 migrations; **não foi migrada**. A credencial PostgreSQL anteriormente exposta ainda não teve rotação confirmada. Rotacione `neondb_owner` no Neon e atualize `DATABASE_URL`/`DIRECT_URL` no Render antes de escrita/publicação. Não enviar valores pelo chat.
- A restrição Alpha está implementada no código, mas o serviço Render ainda precisa `ALPHA_PRIVATE_MODE=true` e `ALPHA_ALLOWED_EMAILS` com apenas os convidados. Esta sessão não tem acesso administrativo ao Render.
- Fixtures locais fixos não correspondem a nenhuma das três contas na QA. Não criei conta. Para autenticação e Meu Perfil HTTP, aguardo autorização para criar um único fixture temporário na QA e remover somente os registros criados por esse teste, ou o proprietário pode validar manualmente.

## Launcher/Stable

- Nenhum commit foi enviado e nenhum deploy ocorreu. Não gerei build Stable: o Launcher 1.1.0 ainda não possui origem HTTPS permanente nem chave pública oficial válida (`origin.txt` vazio, `public.pem` inutilizável). Inno Setup também está ausente.
- Após as intervenções acima: migrar production com Prisma; ativar allowlist no Render e publicar o backend; verificar HTTPS/WSS; gerar Release Windows x64 da Unity principal; configurar chave pública/origem oficial e Publisher; assinar e publicar no catálogo HTTPS; testar Launcher, autenticação e multiplayer online antes de convidar participantes.

Nenhuma operação alterou `a33_restore7_20261220`, WorldScene, seus 18 agrupamentos ou dados de produção nesta retomada.
