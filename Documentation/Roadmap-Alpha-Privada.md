# Roadmap — Alpha privada do Artigo33

Atualizado em 21/12/2026. A Alpha online continua bloqueada até os itens de segurança e validação multiplayer abaixo serem resolvidos. A Etapa 8.7 não publica serviços nem arquivos.

## Feito nesta Etapa 8.7

- Corrigida a prévia vazia da seleção: o manequim só é mostrado quando a API retorna um personagem selecionável; o estado vazio informa “Você ainda não possui um personagem” e mantém Criar personagem disponível.
- O Plane antes criado durante `HUDController.SpawnLocalPlayer()` agora é persistente na `WorldScene`, em `(0,0,0)`, escala `(12,1,12)`, com MeshRenderer e MeshCollider. A criação runtime foi removida para impedir duplicação.
- Unity 6.6 recompilou os scripts sem erro reportado. A WorldScene está aberta, fora do Play Mode, enquadrada na Scene View.
- `GET https://artigo33.onrender.com/health` respondeu `ok`; esse endpoint consulta conexão e acesso básico à tabela de usuários.

## Bloqueadores da Alpha privada

1. Rotacionar a credencial PostgreSQL anteriormente exposta no Neon e atualizar `DATABASE_URL`/`DIRECT_URL` no Render. O proprietário precisa acessar o painel; não repetir o valor da credencial.
2. Confirmar a identidade da branch apontada pelo `Backend/.env` e o estado da migração `20261220000900_urban_profile`. A chave de gestão Neon disponível falhou autenticação; nenhum dado foi alterado.
3. Fazer backup do banco oficial, testar a restauração isolada e validar as migrações antes de qualquer deploy.
4. Restringir cadastro/entrada aos convidados da Alpha. Hoje `/auth/register` é público e possui rate limit, sem allowlist ou convite.
5. Validar com dois clientes reais movimento, rotação, desconexão, reconexão e persistência. Presença recíproca anterior não prova sincronização de movimento.
6. Preparar distribuição Stable segura: origem HTTPS permanente, chaves RSA de produção, assinatura Authenticode e validação de atualização/rollback em catálogo da Alpha.

## Pendências de release e condicionais

- Docker e o teste PostgreSQL nativo ignorado permanecem pendentes. Docker é necessário para validar deploy reprodutível se Render usar o Dockerfile; o health atual não revela o método de build.
- Inno Setup não está instalado. Um Launcher portátil assinado pode servir em uma entrega privada controlada, mas o instalador tradicional continua pendente.
- Não publicar no Render, alterar o Neon, aplicar migrações, distribuir o Launcher ou realizar push sem autorização final específica.
