# Etapa 8.16 — Integração experimental MxM 2.3.2

## Estado desta entrega

- Production 1.0.35 e Render ficam suspensos até aprovação visual da movimentação. Nenhuma build Production, migration, deploy ou alteração de dados foi feita nesta integração.
- Projeto original: Unity `6000.6.1f1`, URP `17.6.0`, Input System `1.20.0`.
- A integração existente MotionMatchingByDreaw permanece como código/fallback reversível, mas o setup QA desativa seus componentes de grafo para não disputar o Animator com MxM.
- O MxM 2.3.2 foi compilado no projeto depois de adaptar chamadas Unity removidas/obsoletas e isolar o helper de demonstração que depende de Cinemachine 2. O log final registra `Tundra build success` e nenhum erro C# na compilação concluída. A compilação não equivale à validação em runtime.

## Banco e conteúdo encontrados

O asset importado `Demo/Data/MotionMatching/MocapAnimData.asset` contém 65.897 poses e 195 referências de clipe, oriundas dos conjuntos de caminhada, corrida, sprint e strafe da demonstração. Os nomes importados incluem ciclos de caminhada/corrida, idle, partidas, paradas, aceleração/desaceleração, plantas e giros. O dataset é previamente processado para o Humanoid da demonstração MxM, não para o Avatar ARTIGO33. Unity faz retarget Humanoid em reprodução; os pesos e a qualidade do matching ainda precisam ser julgados no personagem atual. O dataset não foi regenerado para o Avatar ARTIGO33 nesta execução.

