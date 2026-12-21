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

## Produção

Nenhuma migration, banco, backend, Render, Neon ou catálogo oficial foi alterado. A correção é QA 1.0.27 e não constitui uma build Production. A publicação Stable continua dependente de resolver os bloqueios previamente documentados: validação da autenticação/allowlist, backup restaurável, compatibilidade das migrations e infraestrutura/chaves oficiais de distribuição.
