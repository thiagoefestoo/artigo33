# Etapa 8.9.1 — correção visual do Inventário

Base: checkpoint `008e144`, QA 1.0.13. O escopo foi restrito ao conteúdo do app Inventário dentro do telefone e ao probe de layout. O smartphone, tela inicial, outros apps, moldura, animação, atalho I e navegação não foram editados.

## Alteração

- Substituídos os cards em coordenadas fixas e a paginação rígida de três itens por uma lista vertical com `ScrollRect`, `RectMask2D`, `VerticalLayoutGroup`, `HorizontalLayoutGroup`, `LayoutElement` e `ContentSizeFitter`.
- Ícone individual à esquerda; nome, descrição, categoria/quantidade/estado na coluna de detalhes; botões em linha própria abaixo. Nomes e descrições longos quebram linha até o limite visível, depois truncam dentro do retângulo. Cards crescem de acordo com as linhas e a lista rola.
- O mesmo componente é usado em Disponíveis, Equipados, Guardados e no slot real de equipamento. Abas tiveram espaçamento/largura ajustados. Como o TMP instalado não tem caractere de reticências, os textos limitados usam truncamento explicitamente para evitar fallback/aviso de fonte.
- Operações existentes (`equip`, `unequip`, `store`, `retrieve`) permanecem ligadas aos mesmos caminhos offline/servidor. Nenhuma regra de inventário ou dados remotos foi alterada.

## Verificações

- Probe executado em cópia Unity QA, sem conta/personagem: criou 12 `ItemDefinition` temporários em memória, nomes e descrições curtos/longos, 9 itens disponíveis e 3 guardados; verificou rolagem, as quatro abas, textos limitados e ausência de sobreposição vertical entre regiões principais do card. Resultado: `A33_INVENTORY_LAYOUT_OK`. As chaves locais únicas foram removidas ao terminar.
- Unity QA Windows x64 compilou 1.0.14, cinco cenas. O Publisher assina o catálogo de teste; 315 arquivos constam no manifesto e o SHA-256 do executável atual confere com a entrada `Artigo33.exe`.
- Catálogo servido por HTTPS local em `https://localhost:18443`, versão 1.0.14. O Launcher de teste continua 1.1.2.
- Pendente: clicar Atualizar/Verificar e Jogar no Launcher; validar operações em runtime; conferir janela e tela cheia em 1280×720, 1366×768, 1920×1080 e 2560×1440. O probe testa a estrutura na referência 420×850, não substitui inspeção visual nas resoluções reais.
- Falha preexistente não corrigida: `PhoneValidation` ainda para na geometria de dedo `Left_ThumbDistal` antes das verificações de interação do telefone. Não houve regressão demonstrada nem aprovação desses fluxos nesta etapa.

## Uso manual

Com backend QA e servidor HTTPS locais ativos, execute `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1`. No Launcher aberto, escolha **Instalar/Verificar** para sincronizar o catálogo 1.0.14 e depois **Jogar**. No mundo, abra o smartphone com I → **Inventário** e percorra Disponíveis, Equipados, Guardados e Equip.; faça a validação visual manual. Não é necessário criar conta ou personagem para a validação de layout do probe.

Nenhum acesso à produção, migration, push ou alteração de gameplay foi feito.
