# Correção pontual da nitidez do login

Data: 2026-12-21. Base: `ae88309`.

## Diagnóstico

- Login usa `UnityEngine.UI.Text` no Canvas `Screen Space - Overlay`; não usa TextMeshPro.
- CanvasScaler está em `Scale With Screen Size`, referência 1920×1080 e `Match Width Or Height` 0.5. Pixel Perfect está ativo.
- A câmera da LoginScene não permite dynamic resolution. O URP de PC está em render scale 1.0; o perfil Mobile em 0.8 não é o perfil usado pelo Standalone Windows. Não há configuração de blur adicionada à tela de login.
- O inicializador solicitava `FullScreenWindow` sem definir explicitamente a dimensão do display. A correção solicita `Display.main.systemWidth/systemHeight`, com fallback para `Screen.currentResolution`, antes da primeira cena.

## Validação

- Build QA Windows x64 1.0.27 compilada com Unity 6000.6.1f1, cinco cenas, Development Build e endpoint QA.
- Publisher QA gerou manifesto assinado com 297 arquivos. Verificação observada: RSA-PSS/SHA-256 válida, TLS local validado e HTTP Range 206.
- Origem de teste: `https://localhost:18443`. A correção está disponível somente no catálogo QA local; não foi publicado catálogo Stable oficial.
- O monitor conectado durante a execução está em 1600×900. Full HD, QHD e 4K não puderam ser validados neste equipamento. A nitidez em runtime da nova build e os demais tamanhos dependem de revisão visual; nenhuma mudança foi feita no layout, tema, Canvas ou qualidade do mundo.

## Reprovação manual da 1.0.27 e correção SDF

- O proprietário reprovou 1.0.27 visualmente. A inspeção confirmou que `LoginSceneView` e os textos serializados usavam `UnityEngine.UI.Text` com `LegacyRuntime.ttf`; o login não usava TMP. O texto rasterizado legado, ao ser desenhado sob escala fracionária, é o ponto concreto de perda de qualidade tipográfica. A migração nativa para SDF remove esse caminho.
- 27 textos e os 3 campos de entrada foram convertidos para `TextMeshProUGUI`/`TMP_InputField`, usando Liberation Sans SDF já presente no projeto (atlas 1024×1024, sampling point 86). A migração manteve os mesmos objetos de layout/RectTransforms, dimensões de referência, cores e estados. A LoginScene passou na validação estrutural do Editor: Canvas Overlay, pixel-perfect, sem texto UGUI legado, campos e referências TMP válidos, glifos portugueses necessários disponíveis e câmera sem RenderTexture/dynamic resolution.
- Foi acrescentado log de diagnóstico apenas para Editor/Development Build (`[A33LoginRender]`), com resolução do display/tela, modo, DPI reportado, escala do Canvas, RenderTexture, dynamic resolution, qualidade e escala URP. O proprietário recusou a captura/abertura de cliente QA neste turno; por isso **não foi possível coletar os valores reais dessa sessão em runtime nem salvar PNG antes/depois**, e a comparação visual final continua pendente.
- Manifesto local QA 1.0.28 foi reservado antes de um pequeno ajuste na preservação da altura do texto institucional. A versão atual do catálogo QA é 1.0.29; não editar ou reinstalar 1.0.28.
- QA 1.0.29 compilada em Windows x64 e assinada no catálogo local: 297 arquivos; RSA-PSS/SHA-256 válido, TLS validado e HTTP Range 206. Launcher local segue 1.1.2. Essa verificação comprova pacote/assinatura, não nitidez visual.

## Produção

Nenhuma migration, banco, backend, Render, Neon ou catálogo oficial foi alterado. A correção é QA 1.0.27 e não constitui uma build Production. A publicação Stable continua dependente de resolver os bloqueios previamente documentados: validação da autenticação/allowlist, backup restaurável, compatibilidade das migrations e infraestrutura/chaves oficiais de distribuição.


## Correção visual final — QA 1.0.30

- Comparadas capturas sem redimensionamento da versão 1.0.27 (referência de layout), 1.0.29 (regressão SDF) e 1.0.30. Causa da linha em quadrados: o underline era texto repetido U+2501, ausente do atlas. Foi substituído por UnityEngine.UI.Image com #FF683B, largura original de 590 unidades e espessura de 4 unidades.
- O texto institucional manteve a fonte Liberation Sans SDF, tamanho 24, peso bold e alinhamento central; o espaçamento de parágrafo foi ajustado para recuperar o afastamento original. O botão ENTRAR usa texto #F4F4F0 bold; a aplicação de tema em runtime que o escurecia foi removida.
- A captura efetiva da 1.0.30 confirma visualmente linha sólida, espaçamento restaurado e CTA branco. Arquivos: Builds/LauncherStable/Test/VisualReview/login-before-1.0.27.png, login-after-sdf-before-final-1.0.29.png e login-after-final-1.0.30.png, todas 1920x1080 PNG.
- Player.log da sessão QA: display e screen 1920x1080, FullScreenWindow, DPI 96, Canvas ScreenSpaceOverlay, scale 1, pixelPerfect true, sem RenderTexture nem dynamic resolution, URP scale 1, Direct3D12. Validação de Editor confirmou atlas SDF 1024x1024 e codepoints latinos/portugueses e pontuação efetivamente presentes na tabela do atlas.
- QA 1.0.30 Windows x64 compilada (5 cenas; 208,499,621 bytes). Publisher QA assinou 297 arquivos. Verificador: assinatura RSA-PSS/SHA-256 válida, TLS local validado, HTTP Range 206. O catálogo está apenas na origem HTTPS local de teste; não foi publicado em produção. Launcher continua 1.1.2. Nenhum login foi feito.
- A validação visual realizada foi em 1920x1080 no monitor disponível; 1600x900, 2560x1440 e 3840x2160 não foram executados nesta correção.
