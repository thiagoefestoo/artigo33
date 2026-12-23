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
- Sem publicação: Stable segue 1.0.36 até a validação crítica descrita abaixo.

## Validação disponível e limite

- Dois clientes QA 1.0.35 (Development Build), autenticados no backend local e na WorldScene. Capturas locais `Backend/.local/rollbackqa-*.png` mostram ambos no mundo e próximos; algumas mostram mudanças de enquadramento/posição após entrada de comandos.
- As capturas estão muito escuras e não provam de forma objetiva a animação de mira nem a reprodução visual do ciclo original de entrada/saída do veículo. Não há telemetria suficiente nos logs examinados para declarar esses dois critérios aprovados. Portanto, movimento/mira/veículos não foram homologados integralmente nesta rodada.
- A build 1.0.37 compilou, mas não foi aberta em runtime; não declarar runtime aprovado. QA pairado não substitui runtime da candidata Production.

## Publicação e preservação

- Render não foi alterado; último SHA Live informado pelo proprietário: `577df79`. Nenhuma migration ou operação em Neon/Production foi executada.
- Stable/GitHub Releases não foram alterados. Não assinar nem publicar 1.0.37 antes de comprovar os critérios críticos de mira, multiplayer e animações de veículos.
- Production 1.0.36 permanece como rollback coordenado cliente/backend. Launcher 1.1.3, contas, dados persistentes e chaves de assinatura permanecem intactos.

## Próxima ação para concluir a publicação

Executar em runtime a candidata 1.0.37 ou um QA equivalente com boa iluminação e observação recíproca: locomoção, mira, entrada, condução e saída. Com esses critérios aprovados, a autorização existente permite assinar e publicar 1.0.37 no Stable, verificando atualização 1.0.36→1.0.37.
