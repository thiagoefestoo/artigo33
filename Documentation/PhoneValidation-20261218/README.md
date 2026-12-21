# Artigo33 — validação de 18/12/2026

O inventário foi validado no Play Mode da WorldScene, em sessão local. A build Windows foi compilada e abriu o login. A homologação de ponta a ponta continua pendente porque a execução final não tinha sessão autenticada.

## Abertura

A [sequência observada](Startup.png) inclui a marca da Unity e a LoginScene. O Canvas do login usa Screen Space Overlay. A câmera do mundo só entra no fluxo do personagem após a seleção. Não foi possível identificar a janela anterior com “ESC to cancel” e “M to mute”. Essas mensagens não apareceram nas capturas nem na busca em scripts e cenas. Não há evidência de falha de carregamento de cena.

Na primeira tentativa houve timeout de 15 s na restauração de sessão. A consulta posterior a /health retornou HTTP 200. Na repetição com 1280 × 720 forçado, o DirectX 12 falhou ao alternar a resolução. Com as opções padrão, o [login ficou disponível](LoginDefault.png) e o Player respondeu normalmente. O [log final](PhonePlayerDefault.log) não registrou exceção gerenciada. Houve avisos de pós-processamento URP e da interface de diagnóstico do D3D12. Os testes não alteraram configurações de vídeo do projeto.

## Mudanças

Em Assets/Artigo33, foram alterados os seguintes arquivos.

- Scripts/Player/PlayerCameraController.cs remove o conflito CS0136, enquadra a tela pelo transform do Canvas e restaura a órbita ao fechar.
- Scripts/Player/PlayerController.cs mantém a direção de referência durante a caminhada.
- Scripts/UI/HUDController.cs separa a criação local para teste e evita sobreposição do menu com o telefone.
- Resources/A33Locomotion78_SmartphoneTransformMaskTest.controller usa a máscara humanoide de tronco e braços já existente.
- Tests/InventoryEquipment/PhoneInventoryTest.cs ajusta orientação, materiais, área útil, interação e três seções no Canvas World Space da mão esquerda.
- Tests/InventoryEquipment/InventoryController.cs persiste o estado guardado e bloqueia a reserva de itens ausentes ou guardados.
- Tests/InventoryEquipment/EquipmentController.cs reutiliza a pistola do personagem e preserva o estado equipado ao desativar.
- Tests/InventoryEquipment/Editor/PhoneValidation.cs, a cena PhoneInventoryTest.unity e seus metadados foram gerados para validação. A cena de teste ficou fora das cenas de produção.

## Testes e evidências

O erro histórico CS1519 de InventoryEquipmentTest não reapareceu. O CS0136 ainda estava no código e foi corrigido. O Console foi avaliado pelas saídas de lote, sem inspeção da janela gráfica do Editor. Os logs completos estão em Logs/PhoneTest.log, Logs/PhoneWorld.log e Logs/PhoneBuild.log. O Editor.log anterior não representa esta compilação.

O teste isolado passou. O teste final [WorldScene.log](WorldScene.log) executou o método PhoneValidation.World no Unity 6000.6.1f1. O teste desabilita o HUD automático antes do redirecionamento de autenticação e chama a criação local do próprio HUD. Não exercita progressão online, veículos nem seleção de personagem. O inventário usa PlayerPrefs local por ID de item. A persistência foi verificada com outra instância do inventário e reativação do equipamento na mesma execução. Não foi verificada entre dois logins.

| Verificação | Resultado |
|---|---|
| Cena, personagem e câmera | [Cena fechada](Phone-closed.png) e [vista externa de inspeção](Phone-character.png) |
| I abre o smartphone | [Disponíveis](Phone-available.png) no aparelho |
| Clique simulado em Equipar | [Equipados](Phone-equipped.png), LocalPistol ativo, uma arma no socket, segunda unidade recusada |
| Devolver, guardar, retirar e alternar seções | [Guardados](Phone-stored.png), arma desativada e item disponível após retirar. As ações após equipar foram acionadas diretamente pelos botões |
| Caminhada | [Tela aberta](Phone-walking.png) após 1,13 m com W e Shift simulados |
| Esc, câmera e reabertura | [Visão restaurada](Phone-restored.png), campo de visão de 60°, avanço até 2,81 m e reabertura com I |

Foi validado o item configurado Pistol Compact East. O dedo cobre uma parte vazia do rodapé. Listas extensas, outras proporções de tela e interação por toque não foram validadas.

## Windows

[Resultado da compilação](Build.log) com código 0 e cinco cenas habilitadas. Executável em `Builds/PhoneValidation/Artigo33.exe`, acompanhado dos arquivos de runtime da mesma pasta. Após entrar e selecionar o personagem, usar I para abrir ou fechar, clicar nos botões da tela do aparelho e usar Esc para fechar.
