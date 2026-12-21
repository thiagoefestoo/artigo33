# Artigo33 — publicação das etapas 1 a 5

Procedimento para execução após autorização. Use PowerShell na raiz de uma cópia limpa da revisão aprovada. Pare no primeiro erro ou divergência. Registre a revisão, o deploy anterior do Render, a versão anterior do jogo e o catálogo assinado. Não inclua outras mudanças locais. Confira no pacote as três migrações, dice.ts, health.ts, WorldPresence.cs, LocalPistol.cs e seus metadados Unity.

## 1. Preparação

Use Node 24, Unity 6000.6.1f1 com Windows Build Support, SDK .NET do Launcher e ferramentas PostgreSQL compatíveis com o servidor. Configure os segredos do ambiente seguro conforme render.yaml, preservando os dois segredos JWT. Configure dois serviços libpq com TLS e credenciais protegidas. `a33_prod` deve apontar ao mesmo banco direto confirmado por neon:check. `a33_restore` deve apontar a um banco vazio isolado com outro destino. Confirme os destinos separadamente antes de restaurar. Não inclua senhas na linha de comando.

```powershell
$ErrorActionPreference = 'Stop'
function Confirm-ExitCode { if ($LASTEXITCODE -ne 0) { throw "Falha $LASTEXITCODE" } }
npm.cmd --prefix Backend ci
Confirm-ExitCode
npm.cmd --prefix Backend run build
Confirm-ExitCode
npm.cmd --prefix Backend run neon:check
Confirm-ExitCode
git ls-files Backend/prisma/migrations Backend/src/dice.ts Backend/src/health.ts Assets/Artigo33/Scripts/Networking/WorldPresence.cs Assets/Artigo33/Combat/Scripts/LocalPistol.cs
```

Confirme o histórico até `20261219000200_vehicle_seats`. As únicas pendências esperadas são `20261220000100_character_persistence`, `20261220000200_dice_rolls` e `20261220000300_character_health`. Se o histórico real divergir, interrompa. Confira o destino HTTPS de produção do cliente. Gere a build sem Development Build. Defina $GameBuild como pasta absoluta vazia, $GameVersion como versão crescente, $Site como catálogo privado de preparação e $PrivateKey como caminho da chave existente.

```powershell
$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.1f1\Editor\Unity.exe'
$build = Start-Process -FilePath $Unity -ArgumentList "-batchmode -quit -projectPath `"$PWD`" -buildTarget Win64 -buildWindows64Player `"$GameBuild\Artigo33.exe`" -logFile `"$GameBuild-build.log`"" -WindowStyle Hidden -Wait -PassThru
if ($build.ExitCode -ne 0) { throw 'Build Unity falhou' }
dotnet run --project Launcher/Publisher -c Release -- pack game $GameVersion $GameBuild $Site $PrivateKey
Confirm-ExitCode
```

## 2. Backup e comparação

Pause acessos e gravações, inclusive processos em segundo plano. Mantenha a janela de manutenção até a validação. Crie também um ponto de recuperação no Neon e registre o horário UTC. Use uma pasta protegida fora do repositório em $BackupDir. A restauração abaixo destina-se exclusivamente ao banco isolado.

```powershell
$dump = Join-Path $BackupDir ("artigo33-" + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '.dump')
pg_dump --dbname=service=a33_prod --format=custom --file=$dump
Confirm-ExitCode
Get-FileHash $dump -Algorithm SHA256
pg_restore --dbname=service=a33_restore --no-owner --no-privileges --single-transaction --exit-on-error $dump
Confirm-ExitCode
$audit = @'
SET TIME ZONE 'UTC';
SELECT id, md5((to_jsonb(c) - ARRAY['appearance_version','hp','max_hp','hp_version'])::text) FROM characters c ORDER BY id;
SELECT id, selected_character_id FROM users ORDER BY id;
SELECT id, md5(to_jsonb(i)::text) FROM inventory i ORDER BY id;
'@
function Get-CharacterAudit([string]$service) {
    $rows = psql "service=$service" -X -qAt -v ON_ERROR_STOP=1 -c $audit
    Confirm-ExitCode
    return ($rows -join "`n")
}
$baseline = Get-CharacterAudit a33_prod
if ($baseline -cne (Get-CharacterAudit a33_restore)) { throw 'Backup divergente' }
```

## 3. Migração e publicação

No Render, selecione a revisão aprovada em **artigo33-api** e faça deploy manual. Confira se o serviço reflete render.yaml. O pré-deploy executa `npm run neon:deploy` em Backend e a imagem inicia `node dist/main.js`. Não execute a migração em duplicidade. Se a migração for feita separadamente, use `npm.cmd --prefix Backend run neon:deploy` uma única vez em ambiente autorizado. Mantenha clientes antigos fora da sessão.

```powershell
npm.cmd --prefix Backend run neon:verify
Confirm-ExitCode
if ($baseline -cne (Get-CharacterAudit a33_prod)) { throw 'Dados divergentes' }
psql 'service=a33_prod' -X -v ON_ERROR_STOP=1 -c 'SELECT count(*) AS divergencias FROM characters WHERE hp<>100 OR max_hp<>100 OR hp_version<>0 OR appearance_version<>0; SELECT count(*) FROM character_creations; SELECT count(*) FROM dice_rolls; SELECT count(*) FROM health_events;'
Confirm-ExitCode
Invoke-RestMethod "$env:ARTIGO33_PRODUCTION_API_URL/health"
```

Exija zero divergências, tabelas acessíveis e status ok antes de permitir gravações. Use duas contas autorizadas para verificar login, seleção, WebSocket, uma rolagem única compartilhada e HP após reconexão. O comando opcional `npm.cmd --prefix Backend run test:production` cria registros permanentes e exige autorização para escrita. Não execute a suíte de integração contra produção.

Conforme Launcher/README.md, publique no armazenamento autorizado primeiro os novos objetos de stable/blobs, depois stable/releases/game/X.Y.Z.json e por último substitua atomicamente stable/game.json. Preserve os arquivos antigos. Confira a assinatura e a atualização pelo launcher antes de reabrir. O envio depende do provedor de armazenamento configurado.

## 4. Reversão

Suspenda gravações. Registre o estado atual e faça novo backup. Em falha de aplicação, reverta o Render para a imagem anterior já construída, sem repetir o pré-deploy antigo contra o histórico mais novo. Preserve tabelas e colunas aditivas. Reempacote a build anterior com versão superior à já distribuída e repita a ordem de upload. Não permita versões mistas. Verifique os dados, a saúde e os fluxos da versão anterior antes de liberar.

Em falha de migração ou divergência, mantenha o acesso fechado. Restaure o backup ou ponto de recuperação em outro banco vazio, compare os dados e reconcilie gravações posteriores. Só troque os destinos direto e pooled juntos mediante autorização específica. Nunca restaure por cima da produção nem apague o histórico de migrações. Valide novamente antes de liberar.
