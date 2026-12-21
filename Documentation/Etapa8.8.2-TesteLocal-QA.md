# Artigo33 — Etapa 8.8.2: cliente QA local

Atualizado em 21/12/2026. Base: checkpoint `8c5ee30`.

## Aprovação manual e atualização QA

- O proprietário aprovou manualmente na versão `1.0.9` a atualização pelo Launcher de `1.0.8`, verificação SHA-256, instalação, abertura do jogo, autenticação e carregamento/seleção de personagem. Essa aprovação não cobre entrada na WorldScene, colisão, sistemas de vida urbana nem multiplayer.
- Corrigida a tela de login para ler `Application.version` em runtime e identificar o ambiente. QA/Development usa o recurso Development e a build não-Development usa Production; a UI não revela URL nem credenciais.
- Build QA Windows x64 `1.0.10` compilada no clone isolado; Publisher gerou e assinou catálogo `game` com 315 arquivos. HTTPS local serviu o catálogo `1.0.10` e health retornou 200. O Launcher ainda não instalou/abriu a `1.0.10`; isso aguarda o próximo clique manual.

## QA e PostgreSQL

- A migration `20261220000900_urban_profile` foi aplicada somente na branch Neon `qa-urban-profile`; Prisma confirma 11/11 migrations e `neon:verify` passou.
- Testes HTTP contra PostgreSQL real aprovaram cadastro, autenticação, refresh de sessão, lista vazia, criação/seleção de personagem, Meu Perfil, banco, inventário e persistência após reiniciar o backend.
- Foi criada e removida uma única conta temporária; a limpeza removeu somente esse usuário e seu personagem. Registros preexistentes foram preservados.
- `Backend/.env.qa` é local e ignorado pelo Git. Não copie seus segredos ao repositório.

## Launcher e cliente de teste

- O clone de build recebeu as 634 entradas rastreadas de `Assets`, `Packages` e `ProjectSettings` do Unity principal. A única configuração divergente é o endpoint Development, restrito a `http://127.0.0.1:3001`. O projeto Unity principal não foi alterado.
- Build Windows x64 Development/QA: `Builds/LauncherStable/Test/UnityQA/Artigo33.exe`, cinco cenas habilitadas, produto `ARTIGO33 QA`; catálogo atual `1.0.10`.
- Publisher assinou o pacote local do jogo `1.0.9` (315 arquivos) com RSA-PSS/SHA-256 e chave temporária fora do repositório. A origem é `https://localhost:18443/`, usando o certificado temporário de teste. Launcher: `1.1.2`.
- `Iniciar-Artigo33-QA.ps1` confirmou HTTP 200 em `http://127.0.0.1:3001/health` e `https://localhost:18443/health`. O backend atende somente a branch QA; o catálogo HTTPS é somente loopback.
- A aprovação manual de `1.0.9` está registrada acima. Instalação/abertura de `1.0.10`, transição à WorldScene, testes visuais, multiplayer, reconexão e persistência no cliente continuam pendentes.
- Para testar, execute `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1`, selecione Instalar/Verificar no Launcher e depois Jogar. Crie sua conta/personagem de teste; os dados permanecerão somente na branch QA.
- Para encerrar, execute `Builds/LauncherStable/Test/Encerrar-Artigo33-QA.ps1`.

## Produção e continuidade

- A migration de produção não foi aplicada; produção permanece em 10 migrations. Render não foi alterado nem publicado.
- Antes de publicar: rotacionar a credencial PostgreSQL previamente exposta e atualizar `DATABASE_URL`/`DIRECT_URL` no Render; habilitar `ALPHA_PRIVATE_MODE=true` e configurar a allowlist de convites no Render. Não envie segredos pelo chat.
- Stable oficial continua bloqueado por origem HTTPS definitiva e chave pública de produção válida. Inno Setup não está instalado.
- Altare é o destino futuro registrado, sem contratação. Render/Neon continuam temporários para desenvolvimento e QA.
- WorldScene, chão persistente, os 18 agrupamentos e sistemas de gameplay não foram alterados nesta etapa.
