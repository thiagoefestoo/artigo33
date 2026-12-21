# Etapa 8.9 — continuidade e validação QA

Base local: checkpoint `1ae1365`. Checkpoint de implementação: `272212d`. Nenhuma migration, alteração Neon/Render, publicação oficial ou push foi realizada. `Launcher/App/public.pem` já estava vazio e não rastreado; foi deixado intacto e fora do checkpoint.

## Implementação local

- `WorldSystemMenu` é criado para o jogador local na WorldScene. ESC abre/fecha sem pausar o mundo (`Time.timeScale` não é alterado); controles locais/câmera/arma são bloqueados, o cursor é liberado e entradas seguradas são capturadas para não dispararem no fechamento. Enquanto o telefone está aberto, ele continua recebendo ESC primeiro.
- O menu confirma retorno à seleção (mantém autenticação), logout (volta ao login) e saída (fecha apenas o jogo). Exibe versão, ambiente e estado publicado por `WorldPresence`. Nenhum conteúdo de inventário, banco ou perfil foi posto no menu.
- Configurações implementadas: resolução, janela/tela cheia, qualidade, FPS, VSync, volume geral e sensibilidade da câmera (inclusive câmera do veículo). Preferências são locais. Categorias sem controle suportado informam isso; não há sliders fictícios de música/efeitos nem remapeamento de teclas.
- A home, dimensões, apps e navegação do smartphone não foram editadas. No app Inventário existente, acrescentou-se a aba Equip. e apresentação do slot real de arma na mão direita. Cards usam ícone, nome, descrição, categoria e quantidade dos `ItemDefinition` existentes. Equipar/desequipar online usa `OnlineLoadout` e só mostra confirmação após resposta aceita pelo servidor. Guardar/retirar usa os comandos existentes.
- O catálogo visual já existente é `ItemDefinition`, por ID. Só há uma definição de item atual (pistola de teste) com ícone e prefab. Peso, durabilidade, lojas, preços e modelos de outros itens não existem nos dados disponíveis; nada foi inventado.

## Validação efetiva

- Unity 6.6, cópia QA isolada: build Windows x64 concluída (`Succeeded`, 5 cenas) em `Builds/LauncherStable/Test/UnityQA/Artigo33.exe`, versão 1.0.13. O clone usa somente `http://127.0.0.1:3001`; API de produção permanece no projeto, mas uma build Development seleciona o endereço QA.
- Publisher local gerou o catálogo `game 1.0.13`, 315 arquivos. A verificação RSA-PSS/SHA-256 ocorre dentro do Publisher ao gerar o envelope. Todos os 315 blobs listados existem no diretório servido.
- Backend QA `127.0.0.1:3001/health` e distribuição `https://localhost:18443/health` retornaram `ok`. Launcher presente: 1.1.2; há dois processos do executável QA já abertos.
- A versão anterior no catálogo era 1.0.12; por isso a nova candidata foi publicada localmente como 1.0.13. Nenhum artefato foi enviado externamente.
- A validação automatizada existente do telefone falhou antes de alcançar as novas verificações de equipamento, na geometria anterior do dedo esquerdo (`Left_ThumbDistal` intersectando a caixa/tela). Isso não prova regressão nem aprovação da UI nova. A geometria do telefone não foi modificada.
- Não executados nesta sessão: interação real com ESC/configurações, abas e ações de equipamento em runtime; atualização 1.0.12→1.0.13 pelo Launcher e clique em Jogar; sincronização entre dois clientes; reconexão; lojas, drops e coleta. A validação de UI agora depende de interação manual no Launcher/jogo.

## Lacunas de gameplay mantidas explícitas

- `InventoryPickup` chama `InventoryController.Collect` localmente e destrói o objeto; em modo online a coleta é recusada. Não há representação/endpoint autoritativo para drops de mundo. Não se ativou coleta online nem se criou drop visual, para evitar duplicação ou perda de itens.
- Não foram encontrados componentes/endpoints de loja, catálogo de produtos, preços ou transação pagamento-entrega. Portanto, compra, saldo e notificação de loja não foram simulados.
- Arrastar/soltar, dividir/empilhar, peso/durabilidade e outras categorias de equipamento também não têm suporte de dados/servidor além do slot de arma existente.
- Não houve migration ou alteração do backend. Requer implementação futura de catálogo e comandos autoritativos no servidor antes de expor compras, drops e coleta multiplayer.

## Retomada manual

1. Deixe o backend QA e HTTPS local ativos e execute `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1`.
2. No Launcher 1.1.2, solicite Instalar/Verificar para receber 1.0.13 e depois Jogar. Login e personagens pertencem à QA.
3. Na WorldScene, teste ESC, Continue, páginas de configurações, confirmação de seleção/logout/saída e captura/liberação dos controles.
4. Abra o telefone com I, entre em Inventário e confira as abas existentes e Equip.; tente equipar/desequipar apenas com item autorizado pelo servidor.
5. Registre que isso é QA Development local, não Stable público.

## Próximo trabalho

Primeiro obter a validação manual do menu e do app Inventário/equipamento. Antes de implementar lojas, drops ou coleta online, criar contratos e regras autoritativas de catálogo, transação, capacidade, interação e sincronização no backend. As pendências preexistentes de publicação Alpha permanecem no roadmap.
