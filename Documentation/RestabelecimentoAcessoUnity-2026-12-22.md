# Restabelecimento do Unity original e preparação de produção

Data: 22/12/2026
Projeto: `Artigo33`
Checkpoint de origem: `421ea70`

## Unity original

- Foi confirmado que o Editor original está aberto no projeto `Artigo33`, com `LoginScene` carregada. A sessão estava em Play Mode; ela foi parada sem fechar ou reiniciar o Editor. Nenhuma tentativa de autenticação foi feita.
- O novo menu compilou após corrigir a chamada incompatível de salvamento de cena. Foi selecionado Production; o Console registra `https://artigo33.onrender.com`, e a tela de login em Play Mode exibe `AMBIENTE PRODUCTION` com campos vazios. Nenhuma tentativa de login foi feita.
- Foi adicionado o menu `ARTIGO33 > Ambiente > Production API e LoginScene` e a opção `ARTIGO33 > Ambiente > QA-Development API e LoginScene`. A troca é explícita, por processo, invalida o endpoint em cache, valida o endereço e abre a cena oficial de login após oferecer salvamento da cena atual.
- O menu não inicia Play Mode nem autentica. Na inicialização do login, a autenticação permanece manual. A alteração de `ApiConfig` apenas permite invalidar o endereço em cache no Editor.
- `Tools/Start-Artigo33-Unity.ps1 -Environment Production` abre o projeto original e passa `ARTIGO33_USE_PRODUCTION_API=1`; `-Environment QA` escolhe o ambiente de desenvolvimento. A chamada Editor abre a `LoginScene`; o script recusa encerrar/reiniciar uma instância já aberta.
- Play Mode está na LoginScene, pronta para autenticação manual. O runtime exibiu `AMBIENTE PRODUCTION`; o log do `ApiConfig` resolveu o endpoint oficial. Nenhuma requisição de autenticação foi enviada. No Editor, a telemetria de login registrou Display/Screen 1920×1080, Canvas Screen Space Overlay e escala 1; isso não altera fullscreen de builds Standalone.

## Autenticação

- O cliente envia os campos TMP por `.text`, normaliza o e-mail e usa o endpoint de login da API configurada; não foi observada incompatibilidade de serialização.
- A conta informada já foi confirmada anteriormente como ativa em `production/neondb` e com um personagem. Isso não confirma que a allowlist do Render a autorize.
- O login aplica a Alpha allowlist antes da consulta de credenciais e retorna uma mensagem genérica tanto para bloqueio da allowlist quanto para credencial inválida. A causa ainda não pode ser diferenciada sem a configuração/logs do Render.
- A API HTTPS do Render anteriormente respondeu health `ok`. As variáveis do Render não estão acessíveis por esta sessão.
- Para verificar: Render Dashboard → serviço `artigo33` → **Environment**. Mantenha `ALPHA_PRIVATE_MODE` habilitado e confirme que `ALPHA_ALLOWED_EMAILS` contém o e-mail autorizado do proprietário. Não desligue a proteção nem compartilhe valores de variáveis. Se for preciso alterar a allowlist, adicione apenas a conta do proprietário, salve e aguarde o deploy/restart; depois faça login manual pelo Unity. Se continuar falhando, consulte os logs do serviço no momento da tentativa e forneça somente status/código e mensagem sanitizada, nunca headers ou tokens.

## Banco, segurança e migrações

