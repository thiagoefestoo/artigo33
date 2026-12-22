# Etapa 8.16 — Validação geral e publicação consolidada em produção

**Status:** homologação vertical manual e candidata Release 1.0.35 concluídas; publicação bloqueada pela confirmação do SHA Live do Render e pelos testes de retomada/incremental do Launcher.

## Objetivo

Concluir uma revisão de release das funcionalidades já desenvolvidas e aprovadas, validando compatibilidade e segurança antes de publicar a versão consolidada. A etapa não deve introduzir mecânicas novas nem reformular interfaces.

## Escopo proposto

1. Inventariar commits e funcionalidades desde Production 1.0.34, separando aprovadas, pendentes e experimentais. Manter Motion Matching desativado por padrão.
2. Validar matriz de compatibilidade entre cliente Unity, backend Render, schema Prisma/Neon e Launcher 1.1.3. Reaproveitar testes existentes e completar apenas lacunas importantes com PostgreSQL isolado e dois clientes QA.
3. Fazer backup Production e validar restauração em destino descartável. Conferir migrations, checksums e estado de dados; não aplicar migration sem necessidade e autorização específica.
4. Executar smoke tests sem alterar contas/saldos reais: login manual, personagem, entrada na WorldScene e fluxos aprovados de inventário, banco/PIX, lojas, drops, comércio, storage e veículos, com ênfase nas transações econômicas.
5. Revisar diff do backend e cliente, segredos, endpoints, manifests, assinatura RSA-PSS/SHA-256, integridade dos assets e plano de rollback.
6. Publicar o backend compatível, confirmar commit Live, health e schema; somente gerar build Unity nova se houver alteração necessária no cliente. Caso contrário, manter Production 1.0.34.
7. Atualizar Stable pelo fluxo oficial apenas se houver build de cliente aprovada. Validar uma instalação limpa e update; separar pendências do Launcher (retomada de download, incremental e Authenticode).
8. Registrar resultados, aprovações, bloqueios e checkpoint final. Não iniciar Etapa 9 nesta etapa.

## Dependências

- Etapa 8.15 concluída tecnicamente e correção PIX publicada/validada no Render; o deploy atual é manual porque `autoDeployTrigger` está desligado.
- Backup Production restaurável e acesso administrativo seguro; Neon confirmado atualmente em 16 migrations e zero pendentes.
- Acesso a QA isolado, build Production 1.0.34, Launcher 1.1.3 e chave Stable protegida apenas se um catálogo for alterado.
- Aprovação explícita do proprietário para cada publicação/novo schema e homologação manual dos fluxos que dependem de UI.

## Sistemas e arquivos candidatos

- Backend: `Backend/src`, `Backend/test`, `Backend/prisma/schema.prisma`, migrations apenas se justificadas e `render.yaml`.
- Unity original: Login/seleção/WorldScene e integrações de autenticação, banco, inventário, lojas, drops, trades, storage e veículos; alterar somente o necessário.
- Distribuição: scripts Publisher/Launcher, catálogo Stable e manifestos; não alterar se a build Unity permanecer 1.0.34.
- Documentação: roadmap, continuidade, arquitetura, relatório de backup/recuperação e notas de release.

## Riscos e controles

- Deploy Render manual e `preDeployCommand` chama `npm run neon:deploy`; conferir previamente que não há migrations pendentes, pois não se quer alteração de schema nesta proposta.
- Descompasso de cliente/backend ou uma feature ainda não aprovada: excluir da release ou manter desativada sem retirar código.
- Risco de dados financeiros: não usar contas reais em testes com escrita; testar atomicidade e concorrência somente em isolado.
- Risco de distribuição: não mudar chave confiada, não desabilitar assinatura e publicar assets antes de catálogos assinados.
- Risco operacional de rollback: definir checkpoint/backend compatível e confirmar restauração antes de alterações Production.

## Critérios de aprovação

- Nenhuma falha crítica/reprovada em testes; itens ignorados justificados e substituídos por execução no recurso real quando forem relevantes.
- Fluxos autorizados validados no cliente, inclusive multiplayer quando aplicável; limites das evidências manuais documentados.
- Backup e restauração demonstrados, schema e commit Live confirmados, endpoints e health corretos.
- Integridade econômica, persistência, autorização e ausência de regressões verificadas.
- Release sem secrets, sem fixtures QA e sem migrations não aprovadas; Launcher verifica assinatura e hashes.
- Aprovação do proprietário antes da publicação Stable e antes de declarar concluída.

