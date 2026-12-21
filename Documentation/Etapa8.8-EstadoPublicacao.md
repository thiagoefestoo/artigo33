# Artigo33 — Estado da publicação 8.8

Atualizado em 21/12/2026. Este registro não autoriza nem executa alterações externas adicionais.

## Validações locais

- A migração `20261220000900_urban_profile` foi inspecionada: é transacional e aditiva; não contém `DROP`, `TRUNCATE` nem `DELETE`. O repositório contém 11 migrações locais. O Neon de produção foi informado com 10; não foi possível comparar checksums nem confirmar o histórico remoto sem uma conexão de produção verificável.
- O build Backend e a suíte PGlite passaram antes deste bloqueio: 40 aprovados, 0 reprovados, 1 ignorado (PostgreSQL nativo). Não são testes contra o Neon.
- `GET https://artigo33.onrender.com/health` respondeu HTTP 200 com `status: ok`. Isso não comprova o schema Urban Profile, WSS, nem a configuração de convidados.
- `NEON_EXPECTED_HOST` no `.env` local coincide com o host de conexão direta local e a URL pooled segue a forma esperada. Isso não verifica o valor configurado no Render nem prova que o host local seja a branch `production`.

## Bloqueios antes da migração e publicação

- Não há `pg_dump` nem PostgreSQL nativo acessível nesta máquina para produzir backup consistente e validar restauração isolada. Como o backup restaurável é pré-requisito, nenhuma migração, deploy ou push foi realizado.
- A credencial PostgreSQL anteriormente exposta continua exigindo rotação. No painel Neon, rotacione a senha de `neondb_owner`; no Render, atualize `DATABASE_URL` (pooled) e `DIRECT_URL` (direta) para o mesmo endpoint/banco, preservando SSL, e confirme `NEON_EXPECTED_HOST` como host direto. Nunca envie os valores pelo chat. Revise também os ambientes locais e remova qualquer cópia antiga após a troca.
- A configuração de produção do Render não é legível por esta sessão. Antes de convidar jogadores, configure `ALPHA_PRIVATE_MODE=true` e `ALPHA_ALLOWED_EMAILS` apenas com os convidados autorizados e valide que registros, logins e sessões fora da lista sejam recusados.
- O Launcher de produção ainda não tem origem HTTPS definitiva nem chave pública RSA válida: `origin.txt` está vazio e o `public.pem` local não é uma chave utilizável. Não publique o catálogo. Chaves temporárias de QA não podem ser reaproveitadas.
- Inno Setup não está instalado. A compilação do instalador Windows tradicional está bloqueada; não impede preparar depois um pacote portátil assinado, mas isso não foi produzido aqui.

## Próxima sequência segura

1. O proprietário rotaciona a credencial no Neon e atualiza os dois URLs e `NEON_EXPECTED_HOST` no Render, sem compartilhar segredos.
2. Disponibilizar uma ferramenta de backup `pg_dump` autorizada e um destino isolado; gerar backup da branch `production`, validar restauração sem tocar em `a33_restore7_20261220` e comparar migrações/checksums.
3. Somente então executar `prisma migrate deploy` em produção, confirmar `prisma migrate status` e as colunas/tabelas Urban Profile.
4. Publicar o backend validado no `main`/Render, ativar a allowlist privada e validar health, autenticação autorizada/não autorizada e WSS.
5. Configurar hospedagem HTTPS de objetos (R2 é compatível com blobs, manifesto assinado e Range), chave RSA oficial protegida fora do Git, chave pública no Launcher e processo de assinatura/instalação. Fazer build Stable apenas após confirmar endpoints e compatibilidade cliente-servidor.

Não executar testes de escrita locais enquanto `Backend/.env` apontar a um Neon remoto cuja branch não esteja identificada. Não alterar o Neon de restauração.
