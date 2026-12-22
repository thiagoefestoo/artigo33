# Etapa 8.14.1 — Integração experimental de Motion Matching

Base: checkpoint `ff0c07a`, projeto Unity `6000.6.1f1`, URP `17.6.0`, Input System `1.20.0`. A integração é local, experimental e reversível. Nenhuma build distribuível, migration, alteração de backend/banco, Launcher ou publicação foi feita.

## Origem e licença

O código foi importado seletivamente do repositório local `MotionMatchingByDreaw-main` para `Assets/ThirdParty/MotionMatchingByDreaw`. A cópia local não contém cenas de demonstração, personagens, FBX, clipes, bancos de movimentos, submódulos nem ponteiros LFS utilizáveis. O repositório oficial também não lista release/pacote de demonstração. Portanto, não foram encontrados os clipes originais usados pelo autor.

O código upstream contém licença MIT; as cópias de licença e README foram mantidas junto ao código. As animações da amostra são as que já pertencem ao ARTIGO33; não foi importado nem redistribuído asset externo. A licença das animações externas não foi presumida. Fonte: [repositório oficial MotionMatchingByDreaw](https://github.com/dreaw131313/MotionMatchingByDreaw).

## Componentes e banco inicial

Foram importados os componentes de gameplay, jobs, estruturas de dados, Playable Graph, controlador Motion Matching e ferramentas seletivas de preparação de dados. Os callbacks `OnOpenAsset` foram adaptados à API `EntityId` do Unity 6. O pacote Mathematics foi fixado em `1.4.0`, a versão builtin realmente resolvida pelo Unity `6000.6.1f1`; Burst `2.0.0` e Collections `6.6.0` são builtin no lock atual. Jobs e Playables vêm do Unity. Não houve atualização do Editor nem troca de URP/Input System.

O menu `ARTIGO33 > Movimento > Motion Matching > Gerar dataset QA e preparar fallback` gera novamente o conjunto em `Assets/Artigo33/Characters/MotionMatching/Generated` e o banco binário em `Assets/StreamingAssets/NativeMotionGroups` a partir de:

- `Stand--Idle.anim.fbx` — Idle;
- `Locomotion--Walk_N.anim.fbx` — Walk_N;
- `Locomotion--Run_N.anim.fbx` — Run_N;
- `Locomotion--Run_S.anim.fbx` — Run_S.

O conjunto validado no clone contém quatro clipes, amostrados a 20 Hz em 53 ossos do Avatar Humanoid de `A33CharacterVisual`, com trajetória em `-0.30, -0.15, 0, 0.15, 0.30, 0.50 s`. O `.nmgb` foi gerado e tem cerca de 220 KB. Não foram adicionados ciclos laterais ou um ciclo separado de sprint. Os nomes dos clipes não bastam para certificar sua semântica ou qualidade: essa revisão requer inspeção visual.

## Integração com ARTIGO33

`PlayerController`, `CharacterController`, `GameplayInput`, câmera e `WorldPresence` continuam responsáveis pelo deslocamento, gravidade, colisões, controles, snapshots e reconciliação. `BodyAnimation` encaminha ao `A33MotionMatchingBridge` a velocidade normalizada no referencial do corpo. Para o dono local, a origem é a locomação local existente; para remotos, `PresentRemote` continua usando o estado interpolado confirmado pelo servidor. Nenhum protocolo, endpoint ou backend mudou.

`A33MotionMatchingRootMotionOverride` fixa a transformação local autorada do rig visual a cada callback. O Motion Matching não desloca o objeto do `CharacterController` nem altera a reconciliação. `MotionMatchingComponent` agora admite inicialização adiada: sem a opção de experimento, não cria grafo nem liga Root Motion. O `A33CharacterVisual` foi preparado com `TrajectoryMaker`, componente Motion Matching adiado e bridge; `useMotionMatching` permanece **desligado**. O Animator/controller ARTIGO33 continua sendo o fallback e os controladores/clipes antigos não foram removidos.

No Inspector do bridge do prefab, ligue `Use Motion Matching` somente para o experimento. O controlador preparado mantém `A33Locomotion78_SmartphoneTransformMaskTest` como entrada Mecanim para os parâmetros/estados existentes; o grafo visual recebe trajetória de até 5 m/s, correspondente ao limite já usado pelo controlador. Smartphone, arma, câmera, veículos e interações não foram reformulados. A integração depende de observar essas animações especiais no Play Mode antes de ativar em sessões de teste. Não há um toggle para jogadores nem preferência persistida.

## Recursos upstream e limitações

O código fornece busca por similaridade de poses e trajetória em Jobs/Burst, transições por Playables, estados de contato/impacto e conexão com Mecanim. O código não inclui os dados que definem o repertório da demonstração. As rotinas chamadas `FootIKTrack` consultadas nesta cópia contêm implementações vazias; não se declara foot locking funcional. Não há clipe apropriado de strafe confirmado. A aceleração/desaceleração depende da trajetória e dos clipes amostrados; o gerador não cria movimentos ausentes.

O custo cresce com a busca por frames/candidatos, poses e personagens animados. Não há benchmark desta amostra nem LOD de busca implementado; com a opção ligada, o custo de cada avatar deverá ser medido antes de testar populações maiores. Sprint como estado separado, salto/aterrissagem, assento, armas e telefone permanecem dependentes da composição Mecanim atual e de validação.

## Validação e reversão

- O código foi compilado pelo Unity `6000.6.1f1` em clone local já existente: sem erros; persistem avisos upstream de APIs/valores obsoletos e campos sem uso.
- O gerador foi executado nesse clone e criou as quatro amostras, grupo nativo, controlador Motion Matching e configuração do prefab. Os artefatos foram copiados ao projeto principal preservando GUIDs. A verificação estrutural confirmou 4 clipes e 53 ossos.
- Não foi executada comparação visual em Play Mode, teste de caminhada/corrida/sprint, colisão, veículo, animações especiais, sincronização com dois clientes ou benchmark. QA ainda tem pendência de autenticação; esses resultados não são declarados aprovados.

Reversão imediata: no Inspector do prefab `A33CharacterVisual`, deixe `Use Motion Matching` desligado. Para remover a experiência por completo, reverta apenas os arquivos do checkpoint desta etapa; não remova/reescreva assets preexistentes. O fallback Mecanim continua no prefab e no projeto.

Referências técnicas: [migração de InstanceID para EntityId no Unity 6](https://docs.unity.com/en-us/engine/6000.6/manual/scripting/get-started/instanceid-to-entityid-migration) e [pacote Unity Mathematics](https://docs.unity3d.com/Manual/com.unity.mathematics.html).