## Necessidade de alterações

- **Backend:** provável somente para integrar correções já aprovadas; neste momento há correção PIX de limites/overflow pronta para publicação.
- **Banco:** não prevista; Production está verificado em 16/16. Qualquer necessidade nova deve parar para autorização.
- **Unity:** não prevista se cliente 1.0.34 continuar compatível; não gerar 1.0.35 sem diff funcional necessário.
- **Launcher:** não previsto; manter 1.1.3. As pendências de update/download ficam registradas e podem bloquear apenas uma alegação de cobertura completa do Launcher.

## Gate adicional P0 — posição vertical multiplayer

A auditoria de 22/12/2026 reproduziu em duas instâncias QA 1.0.33 um avatar remoto elevado. A causa está confirmada no contrato: o backend de mundo mantém/transmite X/Z, enquanto `WorldPresence.State.Position` fixa Y em `1`; o `CharacterController` local resolve Y com gravidade e colisões e o cliente remove Y de `PredictedStep`. A mesma propriedade foi encontrada na build Production 1.0.34. Ver `Documentation/Etapa8.16-Auditoria-Posicao-Vertical-Multiplayer.md` e as capturas QA locais em `Backend/.local/vertical-evidence/`.

Antes de qualquer build de release, implementar e validar o Y de modo aditivo no protocolo `/world`, com limites de movimento validados pelo servidor, tolerância a clientes antigos, snapshot/reconexão e sem interferir na física local. Reutilizar o `CharacterController` como origem do deslocamento vertical; não criar offset fixo, não permitir Root Motion na raiz e não inventar salto. Repetir Play Mode/QA com dois observadores em terreno plano, inclinação/degraus, queda e aterrissagem, veículo/saída, reconexão, Animator fallback e Motion Matching experimental. Medir Y de raiz/cápsula/pés e guardar capturas pós-correção. A execução atual comprovou a anomalia em repouso; os demais cenários permanecem pendentes. Exigir homologação visual do proprietário antes de promover o cliente.

Compatibilidade proposta: backend novo deve tolerar comando sem Y como cliente legado; cliente novo deve tratar campo Y ausente como comportamento legado. Validar as quatro combinações de versões antes de deploy. A posição transitória do mundo segue sem persistência em tabela; não adicionar migration até prova de necessidade. As instâncias QA abertas nesta sessão são da build antiga e servem como evidência/controle; a correção precisa de cliente QA local novo antes da comparação visual pós-fix.

#### Execução autorizada em 22/12/2026

- Contrato v2 e integração cliente/backend implementados; build QA Development 1.0.35 e testes automáticos executados. Detalhes em `Documentation/Etapa8.16-ProtocoloMultiplayerVertical.md`.
- QA local com dois personagens distintos (`Vert1`, `Vert2`) em WorldScene, capturas recíprocas e estado vertical plano observados. A movimentação vertical dinâmica e os casos restantes ainda aguardam validação manual; o estado atual não satisfaz todos os critérios de aprovação.
- Backup Production de leitura criado e restaurado em PostgreSQL loopback descartável; 16 migrations/34 tabelas no snapshot atual. Nenhuma escrita/migration em Production.
- `https://artigo33.onrender.com/health` responde `ok`, mas o endpoint não revela SHA de deploy. Nenhuma publicação foi feita. Production 1.0.34, Launcher 1.1.3 e Stable permanecem.

## Atualização de execução — 22/12/2026

- O proprietário homologou manualmente os trajetos verticais QA 1.0.35 e confirmou a notificação PIX. Logs instrumentados corroboram o percurso registrado de Vert2.
- Matriz QA runtime v1/v2: executáveis 1.0.33 e 1.0.35 entraram simultaneamente na WorldScene via backend isolado e exibiram um ao outro. Movimento vertical em versões mistas não foi exercitado.
- Candidate Production 1.0.35 compilada em Release; API Production, 5 cenas, sem Development Build e sem strings/configurações QA ou scaffold. Build oficial 1.0.34 preservada.
- `origin/main` foi sincronizada até `9f40044`. Render exige deploy manual (`autoDeployTrigger` registrado desligado); `/health` retorna apenas `status=ok`, sem SHA, então o backend v2 Live ainda não pode ser confirmado. Não publicar cliente/catálogo antes dessa confirmação.
- Launcher resume/incremental ainda pendentes; Stable e GitHub Releases não foram alterados nesta execução. A etapa permanece em gate, não concluída/publicada.
