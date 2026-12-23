# ARTIGO33 — Etapa 8.16 — rollback seletivo da locomocao e Production 1.0.40

## Rollback

- A solicitacao do proprietario reprovou as locomocoes novas da Production 1.0.39.
- `A33Locomotion78.controller` e `A33Locomotion78_SmartphoneTransformMaskTest.controller` restaurados de `c48b9b5`; Git blob IDs conferidos, ambos identicos.
- Foram removidos do rastreamento apenas FBXs/metas que o commit 1.0.39 introduziu para as duas Blend Trees. Outros arquivos preexistentes no workspace e nao relacionados foram deixados intactos. Motion Matching nao foi reintroduzido.
- Escala visual 0,9, animacoes originais, mira, veiculos, multiplayer XYZ, economia, PIX, smartphone, contas/dados e backend foram preservados. Sem migracoes ou alteracoes em Render/Neon.

## Build/teste

- `ProductionBuild` aponta para 1.0.40; Unity Release Windows x64 compilou com exit code 0, quatro cenas aprovadas, sem Development Build, total reportado 141.906.231 bytes.
- Smoke test: `Artigo33.exe` iniciou, ficou ativo por 12 s, aceitou fechamento e saiu normalmente; nenhum login foi feito. Testes visuais/multiplayer foram dispensados pelo proprietario.
- Build: `Builds/Production/UnityProduction-1.0.40/Artigo33.exe`. Stable 1.0.38 permanece para rollback. Stable 1.0.39 atual precisa ser substituida pelo catalogo 1.0.40 apos assinatura e validacao.

## Distribuicao

- Launcher permanece 1.1.3; manter RSA-PSS/SHA-256 e verificar manifesto, assets, SHA/digests, download e Range apos publicar.
- Ultimo backend informado `577df79`; nenhum deploy, banco, conta ou saldo alterado.
- Estado inicial deste registro: manifesto Stable 1.0.40 ainda nao publicado.
