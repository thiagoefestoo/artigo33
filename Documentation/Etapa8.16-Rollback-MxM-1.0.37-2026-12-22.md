# Etapa 8.16 — rollback seletivo do MxM e candidata 1.0.37

Data: 22/12/2026

## Alterações

- Removida a integração ARTIGO33 do MxM 2.3.2: bridges, componentes de pose manual, máscaras/configuração geradas, ferramentas de Editor e preview QA. O pacote licenciado importado localmente foi retirado de `Assets` e preservado fora do conteúdo Unity em `Builds/RetiredThirdParty/MxM-2.3.2` (diretório local ignorado; não distribuído).
- Restaurados seletivamente de `86e83da` o prefab visual, `BodyAnimation`, `PlayerController`, `VehicleDriver` e `VehicleInteraction`, sem rollback global. Os controllers `A33Locomotion78`, `A33Locomotion76H`, `Driver.controller` e clips `Entering Car`/`Exiting Car` têm hashes de blob idênticos aos de `86e83da`.
- Protocolo/`WorldPresence` XYZ e backend não foram alterados. Os offsets de ajuste manual não existem mais no prefab/código; não foram introduzidas rotações artificiais.
- `ProductionBuild` atualizado para 1.0.37 e ação QA de preview MxM removida.

## Build

- Build Windows x64 Production candidata compilada no projeto Unity original, Release sem `Development`, quatro cenas oficiais, 141.906.206 bytes.
- Executável: `Builds/Production/UnityProduction-1.0.37/Artigo33.exe`.
- Log: `Builds/Production/UnityProduction-1.0.37-build.log`.
- Publicada em Stable como `game-1.0.37`; Launcher continua 1.1.3.

## Validação e homologação manual pendente

- Smoke test do executável 1.0.37: abriu, permaneceu ativo por 12 segundos e fechou normalmente. Não incluiu autenticação.
- Dois clientes QA 1.0.35 (Development Build) autenticados no backend local e na WorldScene. As capturas existentes são escuras. Conforme dispensado pelo proprietário, mira, movimentação visual detalhada e animações de entrada/saída de veículos ficam pendentes para homologação manual no Stable; não são declaradas aprovadas.

## Publicação e preservação

- Render não foi alterado; último SHA Live informado pelo proprietário: `577df79`. Nenhuma migration ou operação em Neon/Production foi executada.
- GitHub Release `game-1.0.37` e catálogo GitHub Pages publicados. Os dois manifestos (head e versão) validaram RSA-PSS/SHA-256; o manifesto tem 180 arquivos/175 hashes únicos. Os 175 assets do Release foram conferidos por nome, tamanho e digest. Um blob pequeno foi baixado e seu SHA-256 conferido; Range HTTPS retornou 206 com 65.536 bytes.
- Catálogo HTTPS: `https://thiagoefestoo.github.io/artigo33-distribution/stable/game.json`; Release: `https://github.com/thiagoefestoo/artigo33-distribution/releases/tag/game-1.0.37`. Pages commit `32566b0`.
- Stable 1.0.37 é compatível com o backend existente: nenhum contrato de rede/API ou backend foi alterado; protocolo XYZ v2 permanece. Render continua no SHA informado `577df79`; Neon, migrations e Production não foram alterados.
- Production 1.0.36 permanece como rollback coordenado cliente/backend. Launcher 1.1.3, contas, dados persistentes e chaves de assinatura permanecem intactos.

## Próxima ação para concluir a publicação

Após a instalação pelo Launcher, o proprietário fará a homologação manual de locomoção, mira, entrada, condução e saída. Esses critérios permanecem pendentes; a publicação não os representa como aprovados.
