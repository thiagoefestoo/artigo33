# Artigo33 — Etapa 8.5.1: tema visual das telas iniciais

## Implementação

O tema reutilizável `Artigo33UiTheme` padroniza login, cadastro, seleção e criação de personagem. A paleta foi lida dos estilos XAML do Launcher Stable: fundo `#121317`, painéis `#202126`, campos `#272930`, laranja `#FF683B`, laranja suave `#FF9164`, texto `#F4F4F0`, secundário `#ABB0BC`, sucesso `#63C98A` e erro `#FF7E76`. O tema colore campos, foco, botões, mensagens e painéis. Na cena de seleção, a cor de fundo da câmera foi neutralizada e os materiais urbanos ajustados para grafite e ferrugem. O layout e a lógica dos fluxos permanecem os existentes.

Não existe tela de recuperação de senha implementada no fluxo inspecionado. Não foram adicionados fluxos de autenticação.

## Validação local

- Unity Development build do clone de teste compilada com sucesso em 2026-12-21; log `Builds/LauncherStable/Test/UnityLocal-visual-build.log`.
- O Publisher gerou e assinou `game 1.0.8`; o Launcher consultou o manifesto HTTPS local, instalou a versão no perfil isolado e iniciou `Artigo33.exe` pelo botão Jogar. A instância permanece aberta na tela de login.
- A API da build Development aponta a `http://127.0.0.1:3000`; o PostgreSQL isolado usa `127.0.0.1:55433`. Neon e Render não são usados.
- Telas de login, cadastro, seleção e criação foram capturadas em 1280×720, 1366×768, 1920×1080 e 2560×1440 em `Builds/LauncherStable/Test/VisualReview/`. A captura 2560×1440 foi renderizada em janela via PrintWindow; o monitor físico disponível é 1920×1080, portanto essa resolução não foi validada fisicamente em um monitor 2560.
- Login real com conta de teste e seleção de personagem foram exercitados; os formulários de cadastro e criação foram inspecionados visualmente, sem criar outra conta ou personagem nesta etapa.
- Build Development e Launcher usam exclusivamente arquivos de teste. A build oficial de `Builds/Etapa8/Unity` e o layout do Launcher não foram alterados.

## Roadmap e continuidade

Etapa 8.5.1 foi aprovada visualmente. O tema preto e laranja continua sendo o mesmo nos assets principais e nos canais Development/Stable. A investigação multiplayer foi retomada na Etapa 8.6; ver `Etapa8.6-Continuidade.md` para o estado atual e os limites de validação. A credencial exposta requer rotação antes da preparação de produção.

## Continuidade e bloqueios anteriores

O loop de execução Unity em segundo plano e as exceções do `PhoneInventoryTest` foram corrigidos na Etapa 8.6. A visibilidade recíproca e a remoção ao desconectar foram observadas com dois clientes; movimento controlado, reconexão efetiva e persistência após reconexão continuam sem aprovação. Rollback integrado da build nova ao Launcher também não foi executado. Docker, instalador oficial, hospedagem HTTPS definitiva e chaves de produção continuam pendentes antes da distribuição. Uma credencial exposta anteriormente continua registrada como incidente e exige rotação antes do uso oficial; seu valor não é reproduzido aqui.

Nenhuma alteração foi feita no Neon, Render, Launcher oficial, gameplay ou `WorldScene`/seus 18 agrupamentos. Nenhum push foi feito.
