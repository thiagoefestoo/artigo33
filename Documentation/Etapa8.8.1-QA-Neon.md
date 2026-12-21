# Etapa 8.8.1 — validação QA Neon

Atualizado em 21/12/2026. Nenhuma consulta SQL nem migração foi executada nesta retomada.

## Estado confirmado

- Checkpoint de origem: `de9ef23`.
- Projeto/ID e nomes das branches (`production`, `backup-pre-urban-profile`, `qa-urban-profile`) foram informados pelo proprietário; a API não confirmou endpoint, banco ou identidade das branches nesta sessão.
- A chave de gestão Neon que existe no User Secrets local respondeu HTTP 401. Não foi exibida nem alterada.
- `Backend/.env.qa` ainda não existe; `Backend/.gitignore` ignora `.env.*`.
- A branch `backup-pre-urban-profile` não foi consultada nem modificada. Como é uma branch Neon, não substitui um dump restaurável independente.
- A migração Urban Profile segue localmente revisada como aditiva, mas o histórico/checksums remotos não foram comparados.

## Retomada segura

1. Renovar a API key no painel Neon e atualizar somente o User Secret local `Neon:ApiKey`, ou configurar localmente `Backend/.env.qa` com `DATABASE_URL` pooled e `DIRECT_URL` direta do banco `neondb` na branch `qa-urban-profile`, mais `NEON_EXPECTED_HOST` igual ao hostname direto. Não enviar esses valores no chat.
2. Confirmar por API que a branch está no projeto correto, é não primária e não é `production` nem `backup-pre-urban-profile`; conferir endpoint read-write e banco `neondb`.
3. Com a conexão QA verificada, executar `prisma migrate status`, comparar histórico/checksums, inspecionar tabelas/contagens e então `prisma migrate deploy` somente em QA.
4. Rodar integração com PostgreSQL real e comparar contagens de dados antes/depois. Se qualquer checksum ou estado divergir, parar.
5. Planejar recuperação: manter a branch de recuperação intacta; antes de migrar produção, validar que o serviço pode apontar a um endpoint restaurado compatível e definir como preservar escritas ocorridas depois do ponto de recuperação. Branch Neon, isoladamente, não demonstra que o serviço/credenciais estão prontos para rollback.
6. Somente após QA aprovado e backup/recuperação demonstrados, considerar a mesma migração em `production`, e então deploy do backend.

## Publicação Stable

O Launcher do projeto é 1.1.0; `origin.txt` não possui uma origem permanente e o `public.pem` local não é uma chave válida. Não foi gerada build Stable nem catálogo. Origem HTTPS e chave pública oficial continuam necessárias; a chave privada deve ser provisionada e mantida fora do Git. Inno Setup não está disponível.

Nenhum push, deploy, migração, criação de conta ou escrita em Neon foi feito nesta retomada.
