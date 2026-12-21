# Artigo33 — Etapa 8.6: integração local

Estado de continuidade em 21/12/2026. Base: checkpoint `5bd1239`; preservar esse histórico. Nenhum push, Neon oficial, Render, Docker ou migração de produção foi executado.

## Correções desta etapa

- O projeto inicia o loop Unity em segundo plano (`runInBackground: 1`). A causa do cliente que sumia dos snapshots ao alternar janelas foi a suspensão do loop em segundo plano: o heartbeat parava e o servidor removia a sessão após o timeout. A configuração permite que as duas janelas Unity continuem enviando heartbeat enquanto se alterna o foco.
- `PhoneInventoryTest` agora tolera `defaultMaterial` nulo no URP, tenta `Universal Render Pipeline/Lit` e valida geometria/UVs antes de calcular rotação e escala. Isso elimina o dereference que causava NRE e protege `Quaternion.LookRotation` contra vetor degenerado sem desativar o teste.
- O helper de build temporário foi removido. As configurações `companyName`, `productName` e `preloadedAssets` foram restauradas aos valores do projeto; `runInBackground` permanece habilitado.

## Fixtures de teste

Reutilizar as duas contas e personagens de QA preexistentes (fixtures A e B), guardados em `%TEMP%\Artigo33LauncherTestSecrets\game-test-account.json` e `game-test-account-2.json`. Nesta etapa: duas contas/personagens reutilizados, zero novos criados. Não registrar credenciais em arquivos versionados, console ou relatórios. Essa regra também está em `AGENTS.md`.

## Resultados observados

- Dois executáveis Windows Unity Development Build foram compilados do projeto principal em `Builds/LauncherStable/Test/Etapa86/Player1/Player1.exe` e `Player2/Player2.exe`, com zero erros. Perfis de cliente separados. Ambos chegaram ao mundo ao mesmo tempo; capturas em `Builds/LauncherStable/Test/Etapa86/Evidence/` mostram reciprocamente os nomes/avatares. Ambos tiveram conexões locais ao backend `127.0.0.1:3000`, sem conta oficial.
- Ao fechar um cliente, o avatar remoto desapareceu da outra instância (remoção observada). `runInBackground` foi aplicado e o teste de foco mostrou clientes simultâneos sem reconexão enquanto ambos estavam abertos.
- Movimento/rotação não foram medidos quantitativamente nem confirmados por uma sequência controlada de input e snapshot. Não classificar como aprovado.
- Um restart manual de Player 1 abriu o cliente sem conexão ativa ao backend (nenhuma conexão à porta 3000 após 14 s); a tela de entrada/sessão não foi concluída. Reconexão/retorno à sessão permanece reprovado ou bloqueado, não aprovado.
- Logs do último ciclo não registraram `NullReferenceException` nem aviso `Look rotation viewing vector is zero`. O teste automatizado/editor adicional do telefone após a correção não foi repetido separadamente; os executáveis finais incorporam a correção.
- A integração de uma nova versão pelo Publisher/Launcher, o rollback controlado e persistência após reconexão não foram executados nesta etapa. As validações anteriores do Publisher continuam válidas para sua versão testada, mas não comprovam este novo build.

## Limites e próximos passos

Investigar por que o cliente reaberto não restabelece sessão e validar login explícito antes de repetir o teste de retorno. Depois, instrumentar/observar movimento e rotação usando os dois clientes reais, confirmar persistência e executar atualização/rollback pelo Launcher em catálogo isolado. Não criar novas contas ou personagens.

Antes de distribuição externa continuam obrigatórios: rotação da credencial anteriormente exposta (sem reproduzir seu valor), validação Docker, PostgreSQL isolado ignorado anteriormente, instalador Windows, hospedagem HTTPS definitiva e chaves oficiais de assinatura. A configuração de teste usa backend local; não constitui validação online pública. Nenhum endpoint Stable oficial foi publicado.
