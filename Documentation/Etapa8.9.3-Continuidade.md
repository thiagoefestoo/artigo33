# Etapa 8.9.3 — escala do personagem

Base: `f5fca74`. QA 1.0.16 preparada localmente; Launcher 1.1.2 preservado. Nenhum dado do Neon ou serviço Render foi alterado.

## Diagnóstico e alteração

- O prefab visual normalizava o corpo adulto para 1,80 m. A raiz do prefab, o objeto `LocalPlayerVisual` na WorldScene e o prefab `Polo2024` estavam com escala unitária; não havia multiplicação adicional de escala.
- O personagem foi padronizado para 1,78 m. A escala uniforme do Humanoid passou de `1.0216476` para `1.0102956` (fator 1.78/1.80), redução de 1,11%. O cálculo de normalização usa agora `CharacterScaleProfile.AdultHeightMeters`.
- O `CharacterController` local usa a mesma altura centralizada (1,78 m), raio de 0,30 m e centro a meia altura. Nenhuma velocidade, animação, câmera, veículo ou layout foi alterado.
- Medição de renderer em prefab, pela auditoria executada no processo Unity de build: personagem `1,067 × 1,780 × 0,446 m`; Polo `1,964 × 1,590 × 4,079 m`. A altura do Polo medida por renderer é 1,59 m. Os colliders principais do veículo permanecem intactos: carroceria inferior `1,66 × 0,59 × 3,95 m` e superior `1,47 × 0,67 × 2,35 m`.
- Portanto, antes da correção o corpo media 1,80 m, 13,2% acima da altura total medida do carro; agora mede 1,78 m, 11,9% acima. A proporção é plausível para adulto ao lado de hatch, e não foi aumentado o veículo. O ajuste é moderado porque os arquivos não mostravam escala duplicada.

## Evidências e limites

- Unity 6.6 compilou Windows x64 com cinco cenas; log: `Builds/LauncherStable/Test/UnityQA-build-1.0.16.log`.
- Log de auditoria: `A33_SCALE_AUDIT character=1,067x1,780x0,446m vehicle=1,964x1,590x4,079m`.
- Publisher de QA publicou e assinou o catálogo local `game 1.0.16`, 315 arquivos. O SHA-256 do executável coincide com a entrada assinada. HTTPS QA responde em `https://localhost:18443`; backend QA responde em `http://127.0.0.1:3001`. Launcher `1.1.2.0` reutilizado.
- Não foram executados Play Mode ou interação com controles. Permanecem para avaliação visual/manual: movimentação e colisões, entrada/condução/saída e encaixe no banco, smartphone/equipamentos, menu ESC, autenticação, dois clientes multiplayer e reconexão. Nenhum desses testes é declarado aprovado.
- WorldScene, seus 18 agrupamentos, cenário e sistema de veículos não foram modificados.

## Teste manual

Inicie `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1`, abra o Launcher QA, pressione Instalar/Verificar para receber 1.0.16 e depois Jogar. Compare o avatar com o Polo durante o dia; teste andar, colidir, entrar, dirigir e sair. Confira smartphone, equipamento e ESC. A build usa backend QA.

## Próxima etapa

Etapa 8.10 — Catálogo Central de Itens, **aguardando aprovação visual da escala**. Não iniciada.
