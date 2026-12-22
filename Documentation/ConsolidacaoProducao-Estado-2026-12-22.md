# Consolidação da publicação — estado em 22/12/2026

## Estado do repositório e versões

- Checkpoint-base da retomada: `561543ef721ae8a21937b9288a106efd61b4237d`; checkpoint final desta consolidação: `4ad7956` (Motion Matching experimental preservado; ativação oficial continua desligada e o Animator anterior é fallback).
- O histórico local contém o trabalho de Perfil Urbano, Catálogo de Itens, inventário, drops, lojas, comércio entre jogadores, depósitos e correções de UI/login/fullscreen.
- Jogo distribuído conhecido: QA 1.0.33; Launcher: 1.1.2. Nenhuma build Production foi gerada nesta execução.
- O projeto Unity original contém perfis `Artigo33ApiDevelopment` (loopback) e `Artigo33ApiProduction` (`https://artigo33.onrender.com`). No Editor, Production é selecionado explicitamente com `ARTIGO33_USE_PRODUCTION_API=1`; sem isso, o Editor permanece no perfil Development/QA. O processo Unity precisa herdar essa variável antes de iniciar.

## Estado de Neon observado em leitura

A API de gestão autenticou no projeto `artigo33` (`summer-glitter-33747582`). Branches e host direto identificados:

| Branch | Banco | Estado observado |
| --- | --- | --- |
| `production` | `neondb` | endpoint direto `ep-divine-truth-awrvl5tb.c-12.us-east-1.aws.neon.tech`; 10 migrations aplicadas, 6 pendentes |
| `qa-urban-profile` | `neondb` | branch separada; 16 migrations aplicadas, zero pendentes, 9 tabelas verificadas |
| `backup-pre-urban-profile` | `neondb` | branch separada, criada antes das migrações posteriores; não é backup atualizado nem substitui um dump recuperável |

O `neon:check` leu todo o histórico de produção, confirmou que as 10 migrations aplicadas correspondem aos checksums locais e reportou nenhuma divergência entre as migrations existentes e o histórico. As seis ainda pendentes, em ordem, são `20261220000900_urban_profile`, `20261221000100_item_catalog`, `20261221000200_world_item_drops`, `20261221000300_central_stores`, `20261221000400_player_trade` e `20261221000500_personal_storage`. A suíte QA e as migrations locais não substituem a aplicação/validação dessas mudanças em produção.

Consulta somente leitura confirmou a conta de teste do proprietário como `ACTIVE`, com um personagem em `production/neondb`. Nenhum hash ou senha foi lido. Isso não prova autenticação: o endpoint de login verifica a allowlist antes da conta e devolve resposta genérica tanto para bloqueio de acesso quanto para credencial inválida. O cliente TMP lê os campos atuais via `.text`; não foi identificada regressão de serialização. A allowlist e as variáveis efetivas do Render não estão acessíveis nesta sessão, então a causa do erro de login não está conclusivamente determinada.

## Backup e segurança

- O snapshot local existente (`Backend/.local/backup-etapa8`) é de 20/12/2026, anterior a seis migrations de produção pendentes. A restauração registrada anteriormente foi validada em PostgreSQL 18.7 para 18/18 tabelas, mas esse snapshot não cobre o estado atual.
- O utilitário PostgreSQL 18.7 já existente no workspace foi encontrado. Uma tentativa de dump novo falhou antes de abrir conexão por erro de montagem dos argumentos e não produziu arquivo de backup. A mensagem da falha expôs a conexão local; nenhum valor de credencial é registrado aqui. A credencial deve ser tratada como comprometida.
- O proprietário optou por não rotacionar credenciais nesta execução. Por isso a conexão não foi reutilizada, e não foram feitos dump, migrations, push ou deploy. Antes de produção, atualizar a senha do papel PostgreSQL no Neon e sincronizar `DATABASE_URL`, `DIRECT_URL` e `NEON_EXPECTED_HOST` no Render e em `Backend/.env`. Não enviar valores secretos pelo chat.
- O health HTTPS do Render retornou `status: ok`. Não foi possível consultar a revisão implantada nem as variáveis de ambiente; não há token Render configurado localmente. O estado exato de `ALPHA_PRIVATE_MODE` e `ALPHA_ALLOWED_EMAILS` permanece não verificado.

