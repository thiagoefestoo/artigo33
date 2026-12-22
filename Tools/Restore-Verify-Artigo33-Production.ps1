param(
    [Parameter(Mandatory = $true)]
    [string]$DumpPath
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$pgBin = Join-Path $projectRoot 'Backend/.local/pgtools8/extracted/pgsql/bin'
$pgRestore = Join-Path $pgBin 'pg_restore.exe'
$psql = Join-Path $pgBin 'psql.exe'
if (-not (Test-Path -LiteralPath $pgRestore -PathType Leaf) -or -not (Test-Path -LiteralPath $psql -PathType Leaf)) {
    throw 'Ferramentas PostgreSQL locais não encontradas.'
}
if (-not (Test-Path -LiteralPath $DumpPath -PathType Leaf)) { throw 'Arquivo de dump não encontrado.' }
if (-not $env:ARTIGO33_RESTORE_VERIFY_URL) {
    throw 'Configure ARTIGO33_RESTORE_VERIFY_URL somente no processo local para um banco descartável loopback chamado a33_restore_verify_*.'
}

try { $target = [uri]$env:ARTIGO33_RESTORE_VERIFY_URL }
catch { throw 'URL local de restauração malformada; valor omitido por segurança.' }
$dbName = $target.AbsolutePath.Trim('/')
if ($target.Scheme -notin @('postgresql', 'postgres') -or $target.Host -notin @('127.0.0.1', 'localhost', '::1') -or $dbName -notmatch '^a33_restore_verify_[A-Za-z0-9_-]+$') {
    throw 'Destino recusado. A validação exige PostgreSQL local loopback e banco descartável a33_restore_verify_*.'
}
$userinfo = [uri]::UnescapeDataString($target.UserInfo)
$sep = $userinfo.IndexOf(':')
if ($sep -lt 1) { throw 'URL local sem usuário; valores omitidos.' }
$dbUser = $userinfo.Substring(0, $sep)
$env:PGPASSWORD = $userinfo.Substring($sep + 1)
$env:PGSSLMODE = 'disable'
$port = if ($target.Port -gt 0) { [string]$target.Port } else { '5432' }
try {
    # Refuse to merge a production snapshot into an existing local database.
    $preflightSql = "SELECT count(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';"
    $preflightArgs = @('--host', $target.Host, '--port', $port, '--username', $dbUser, '--dbname', $dbName, '--no-psqlrc', '--tuples-only', '--no-align', '--set=ON_ERROR_STOP=1', '--command', $preflightSql)
    $existingTables = @(& $psql @preflightArgs 2>&1)
    if ($LASTEXITCODE -ne 0 -or $existingTables.Count -ne 1 -or $existingTables[0] -notmatch '^0$') {
        throw 'Restauração recusada: o banco local de verificação precisa ser novo e vazio.'
    }
    $restoreArgs = @('--host', $target.Host, '--port', $port, '--username', $dbUser, '--dbname', $dbName, '--no-owner', '--no-acl', '--exit-on-error', '--single-transaction', $DumpPath)
    $null = & $pgRestore @restoreArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw 'Restauração falhou; saída com dados foi suprimida.' }

    $verifySql = 'SELECT ''migration_rows='' || count(*) FROM "_prisma_migrations"; SELECT ''user_tables='' || count(*) FROM information_schema.tables WHERE table_schema=''public'' AND table_type=''BASE TABLE'';'
    $psqlArgs = @('--host', $target.Host, '--port', $port, '--username', $dbUser, '--dbname', $dbName, '--no-psqlrc', '--tuples-only', '--no-align', '--set=ON_ERROR_STOP=1', '--command', $verifySql)
    $result = @(& $psql @psqlArgs 2>&1)
    if ($LASTEXITCODE -ne 0 -or $result.Count -lt 2) { throw 'Restauração completou, mas as verificações estruturais falharam.' }
    [pscustomobject]@{ Restore = 'OK'; Database = $dbName; Verification = $result }
}
catch {
    throw $_.Exception.Message
}
finally {
    Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:PGSSLMODE -ErrorAction SilentlyContinue
}