- Estado somente leitura anteriormente confirmado: production/neondb tinha 10 migrations aplicadas e seis pendentes; QA tinha 16 aplicadas. Não houve migration nem escrita de produção nesta tarefa.
- As seis migrations foram examinadas localmente. Contêm criação/alteração aditiva de tabelas, tipos e índices; não foi encontrado `DROP`, `TRUNCATE` ou exclusão ampla. Ainda exigem ensaio QA e backup atual antes da produção.
- Um comando de backup anterior falhou na montagem de argumentos e sua saída expôs uma conexão local. O proprietário recusou a rotação nesta etapa. A credencial correspondente é considerada comprometida e não deve ser usada para gestão ou backup. Nenhuma senha/URI é registrada aqui.
- Quando autorizado, no Neon Console selecione o projeto `artigo33`, branch `production` no seletor lateral, **Postgres database → Roles**, menu da role `neondb_owner` → **Reset password → Reset**. Depois use **Connect** no topo, mantendo branch `production`, database `neondb` e role `neondb_owner`, para copiar as strings pooled/direct. No Render Dashboard → serviço `artigo33` → **Environment**, substitua `DATABASE_URL` pela pooled e `DIRECT_URL` pela direct; ajuste `NEON_EXPECTED_HOST` para o host da direct. Faça as mesmas atualizações localmente em `Backend/.env`. Nunca cole as URLs no chat, em logs ou commits. A instrução oficial do Neon está em [Reset a Neon role password](https://neon.com/docs/manage/roles#reset-a-password).
- Foi criado `Tools/Backup-Artigo33-Production.ps1`, com argumentos de processo separados, verificação do destino `production/neondb`, TLS, saída PostgreSQL suprimida e inspeção estrutural `pg_restore --list`. O script exige explicitamente `-ConfirmCredentialRotated`; não foi executado porque a credencial não foi rotacionada.
- Foi criado `Tools/Restore-Verify-Artigo33-Production.ps1`. Ele só aceita destino loopback `a33_restore_verify_*` e restaura em transação única. Não foi executado: não há dump atualizado e o backup anterior é antigo.
- O snapshot em `Backend/.local/backup-etapa8` é de 20/12/2026 e não substitui o backup atual. A branch Neon `backup-pre-urban-profile` também é anterior às seis migrations e não substitui um dump restaurável.

## Launcher Stable

- A auditoria anterior encontrou `Launcher/App/origin.txt` vazio e ausência da chave privada Stable nos locais verificados. A chave pública existente não passou na validação do Publisher. Não houve alteração de assinatura, geração de chaves, build, publicação ou atualização do catálogo.
- Não foi possível recuperar origem oficial e segredo Stable apenas pelos artefatos atualmente acessíveis. Qualquer publicação do catálogo continua bloqueada até restaurar a origem HTTPS oficial e o acesso seguro à chave privada Stable compatível com a chave pública já confiada pelo Launcher.

## Próximos passos autorizados

1. Salvar a cena no Editor se houver alterações indicadas por asterisco. Com a sessão segura, fechar/reabrir o Unity original para carregar o novo assembly de Editor; ou, quando o menu aparecer após refresh, selecionar Production diretamente.
2. Conferir perfil/endpoint no Console e o rótulo no login. Digitar a senha somente na interface do Unity.
3. No painel Render, confirmar a allowlist restrita da Alpha conforme indicado acima.
4. Antes de qualquer acesso administrativo a Neon ou migração: rotacionar no Neon a credencial PostgreSQL anteriormente exposta e atualizar `DATABASE_URL`, `DIRECT_URL` e `NEON_EXPECTED_HOST` no Render e em `Backend/.env`, sem enviar valores pelo chat.
5. Gerar dump novo com o script, conferir SHA-256, restaurar em base local descartável, então ensaiar `prisma migrate deploy` em QA. Só depois avaliar migrações de produção.
6. Recuperar `origin.txt` oficial e a chave privada Stable no cofre/local seguro; não criar nova identidade de assinatura sem um plano de migração do Launcher.

Nenhuma conta, personagem, saldo, inventário, banco QA/Production ou branch foi alterado. Nenhum backend foi publicado, nenhum push foi feito e nenhuma build foi gerada.

## Correção da integração Unity/backend (22/12/2026)

- UUID: `CharacterApiClient.List()` agora exige GUID para cada personagem e todas as rotas `/characters/{id}` normalizam a entrada como UUID. `ApiClient` registra somente método, rota com UUIDs mascarados e status quando uma resposta contém erro UUID. A captura local do erro original não existe; o endpoint exato ainda precisa ser confirmado na próxima reprodução manual.
- Backend: startup agora verifica migration history e tabelas requeridas antes de iniciar workers. O erro de drops decorre de `DropsService.onModuleInit()` usar `worldDrop.updateMany()` enquanto `public.world_drops` não existe, correspondente à migration `20261221000200_world_item_drops` pendente no estado de produção anteriormente observado.
- `npm.cmd run build` passou; `npm.cmd test`: 45 aprovados, 0 reprovados, 1 ignorado (PostgreSQL nativo multi-connection).
- Nenhuma conexão autenticada, migration, alteração de banco, backup, publicação, push ou build foi realizada. A rotação da credencial e backup recuperável continuam bloqueios para produção.