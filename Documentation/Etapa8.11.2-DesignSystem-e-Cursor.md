# Etapa 8.11.2 — Design System, cursor e interfaces de itens

Data: 21/12/2026. Escopo: cliente Unity e backend QA; sem alteração em produção, cenas ou Launcher.

## Implementação

- `Artigo33UiTheme` centraliza paleta, nomes de recursos e medidas usadas pelo tema de gameplay. `Artigo33WorldUi` oferece painéis e cards arredondados, botões primários/secundários/destrutivos, estilos de texto/status e prompts adaptados à altura da tela.
- As interfaces existentes cobertas são o prompt de entrada em veículo, prompt e janela de recolhimento de drops, estados breves de conexão, notificações IMGUI usadas pelo HUD e o painel do menu ESC. Não foram encontrados fluxos implementados de loja, NPC ou portas a padronizar; nenhum foi criado.
- O drop continua usando interação `E`, regras de alcance e operações do servidor existentes. A lista mostra categoria, disponibilidade e ações individuais/totais. A interface fecha quando não há mais drops ao alcance.
- Causa do cursor: a janela usava `GameplayInput.SetWorldInteractionOpen`, mas não liberava o cursor da câmera. A abertura agora usa o controlador de câmera existente, suspende o movimento e bloqueia telefone/arma; o fechamento restaura esses estados. O HUD trata ESC primeiro como fechamento da janela, sem abrir o menu de sistema na mesma tecla.
- O inventário roxo mantém seu layout aprovado fora da correção interna. Os cards deixam o conteúdo determinar a altura por uma passagem de layout após a lista completa, com um único ciclo de medição; ícone, informações e linha de ações ficam separados. O modal Soltar tem controles e ações maiores, com bloqueio durante a requisição. A notificação reserva área própria para ícone e permite quebra em até duas linhas.
- O menu ESC permanece não pausante e com as mesmas opções. Smartphone, shell 3D, telas iniciais, identidade roxa, animações e atalho `I` não foram alterados.

## Validação executada

- Backend: `npm run build` passou. `npm test`: 42 aprovados, 0 reprovados, 1 ignorado (o teste separado de worker PostgreSQL nativo).
- QA Neon: leitura somente de estado confirmou 13 migrations aplicadas e nenhuma pendente. O backend QA foi iniciado e `/health` respondeu `ok` em `127.0.0.1:3001`; distribuição HTTPS local respondeu 200.
- Unity: build Windows x64 QA 1.0.20 concluída com sucesso, 5 cenas habilitadas, sem erros C#; o log da primeira tentativa contém um erro de compilação de API corrigido antes da build final.
- Publisher QA: gerou o catálogo `game` 1.0.20, 315 arquivos. A assinatura RSA-PSS/SHA-256 foi verificada pelo próprio Publisher e os hashes SHA-256 foram calculados para os arquivos. O HTTPS local devolveu o manifesto 1.0.20 e suportou resposta 206 para continuação de download.
- Não foi executada interação visual automatizada nem validação manual de cursor/cliques, inventário com 1/5/12/30 itens, múltiplas resoluções ou concorrência em dois clientes. Essas provas requerem observar o jogo iniciado pelo Launcher; permanecem pendentes da validação do proprietário.

## Ambiente e produção

- O jogo 1.0.20 usa a configuração `Artigo33ApiDevelopment` (`127.0.0.1:3001`) e o backend QA isolado. O launcher continua em 1.1.2. O catálogo local já anuncia 1.0.20; não se afirma que o Launcher instalou/iniciou essa atualização nesta validação.
- A branch Neon QA permanece em 13/13 migrations. A última conferência somente leitura da produção registrou 10 aplicadas e 3 pendentes (Urban Profile, Item Catalog e World Item Drops); nenhuma operação de produção ocorreu nesta etapa.
- Não versionar segredos, `.env`, chaves/certificados, builds nem bancos. A identidade visual de gameplay deve ser o padrão obrigatório para interfaces futuras externas ao smartphone; o telefone conserva sua identidade própria.

## Teste manual

1. Com o Launcher de teste e os serviços QA iniciados, usar **Verificar/Atualizar** e depois **Jogar**; confirmar que o cliente mostra QA 1.0.20.
2. Entrar na WorldScene, soltar um item no smartphone Inventário e aproximar-se do drop.
3. Pressionar `E`: confirmar cursor visível e livre, janela grafite/laranja, botões `Recolher 1`, `Recolher todos` e `Fechar` clicáveis. Recolher e confirmar que quantidades vêm do servidor.
4. Pressionar ESC com a janela aberta: ela deve fechar, restaurar controles e não abrir o menu ESC. Repetir com cancelamento/fechamento e verificar que o cursor volta a ficar oculto e bloqueado.
5. Revisar Inventário em 1280×720, 1920×1080 e 2560×1440 com vários itens; verificar abas, rolagem até o último card, modal Soltar e notificação.
6. Enviar a aprovação visual/funcional ou descrever os defeitos. Produção permanece sem publicação até essa aprovação e revisão dos bloqueios anteriores.
