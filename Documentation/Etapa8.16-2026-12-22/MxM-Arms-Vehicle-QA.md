# Etapa 8.16 — braços MxM e ciclo de veículo — QA 1.0.36

**Data:** 22/12/2026 · **ambiente:** projeto Unity original, dois clientes QA Windows, backend local isolado.

## Causa e correção

O `A33CharacterVisual` atribuía ao layer visual MxM uma AvatarMask que incluía braços e cabeça. Ao mesmo tempo, `BodyAnimation.PresentMotion` só atualizava `MoveX`, `MoveY`, `Speed` e `Sector` quando MxM estava inativo. O layer MxM, portanto, escrevia os braços com poses do dataset retargetado e o Animator ARTIGO33 não recebia o estado locomotor necessário para sua camada superior.

Foi gerada pelo AvatarMask API uma máscara MxM de locomoção que mantém corpo e pernas e exclui braços/cabeça. Os parâmetros de locomoção do Animator ARTIGO33 agora são atualizados tanto com MxM ativo quanto no fallback. Não foram adicionadas rotações fixas. O controlador físico continua autoritativo; Root Motion permanece desligado. Ao iniciar a sequência normal de veículo, `A33MxMVisualBridge.SuspendForVehicle` limpa a trajetória e suspende o graph antes da troca para clips de assento; a liberação do veículo reativa MxM pelo caminho normal de `BodyAnimation`.

## Testes runtime objetivos

- Dois clientes 1.0.36 autenticados com personagens descartáveis QA permaneceram conectados à WorldScene e ao backend local. Os logs mostram MxM ativo nos Animator locais e remotos.
- Caminhada: osso de braço superior variou nos dois lados; amostras instrumentadas de delta angular máximo incluíram aproximadamente 29,8°/34,2° (local A), 48,3°/41,1° (local A em outra fase), 52,3°/42,3° (remoto B) e 33,5°/35,4° (local B). Velocidade visual 0,45.
- Corrida/giros: ambos os Animator visuais permaneceram com MxM ativo; deltas medidos nos braços locais e remotos foram não nulos (por exemplo 25,6°/47,3° local B em corrida e 37,1°/59,7° local B em giro). Velocidade visual 1,0. Os ciclos começaram com alguns segundos de diferença; não interpreto amostras de uma fase como sincronização temporal exata entre os dois clientes.
- O percurso QA manteve a raiz dos dois personagens em Y=0,080 m no cenário plano e percorreu X/Z pelo `PlayerController`. A validação XYZ dinâmica continua respaldada pelos testes/provas v2 anteriores documentados; esta rodada não introduziu alterações no protocolo ou backend.
- Com o cliente B em foco, a reserva foi aceita pelo servidor, a validação local de porta ficou `clear`, o estado passou a sentado e dirigindo, a saída foi solicitada e concluída, e o MxM foi observado reativado (`mxm-resumed=True`).

## Tentativas inválidas e interpretação

Uma tentativa de veículo foi cancelada porque o cliente QA perdeu foco durante a requisição (`focused=False`, `nearSame=False`), embora a reserva do backend tivesse sido aceita. Outra reutilizou um estado transitório QA abaixo do terreno após reconectar; isso provocou queda prolongada e invalida aquele ciclo. O processo QA local foi reiniciado para limpar apenas o mapa transitório em memória; contas e banco QA não foram migrados nem usados em Production. No ciclo válido seguinte, ambos iniciaram em Y=0,080 m e a entrada/saída do veículo completou. Não alteramos a proteção de foco nem as regras de reserva do jogo.

## Escopo e limites

`Assets/Artigo33/Tests/MotionMatching/QaMotionCycle.cs` e os diagnósticos `#if DEVELOPMENT_BUILD` são instrumentação exclusiva QA. Não entram na build Release. A validação demonstra movimento angular dos braços e funcionamento MxM no runtime local/remoto, mas os ângulos medem movimento, não substituem uma inspeção perceptual completa de estilo/qualidade. O dataset MxM não foi reprocessado.

Logs filtrados sem tokens/credenciais:

- `Evidence/mxm-arms-qa-client-a-telemetry.txt`
- `Evidence/mxm-arms-qa-client-b-telemetry.txt`

Nenhuma conta, saldo, tabela ou migration Production foi alterada. O backend Production ainda precisa de confirmação SHA Live antes de qualquer publicação do cliente. Launcher incremental/retomada continuam pendentes.
