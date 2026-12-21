# Etapa 8.5.2 — sincronização visual

Estado: identidade visual aprovada propagada ao projeto Unity principal (Unity 6000.6.1f1). O projeto principal é a fonte oficial de cenas e tema; clones de build devem copiar os assets de UI daqui. Development e Stable compartilham tema/assets; somente backend, banco, compilação e distribuição variam.

## Causa

O checkpoint 349ed64 continha a paleta centralizada e aplicação de cores em runtime, mas os YAMLs das cenas e os builders ainda mantinham cores antigas. O tema executava em `Awake`; a exceção de `Arial.ttf` (removida no Unity 6) interrompia a aplicação no runtime. A LoginScene e CharacterCreationScene também não tinham câmera, deixando o aviso do Game View sobreposto à interface durante Play Mode.

## Alterações

- Reutilizado `Artigo33UiTheme` nos views e builders de login e seleção, com a paleta aprovada (#121317, #202126, #272930, #FF683B, #FF9164, #F4F4F0, #ABB0BC).
- Fontes UGUI alteradas para `LegacyRuntime.ttf`.
- Temas serializados salvos em LoginScene e CharacterSelectionScene; builders atualizados para não recriar azul.
- Adicionada câmera neutra somente a LoginScene e CharacterCreationScene. WorldScene não foi alterada.
- Sincronizador de tema/editor adicionado em `ARTIGO33 > UI > Sync Approved Theme to Auth Scenes` (Ctrl+Shift+U). A criação usa `GameScreen`/IMGUI; não há um view UGUI para estilizar.
- Login inicia em modo de acesso; cadastro permanece acessível pelo botão existente. Ajustada a área vertical do texto da marca.

## Validação

- Unity Editor principal compilou scripts e salvou as cenas pelo menu do sincronizador. Não foi executado build de jogo.
- Play Mode: LoginScene exibiu a paleta e o banner `No cameras rendering` não apareceu após a câmera. Alternância do botão existente exibiu o formulário de cadastro. A seleção foi vista durante o fluxo autenticado já validado nesta sessão e o retorno ao login funcionou.
- Após a recompilação, não houve novas exceções `Arial.ttf` nem erros de compilação no log observado. Mensagens antigas anteriores à correção não representam execução atual.
- CharacterCreationScene usa IMGUI e compartilha `GameScreen`/`Artigo33UiTheme`; seu fluxo completo não foi executado nesta validação porque requer sessão/personagem de teste. A câmera da cena foi salva.
- O teste visual foi feito na resolução de referência 1920x1080 do Game View; 1280x720, 1366x768 e 2560x1440 não foram exercitados nesta sessão.

## Evidências e pendências

Capturas locais: `Etapa8.5.2-PlayModeLogin.png`, `Etapa8.5.2-PlayModeRegister.png`, `Etapa8.5.2-EditorFinal.png`.

Permanecem os bloqueios multiplayer/reconexão/persistência/rollback registrados antes desta etapa e a rotação da credencial exposta como incidente de segurança. Nenhuma operação de produção foi feita. Aguardar aprovação visual antes de retomar estabilização multiplayer.