# Etapa 8.12.1 — Correção visual do menu ESC

## Histórico e causa

`272212d` contém a implementação inicial do menu de sessão, antes da centralização das interfaces. Em `2dcc94c`, o desenho sólido do painel e a tintagem local dos botões foram trocados por `Artigo33WorldUi.DrawPanel` e `Artigo33WorldUi.Button`. O botão compartilhado de perigo usa uma textura opaca `Artigo33UiTheme.Error` (`#FF7E76`) com estados vermelhos; isso tornou a ação destrutiva visualmente dominante e alterou painel/estados dos botões no menu.

Foi restaurado somente o caminho de renderização/botões do menu ESC conforme `272212d`: overlay, dimensões, painel de cor sólida, tintagem por `GUI.backgroundColor` e medidas de botões voltam ao padrão histórico. Layout, textos, opções, confirmações, settings e código de cursor/foco/sessão permanecem os atuais. O `Artigo33WorldUi` não foi modificado, portanto lojas, drops, veículos e notificações mantêm seus estilos.

## Paleta verificada

Do `Launcher/App/MainWindow.xaml`: fundo `#101115`; painéis/cards `#272930`; acentos de marca `#FF683B` e `#FF9164`; texto claro `#F4F4F0`; texto auxiliar `#ABB0BC`. Botão principal XAML usa `#FF713F`. `Artigo33UiTheme` conserva `Accent #FF683B`, `AccentSoft #FF9164`, `Panel #202126`, `Input/Card #272930`, `Text #F4F4F0` e `Muted #ABB0BC`. Erro é cor semântica e não deve se tornar o fundo persistente de ações normais/destrutivas no menu.

Não foi encontrada prova de que Linear/Gamma causou a regressão: a diferença rastreável é a troca de textura e estilo do botão no commit `2dcc94c`. Não foram alterados `GUI.color` global, as cores do tema compartilhado ou a paleta de outras interfaces.

## Empresário e estabelecimentos

Estabelecimentos do sistema podem operar enquanto a população é pequena. A arquitetura atual preserva os identificadores, posição, catálogo, histórico e estoque como entidades distintas, permitindo evolução futura para negócios de jogadores. Propriedade, licenças, contratação, salários, fornecedores, distribuição, gestão financeira, progressão empresarial e transferência não existem ainda. Ver `Arquitetura-Economia-e-Estabelecimentos.md`.

## Validação e limites

- Inspeção histórica de `272212d..2dcc94c` confirmou a regressão no componente e a restauração está restrita a `WorldSystemMenu`.
- Build QA Windows x64 1.0.22 compilada no Unity 6000.6.1f1 (5 cenas; 208.489.957 bytes). O Publisher QA publicou 297 arquivos no catálogo HTTPS local; manifesto RSA-PSS/SHA-256, TLS e HTTP Range foram verificados. Launcher 1.1.2.
- O build e os testes de backend não comprovam a aparência renderizada do menu. Não há captura nova de runtime. Estados normal/hover/pressionado/selecionado/desabilitado, resoluções 1280x720, 1920x1080, 2560x1440, clique, cursor, ESC e multiplayer ficam pendentes de teste visual/manual no jogo.
- Regressão futura: não alterar a renderização local do menu sem autorização; mudanças em Artigo33WorldUi devem manter revisão isolada do ESC. A versão anterior rastreável está em 272212d e esta comparação histórica é referência de código, não captura visual.
- Produção permanece intocada. Nenhuma migration, publicação ou operação externa foi executada nesta correção.
