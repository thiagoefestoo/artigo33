# Auditoria de posição vertical multiplayer — 22/12/2026

## Resultado

Foi reproduzida em runtime a apresentação de jogadores remotos acima do piso usando duas instâncias do cliente QA 1.0.33 e o backend PostgreSQL local isolado. As duas capturas recíprocas mostram `Vert1` e `Vert2` na WorldScene e o avatar remoto visualmente elevado. Os PNGs originais foram preservados fora do Git em `Backend/.local/vertical-evidence/before-A.png` e `before-B.png`.

## Causa confirmada no contrato atual

- `Backend/src/world.ts`: o estado de `Player`, os comandos, snapshots e a posição guardada no cache de reconexão contêm X/Z e yaw; não existe coordenada vertical no estado do mundo.
- `Assets/Artigo33/Scripts/Networking/WorldPresence.cs`: `State.Position` constrói `(x, 1, z)`. O interpolador remoto aplica essa posição completa, fixando todo avatar remoto em Y=1.
- O personagem local nasce em Y=1, mas o `CharacterController` (`height=1,78 m`, `center=0,89 m`) e a gravidade de `PlayerController` resolvem sua posição vertical pelas colisões locais. `PredictedStep` projeta a velocidade no plano XZ e elimina Y antes de enviar o comando.
- Logo, a posição vertical legítima do jogador não chega ao servidor nem ao outro cliente. No piso plano da reprodução os dois sistemas divergem; a distância visual exata em runtime não foi medida por telemetria. Rampas, degraus e outras alturas também não podem ser representados pelo snapshot atual.
- A extração de `WorldPresence` das builds QA 1.0.33 e Production 1.0.34 mostrou a mesma propriedade `State.Position => (x, 1, z)` em ambas. Portanto, a lacuna é compartilhada e não é exclusiva de QA. A captura foi feita em QA; Production não foi executado neste teste.
- Motion Matching permanece visual: não altera o `Transform` físico. O fallback e o controlador local também não são a origem da perda de Y transmitida.
- A persistência de posição mundial atual é somente o cache em memória de 60 s e contém X/Z/yaw; não há posição permanente de mundo no banco. Nenhuma migration é necessária para a proposta de correção.

## Reprodução e limite das evidências

- QA local: duas contas/personagens temporários distintos, ambos autenticados no backend `127.0.0.1:3000`; janelas A e B lado a lado na WorldScene. Nenhuma conta ou saldo Production foi usado.
- Capturas simultâneas recíprocas antes da correção estão em `Backend/.local/vertical-evidence/` e não foram adicionadas ao Git.
- A comparação comprova a anomalia em repouso. Uma tentativa de automatizar WASD foi capturada pelo shell/Start do Windows e foi descartada como teste inválido. Não foram homologados movimento, corrida, rampa, aterrissagem, entrada/saída de veículo, desconexão/reconexão nem Motion Matching em runtime.
- Não foram coletados valores de `Transform.position.y`/`localPosition.y` em runtime; a distância visual em metros continua sem medição. Não alegar teste Production visual ou correção já feita.

## Correção técnica obrigatória para a Etapa 8.16

Adicionar Y ao protocolo de movimento e aos snapshots de `/world`, mantendo o servidor como autoridade do estado compartilhado:

1. O cliente lê o deslocamento vertical real produzido pelo `CharacterController` após gravidade/colisão; não aceita Root Motion para deslocar a raiz e não fixa globalmente Y.
2. O backend recebe e valida Y com o mesmo ritmo/sequence do movimento existente, aplica limites de velocidade/deslocamento compatíveis com `CharacterController` e conserva a coordenada no snapshot e no cache transitório de reconexão. Não confiar em coordenadas arbitrárias do cliente.
3. Clientes novos usam Y confirmado para interpolar remotos; clientes antigos continuam aceitos: ausência de Y usa explicitamente o comportamento legado e snapshots extras são ignorados. A matriz old/new client × old/new backend deve ser testada.
4. O cliente local mantém sua resolução física vertical; a reconciliação não deve cancelar gravidade, rampas, degraus ou aterrissagem. O Motion Matching continua apenas na camada visual e deve ser testado desligado/ligado.
5. Validar posição inicial, piso plano, rampas/degraus, queda/aterrissagem, veículo/assento/saída, reconexão e dois observadores. Medir root, cápsula e ponto dos pés em runtime e guardar PNGs antes/depois. Não há salto controlável hoje; não inventar mecânica de salto.

## Estado de ambientes e publicação

- As duas janelas de QA permanecem abertas e identificadas como `ARTIGO33 QA — A/B (1.0.33)` na WorldScene. O backend local e PostgreSQL isolado seguem ativos para validação manual. Os personagens são dados locais temporários, nunca Production.
- O Editor Unity original permaneceu aberto na LoginScene Production.
- Render `/health` respondeu `ok`, mas isso não informa o SHA Live. A correção econômica em `main` ainda não está confirmada como implantada; Render continua com deploy manual. Não houve alteração em Neon, Render ou banco Production.
- Nenhuma correção de código, migration ou build foi feita nesta auditoria. Production 1.0.34 e Launcher 1.1.3 não foram alterados.