## Launcher e assinatura

- `Launcher/App/origin.txt` está vazio.
- A chave pública local não passa a validação do Publisher (`Apenas a chave pública é permitida`); não foi encontrada chave privada Stable nas localizações de assinatura inspecionadas.
- O catálogo Stable não foi atualizado. Não foram geradas chaves nem desativada validação.
- A publicação ainda requer origem HTTPS permanente com Range, chave RSA Stable correspondente, revisão da configuração privada da Alpha e validação de instalação/atualização/recuperação.

## Testes locais

- `npm.cmd run build`: aprovado.
- `npm.cmd test`: 45 aprovados, 0 reprovados, 1 ignorado. O caso ignorado requer PostgreSQL nativo com múltiplas conexões.
- O teste de recuperação que falhava de forma concorrente passou depois de definir `NODE_ENV=test` antes de iniciar o backend no teste. Sem isso, o worker periódico de produção concorria com a simulação controlada pelo próprio teste.
- Não foram executados testes de escrita em produção. Nenhuma autenticação real foi tentada com senha. Os fluxos de gameplay, multiplayer, menus e Launcher não foram revalidados nesta consolidação.

## Próximas condições para publicação

1. Rotacionar a credencial PostgreSQL exposta e atualizar as configurações correspondentes no Neon, Render e ambiente local.
2. Obter backup lógico atualizado e verificar sua restauração em banco isolado, sem tocar na branch de backup anterior.
3. Confirmar no Render a allowlist exclusiva da Alpha, incluindo o convite do proprietário, sem remover o modo privado.
4. Aplicar as seis migrations com `prisma migrate deploy` somente depois dos itens 1–3, confirmar schema e checksum, e publicar backend compatível.
5. Obter a origem HTTPS e a chave privada Stable correspondente à chave pública aceita pelo Launcher; validar build Release, assinatura, manifesto e instalação.
6. Depois disso, abrir o Unity Editor com `ARTIGO33_USE_PRODUCTION_API=1` para teste manual. QA permanece separado; não usar fixtures ou endpoints QA em Production.

Nenhuma migration, deploy, build Production, catálogo Stable ou push foi realizado nesta consolidação.

## Retomada do Editor original (22/12/2026)

- O projeto original foi salvo antes da reabertura. Foi corrigida uma chamada de Editor incompatível com Unity 6000.6.1f1; o assembly do Editor compilou com sucesso.
- O Editor foi iniciado pelo script local, a opção Production foi aplicada pelo menu e resolvida em runtime para `https://artigo33.onrender.com`. A LoginScene está em Play Mode, campos vazios, sem envio de autenticação; o proprietário pode digitar as credenciais manualmente.
- O `ApiConfig` registrou `AMBIENTE PRODUCTION`; a telemetria visual de login em Editor informa 1920×1080, Canvas Screen Space Overlay e escala 1. Nenhuma conexão direta ao Neon existe no cliente.
- O erro de login ainda pode ser allowlist da Alpha ou credencial; a conta existe e está ativa, mas as variáveis do Render não foram verificadas. Instruções para a verificação restrita em Render e o backup seguro estão em `Documentation/RestabelecimentoAcessoUnity-2026-12-22.md`.
- Scripts de backup/restauração foram preparados e tiveram sintaxe PowerShell validada. Não executados: backup exige rotação da credencial PostgreSQL exposta; não há dump atual para restaurar.
- A branch `production` permanece com último estado confirmado de 10 migrations aplicadas/6 pendentes; sem migrations, deploy, build/catálogo Stable, push ou escrita em dados.
