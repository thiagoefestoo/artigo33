# Artigo33 — Etapa 8.8.2: cliente QA local

Atualizado em 21/12/2026. Base: checkpoint `8c5ee30`.

## QA e PostgreSQL

- A migration `20261220000900_urban_profile` foi aplicada somente na branch Neon `qa-urban-profile`; Prisma confirma 11/11 migrations e `neon:verify` passou.
- Testes HTTP contra PostgreSQL real aprovaram cadastro, autenticação, refresh de sessão, lista vazia, criação/seleção de personagem, Meu Perfil, banco, inventário e persistência após reiniciar o backend.
- Foi criada e removida uma única conta temporária; a limpeza removeu somente esse usuário e seu personagem. Registros preexistentes foram preservados.
- `Backend/.env.qa` é local e ignorado pelo Git. Não copie seus segredos ao repositório.

## Launcher e cliente de teste

- O clone de build recebeu as 634 entradas rastreadas de `Assets`, `Packages` e `ProjectSettings` do Unity principal. A única configuração divergente é o endpoint Development, restrito a `http://127.0.0.1:3001`. O projeto Unity principal não foi alterado.
- Build Windows x64 Development/QA: `Builds/LauncherStable/Test/UnityQA/Artigo33.exe`, cinco cenas habilitadas, produto `ARTIGO33 QA`.
- Publisher assinou o pacote local do jogo `1.0.9` (315 arquivos) com RSA-PSS/SHA-256 e chave temporária fora do repositório. A origem é `https://localhost:18443/`, usando o certificado temporário de teste. Launcher: `1.1.2`.
- Na última retomada, `Iniciar-Artigo33-QA.ps1` iniciou/reutilizou o backend QA e confirmou HTTP 200 em `http://127.0.0.1:3001/health` e `https://localhost:18443/health`. A interface do Launcher existente foi reutilizada.
- Ainda não foi observado um ciclo completo de clique em Instalar/Verificar → Jogar e entrada no jogo. Os testes visuais no Unity, multiplayer, reconexão e persistência dentro do cliente aguardam validação manual; não são considerados aprovados.
- Para testar, execute `Builds/LauncherStable/Test/Iniciar-Artigo33-QA.ps1`, selecione Instalar/Verificar no Launcher e depois Jogar. Crie sua conta/personagem de teste; os dados permanecerão somente na branch QA.
- Para encerrar, execute `Builds/LauncherStable/Test/Encerrar-Artigo33-QA.ps1`.

## Produção e continuidade

- A migration de produção não foi aplicada; produção permanece em 10 migrations. Render não foi alterado nem publicado.
- Antes de publicar: rotacionar a credencial PostgreSQL previamente exposta e atualizar `DATABASE_URL`/`DIRECT_URL` no Render; habilitar `ALPHA_PRIVATE_MODE=true` e configurar a allowlist de convites no Render. Não envie segredos pelo chat.
- Stable oficial continua bloqueado por origem HTTPS definitiva e chave pública de produção válida. Inno Setup não está instalado.
- Altare é o destino futuro registrado, sem contratação. Render/Neon continuam temporários para desenvolvimento e QA.
- WorldScene, chão persistente, os 18 agrupamentos e sistemas de gameplay não foram alterados nesta etapa.
