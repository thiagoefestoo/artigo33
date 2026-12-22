# Etapa 8.14.2 — Ativação, refinamento e validação do Motion Matching

## Resultado

A integração foi ativada e exercitada em Play Mode em uma cena de desenvolvimento isolada. O segundo avatar reportou `MM ativo: sim`; os dois exemplares usam `A33CharacterVisual`, `PlayerController`, `CharacterController` de 1,78 m e a câmera `PlayerCameraController` atuais. O experimento não autentica, não instancia `WorldPresence`, não abre conexão de rede e não está nas Build Settings. Portanto, o resultado valida a camada visual e o caminho local de movimento; não comprova multiplayer.

O Motion Matching apresentou poses e ciclos distintos do Animator legado durante movimento. As evidências permitem comparar a aparência e mostram que a animação acompanha o mesmo comando físico. Ainda não é possível afirmar superioridade profissional em todos os movimentos: o dataset é pequeno e não contém ciclos para muitas direções e transições. A escolha final de qualidade permanece sujeita à avaliação visual do proprietário.

## Correção do ciclo de vida em Play Mode

O primeiro Play Mode mostrou que, com **Enter Play Mode Options / Reload Domain desativado**, o `NativeMotionGroup.OnEnable()` podia ter sido executado antes de Play Mode e retornar sem carregar o banco binário nem inicializar `m_Subscribers`. O componente então tentava iniciar uma camada sem estados lógicos e repetia exceções.

`NativeMotionGroup.EnsureRuntimeDataLoaded()` agora prepara as estruturas nativas e a coleção de assinantes quando a inicialização normal ainda não ocorreu. `A33MotionMatchingBridge` verifica os grupos antes de iniciar o grafo; se dados ou referências falharem, mantém o Animator antigo como fallback e não tenta iniciar continuamente um grafo incompleto. O teste final em Unity 6000.6.1f1 iniciou com o grupo carregado, estado válido e `MM ativo: sim`, sem exceções de Motion Matching. Não foram alterados a posição física, colisões, velocidade de jogo, protocolos ou estado de rede.

## Dataset e animações encontradas

O banco inicial continua usando quatro clipes Humanoid licenciados/pertencentes ao projeto ARTIGO33: `Stand--Idle`, `Locomotion--Walk_N`, `Locomotion--Run_N` e `Locomotion--Run_S`, com Avatar atual, 53 ossos, amostragem de 20 Hz e a trajetória já documentada na Etapa 8.14.1. Nenhum asset externo foi importado e nenhum pacote foi instalado.

Também foram encontrados:

- `Locomotion--Walk_N_Land` e `Locomotion--Run_N_Land`: aterrissagens não cíclicas com eventos de aterrissagem; mantidas fora do banco locomotor genérico.
- `Jump--InAir` e `Jump--Jump`: clipes especiais de salto/ar/aterrissagem; preservados nos estados especiais existentes, fora do banco locomotor.
- Clipes `Look*` e `RightHandGunPose`: poses especiais, não ciclos de locomoção.

Não foram encontrados clipes adequados para strafe esquerdo/direito, diagonais dedicadas, caminhada para trás, sprint distinto, aceleração/início, parada, mudança de direção ou giros de 90/180 graus. O controle atual tem W/A/S/D e Shift como caminhada lenta (`WalkRatio = 0,45`), mas não implementa salto nem sprint. Não foi adicionada mecânica para preencher essas lacunas. IK de contato/foot-locking não foi demonstrado pelos dados existentes; não alegamos correção de pés por IK.

O código MotionMatchingByDreaw permanece sob `Assets/ThirdParty/MotionMatchingByDreaw`, com licença MIT e avisos preservados. Os clipes de demonstração originais e licenças de animações externas não estavam disponíveis; o experimento usa somente os clipes do ARTIGO33.

## Cena e controles de validação

Cena temporária: `Assets/Artigo33/Tests/MotionMatching/A33MotionMatchingPreview.unity`, fora de `ProjectSettings/EditorBuildSettings.asset`.

Ela tem dois exemplares locais do prefab real, lado a lado: Animator original e Motion Matching. O harness de Editor oferece movimento clicável W/A/S/D, quatro diagonais, caminhada lenta, parar, bloquear/restaurar input, alternar visibilidade entre Original/MM/Ambos e uma órbita de câmera temporária. WASD e F6/F7/F8 também permanecem disponíveis quando o Game View recebe entrada de teclado.

O controle de preview do `PlayerController` existe apenas sob `UNITY_EDITOR`, e o harness inteiro também é editor-only. Ele alimenta o mesmo código de `CharacterController.Move` e da animação; não é incluído em builds de jogador. O toggle `useMotionMatching` do prefab oficial continua desligado. O builder verifica que a cena não entrou nas Build Settings.

## Runtime executado e evidências