O Asset Store declara a versão 2.3.2 e lista compatibilidade URP para Unity 2021.3.45f1; não declara Unity 6000.6.1f1 na tabela consultada. Neste projeto a compilação foi observada sob Unity 6000.6.1f1 e URP 17.6.0; isso é evidência de compilação local, não certificação oficial de runtime. MxM é um sistema de animação independente do render pipeline. A página oficial alerta que o resultado depende de conteúdo de animação e de integração com gameplay. [Unity Asset Store — MxM](https://assetstore.unity.com/packages/tools/animation/motion-matching-for-unity-145624)

O pacote usa a licença padrão Unity Asset Store, distinta da licença MIT do MotionMatchingByDreaw. Os fontes/conteúdo do Asset Store permanecem no import local e não foram adicionados ao Git nem publicados. Uma cópia limpa do projeto precisa primeiro importar, pela conta licenciada, MxM 2.3.2 e seus dados de demonstração; depois executar `ARTIGO33 > Movimento > Motion Matching > Configurar MxM 2.3.2 no rig atual (QA)`.

## Arquitetura

- `PlayerController`/`CharacterController` seguem como autoridade local de colisões, gravidade e deslocamento; `/world` v2 segue como fonte dos snapshots XYZ e da interpolação dos remotos.
- MxM recebe somente a velocidade horizontal normalizada existente em `BodyAnimation`, relativa ao frame do personagem. `MxMTrajectoryGenerator` opera a 5 m/s, entrada customizada e sem uma segunda leitura de teclado/câmera.
- `MxMAnimator.RootMotion=Off`, angular error warping desligado e `Animator.applyRootMotion=false`. O MxM não desloca a raiz física. O `AnimationRoot` referencia o visual humanoide atual.
- O layer de controller MxM usa AvatarMask de corpo, cabeça e braços para conservar camadas existentes de smartphone/equipamentos; MxM gera a locomoção base. O controller `A33Locomotion78`/smartphone continua no Animator.
- `BodyAnimation` apresenta MxM quando inicializado e válido; enquanto carrega ou se faltar dado, continua com a animação original. A configuração de teste deixa `MotionMatchingComponent` e `TrajectoryMaker` do Dreaw desabilitados no mesmo prefab.
- MxM Search Manager é instanciado pelo próprio MxM se ainda não existir na cena. O intervalo inicial de busca é 33 ms (aprox. 30 Hz), máximo de quatro clips misturados; não há benchmark de muitos jogadores.
- Personagens remotos recebem velocidade de snapshots confirmados e executam o mesmo driver visual. Não são fonte de input nem movem a raiz pela animação.

## Compatibilidade aplicada ao import local

1. Unity 6.6 emite erro CS0619 para `AnimatorUpdateMode.AnimatePhysics`; o atualizador oficial trocou por `AnimatorUpdateMode.Fixed` em `MxMAnimator.cs`, `MxMTrajectoryGenerator.cs`, `MxMTrajectoryGenerator_BasicAI.cs`, `MxMAnimationDecoupler.cs` e `MxMSearchManager.cs`.
2. O callback do Editor em `MxMAssetHandler.cs` usa agora `OnOpenAsset(EntityId, int)` e `EditorUtility.EntityIdToObject`.
3. `Demo/Code/UI/HelpUIControl.cs` depende opcionalmente de Cinemachine 2, inexistente no ARTIGO33. A classe fica sob `A33_MXM_DEMO_CINEMACHINE`; nenhuma dependência Cinemachine foi instalada.

Esses ajustes são somente no import local de terceiros e não foram staged. Em nova importação, reaplicar as três adaptações antes de compilar. APIs Unity documentam `EntityIdToObject` como substituto de `InstanceIDToObject`. [Unity EditorUtility migration](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/editorutility/instanceidtoobject)

## Arquivos ARTIGO33

- `Assets/Artigo33/Scripts/Player/A33MxMVisualBridge.cs` — drive visual MxM, validação/fallback e root motion desligado.
- `Assets/Artigo33/Scripts/Player/BodyAnimation.cs` — MxM integrado antes do Animator fallback.
- `Assets/Artigo33/Editor/A33MxMSetup.cs` — menu reversível para o prefab atual e o dataset QA.
- `Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab` — componentes MxM/trajectory/bridge preparados, desativados até binding da animação.
- `Assets/Artigo33/Characters/MotionMatching/Generated/A33MxMUpperBody.mask` — mask do controller legado.
- `Assets/Artigo33/Editor/QaBuild.cs` — build QA pareada 1.0.36 em diretórios separados.

## Build e teste feito

- Cliente A: `Builds/LocalQA/UnityQA-1.0.36-MxM/Artigo33.exe`, SHA-256 `61695BA6E3D61056DB5F10A955B41F680E78F85626FFC909D4E7A93ECB20DF9E`.
- Cliente B: `Builds/LocalQA/UnityQA-1.0.36-MxM-ClientB/Artigo33.exe`, SHA-256 `61695BA6E3D61056DB5F10A955B41F680E78F85626FFC909D4E7A93ECB20DF9E`.
- Ambos foram iniciados em modo janela 960×540, lado a lado, no projeto original. Backend QA local `127.0.0.1:3000/health` respondeu `ok`.
- Os dois processos permanecem abertos na LoginScene. Ainda não foram autenticados nem chegaram ao mundo; logo não há observação/runtime de MxM nem multiplayer nesta entrega. Não declarar como aprovado visualmente.
- Nenhuma build do Launcher, Stable, produção, Render ou Neon foi alterada.

## Próxima validação necessária

Autenticar manualmente as duas janelas QA com os personagens temporários já autorizados e entrar na WorldScene. Comparar idle, caminhada/slow-walk, corrida, partida/parada, direções e mudanças de facing; observar root/cápsula Y local/servidor/remoto, rampa, queda/aterrissagem, veículos, smartphone/equipamentos e reconexão. Conferir Console/Player.log por asserts MxM, erros de database, root drift e FPS. A autenticação QA segue sendo requisito real para essa sessão. Se o dataset retargetado produzir poses inadequadas, processar novo `MxMAnimData` contra o Avatar ARTIGO33 usando os mesmos clipes licenciados antes de qualquer aprovação.

## Reversão

No prefab, desmarcar `useMotionMatching` ou desativar/remover os componentes MxM/bridge restaura o Animator ARTIGO33 e deixa os componentes antigos do Dreaw disponíveis. A alteração não toca no PlayerController, protocolo de rede, câmera nem banco. A candidata Production 1.0.35 anterior permanece preservada e não publicada.

## Limite da validação desta entrega

Em 22/12/2026, os processos QA pareados foram confirmados abertos e responsivos (PIDs 42016 e 16820), ambos na LoginScene, 960×540 e apontados ao QA local. Não foram autenticados, pois isso exige entrada manual de credenciais; não foi contornado o login. Portanto não houve execução de MxM em runtime, comparação visual, validação do multiplayer animado, rampa, veículos, reconexão ou FPS. A build e compilação aprovadas são apenas verificações técnicas. O proprietário deve digitar credenciais QA autorizadas em cada janela e entrar na WorldScene para homologação; Production continua suspenso.

## Estado do repositório e dependência licenciada

O checkpoint base `86e83da` permanece intacto. O código de integração e configuração é versionável; MxM 2.3.2 e os dados de demonstração permanecem importados localmente e não são adicionados ao Git nem distribuídos. Para reproduzir a compilação em outro checkout, importe o asset licenciado e reaplique as adaptações Unity 6 indicadas acima. As builds pareadas são artefatos locais ignorados pelo Git. `ProjectSettings.asset` foi restaurado para o nome e versão anteriores (Production 1.0.35), sem deixar o `ProductName` de QA no Editor.