Editor: Unity 6000.6.1f1, Game View 1920×1080. Não foi gerada build. PNGs abaixo foram capturados diretamente da tela em 1920×1080, sem redimensionamento do arquivo:

- `MotionMatching-Review/runtime-final-ui.png` — cena e controles, Motion Matching ativo.
- `MotionMatching-Review/runtime-side-by-side-locomotion.png` — pose locomotora simultânea dos dois exemplares.
- `MotionMatching-Review/runtime-original-only.png` e `runtime-motion-matching-only.png` — alternância visual por avatar na mesma sessão (não são quadros sincronizados).
- `MotionMatching-Review/runtime-forward-final.png` e `runtime-wall-final.png` — avanço e posição física na colisão da parede.
- `MotionMatching-Review/runtime-diagonal-wa.png` — W+A: de `(-1,5; 0)`/`(1,5; 0)` para aproximadamente `(-3,6; 2,1)`/`(0,6; 2,1)`, yaw 315° em ambos.
- `MotionMatching-Review/runtime-slowwalk.png` — caminhada lenta; cerca de 1,2 m em meio segundo no percurso observado, com as mesmas regras físicas nos dois personagens.
- `MotionMatching-Review/runtime-controls-restored.png` — movimento bloqueado pelo harness e restaurado; A voltou a deslocar os dois e orientá-los para yaw 270°.
- `MotionMatching-Review/runtime-camera-orbit.png` — órbita da câmera existente durante o teste temporário.

Os valores no overlay são posições/yaw dos `PlayerController` locais, não snapshots de rede. W, A, D, S, W+A, caminhada lenta, parar, bloqueio/restauração local, mudança de facing e colisão frontal foram exercitados. O frame rate mostrado ficou em torno de 330–380 FPS neste Editor, com dois avatares simples; não é benchmark de build nem indicador de desempenho para muitos jogadores. A movimentação apresentou resposta visual contínua neste percurso; foot sliding, frenagem/turnos complexos e animações especiais não foram avaliados em dataset suficiente.

Uma exceção `ArgumentOutOfRangeException` da janela Unity Search (`UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase`) ocorreu durante a inicialização do clone Editor. Não veio de Motion Matching e não impediu o Play Mode; não foi alterado código do pacote Search. Após a correção do ciclo de vida, não houve exceção do Motion Matching no Play Mode final.

## Limitações e testes pendentes

- Dois avatares locais receberam o mesmo comando do harness. Isso não é validação de dois clientes, snapshots, reconciliação, autoridade do servidor ou custo real com muitos remotos.
- Não há salto no `PlayerController`; não foi possível validar salto/aterrissagem por gameplay. Os clipes especiais permanecem preservados.
- Câmera foi orbitada, mas transições por veículo, smartphone, equipamentos e efeitos de reconciliação multiplayer não foram testados neste preview.
- A comparação comprova que o grafo roda e produz poses diferentes, não uma melhora de qualidade aprovada. A aprovação visual do proprietário continua necessária antes de ativar no prefab oficial ou em uma sessão de jogo.
- Teste nas resoluções 1280×720/QHD/4K, sessão QA autenticada, dois clientes remotos e perfil de desempenho de build estão pendentes.

## Reversão

O prefab oficial mantém `useMotionMatching` desligado e o Animator ARTIGO33 intacto. Na cena de comparação, o avatar original permanece disponível pelo botão **Original**. Reverter o commit desta etapa restaura a bridge/loader anterior e remove a cena de teste sem afetar a implementação anterior; o código MIT continua com seu arquivo de licença. Nenhuma build, migration, backend, Launcher, Neon, Render ou produção foi alterado.

## Observacao adicional do Editor principal

Ao abrir o projeto principal, o Console registrou uma excecao da ferramenta de terceiros: `MotionMatchingSystemSettings.GetOrCreateSettings()` tentava `AssetDatabase.CreateAsset` em `NativeMotionGroup.OnEnable` durante import. A inicializacao foi reordenada para nao criar recursos enquanto o Editor esta atualizando ou em processo de importacao; a configuracao passa a ser resolvida no caminho de Play Mode. Permaneceram warnings de serializacao do menu de preparacao do pacote e duas assertions internas `IsTransformHierarchyInitialized()` do Editor. A origem dessas assertions nao foi identificada, portanto nao sao declaradas corrigidas. O projeto principal ficou aberto na cena de preview, fora do Play Mode.

## Estado da entrega

- Versão QA mantida: 1.0.33. Launcher mantido: 1.1.2.
- Não foi gerada nem publicada build distribuível.
- A sessão de teste foi executada no clone Unity local existente; o projeto principal não foi colocado em Play Mode, evitando tocar em sua cena aberta pelo proprietário.
- Autenticação QA continua pendente. Multiplayer real continua sem validação.
