param(
    [switch]$ConfirmCredentialRotated
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$envFile = Join-Path $projectRoot 'Backend/.env'
$pgBin = Join-Path $projectRoot 'Backend/.local/pgtools8/extracted/pgsql/bin'
$pgDump = Join-Path $pgBin 'pg_dump.exe'
$pgRestore = Join-Path $pgBin 'pg_restore.exe'
$expectedHost = 'ep-divine-truth-awrvl5tb.c-12.us-east-1.aws.neon.tech'

if (-not $ConfirmCredentialRotated) {
    throw 'Bloqueado: primeiro rotacione a credencial PostgreSQL no Neon e atualize DATABASE_URL, DIRECT_URL e NEON_EXPECTED_HOST no Render e em Backend/.env. Depois execute com -ConfirmCredentialRotated.'
}
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) { throw 'Backend/.env não encontrado.' }
if (-not (Test-Path -LiteralPath $pgDump -PathType Leaf) -or -not (Test-Path -LiteralPath $pgRestore -PathType Leaf)) {
    throw 'Ferramentas PostgreSQL locais não encontradas; o backup não foi iniciado.'
}

# Parse only the named environment values in memory. Never print or persist a URI.
$values = @{}
foreach ($line in Get-Content -LiteralPath $envFile) {
    if ($line -match '^\s*(DATABASE_URL|DIRECT_URL|NEON_EXPECTED_HOST)\s*=\s*(.*?)\s*$') {
        $value = $Matches[2].Trim()
        if ($value.Length -ge 2 -and (($value[0] -eq '"' -and $value[-1] -eq '"') -or ($value[0] -eq "'" -and $value[-1] -eq "'"))) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        $values[$Matches[1]] = $value
    }
}
foreach ($key in @('DATABASE_URL', 'DIRECT_URL', 'NEON_EXPECTED_HOST')) {
    if (-not $values.ContainsKey($key) -or [string]::IsNullOrWhiteSpace($values[$key])) { throw "Backend/.env está sem $key." }
}
if ($values['NEON_EXPECTED_HOST'] -ne $expectedHost) { throw 'NEON_EXPECTED_HOST não corresponde ao host direto Production esperado.' }

try { $direct = [uri]$values['DIRECT_URL']; $pooled = [uri]$values['DATABASE_URL'] }
catch { throw 'Uma URL de banco está malformada. Valores omitidos por segurança.' }
foreach ($entry in @(@{ Name='DIRECT_URL'; Uri=$direct }, @{ Name='DATABASE_URL'; Uri=$pooled })) {
    $u = $entry.Uri
    if ($u.Scheme -ne 'postgresql' -and $u.Scheme -ne 'postgres') { throw "$($entry.Name) não usa PostgreSQL." }
    $hostMatches = $u.Host -eq $expectedHost
    if ($entry.Name -eq 'DATABASE_URL') {
        $pooledExpected = $expectedHost -replace '^(ep-[^.]+)', '$1-pooler'
        $hostMatches = $u.Host -eq $pooledExpected
    }
    if (-not $hostMatches -or $u.AbsolutePath.Trim('/') -ne 'neondb') { throw "$($entry.Name) não aponta para production/neondb." }
    if ($u.Query -notmatch '(?i)(^|&)sslmode=(require|verify-full)(?:&|$)') { throw "$($entry.Name) precisa exigir TLS (sslmode=require ou verify-full)." }
    if ([string]::IsNullOrWhiteSpace($u.UserInfo)) { throw "$($entry.Name) não contém usuário de conexão." }
}

# Use correctly tokenized arguments. Secrets remain in process memory only and are
# never placed in argv, logs, output, or a generated file.
$userInfo = [uri]::UnescapeDataString($direct.UserInfo)
$separator = $userInfo.IndexOf(':')
if ($separator -lt 1 -or $separator -eq ($userInfo.Length - 1)) { throw 'DIRECT_URL não contém autenticação válida; valores omitidos.' }
$dbUser = $userInfo.Substring(0, $separator)
$dbPassword = $userInfo.Substring($separator + 1)
$env:PGPASSWORD = $dbPassword
$env:PGSSLMODE = 'require'
$env:PGCONNECT_TIMEOUT = '15'

$backupDir = Join-Path $projectRoot 'Backend/.local/production-backups'
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$dumpPath = Join-Path $backupDir "artigo33-production-$stamp.dump"
$listingPath = Join-Path $backupDir "artigo33-production-$stamp.restore-list.txt"
try {
    $dumpArgs = @('--host', $direct.Host, '--port', $(if ($direct.Port -gt 0) { [string]$direct.Port } else { '5432' }), '--username', $dbUser, '--dbname', 'neondb', '--format=custom', '--no-owner', '--no-acl', '--file', $dumpPath, '--verbose')
    $dumpOutput = & $pgDump @dumpArgs 2>&1
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $dumpPath -PathType Leaf) -or (Get-Item -LiteralPath $dumpPath).Length -lt 1024) {
        Remove-Item -LiteralPath $dumpPath -Force -ErrorAction SilentlyContinue
        throw 'pg_dump falhou; saída protegida foi suprimida e qualquer arquivo parcial foi removido.'
    }

    $listOutput = & $pgRestore '--list' $dumpPath 2>&1
    if ($LASTEXITCODE -ne 0 -or -not $listOutput) {
        Remove-Item -LiteralPath $dumpPath -Force -ErrorAction SilentlyContinue
        throw 'O arquivo criado falhou na verificação estrutural pg_restore --list; dump removido.'
    }
    # The list may contain schema object names but can also include user data in
    # comments; retain only a local count and do not save the raw listing.
    $entryCount = @($listOutput | Where-Object { $_ -match '^\s*\d+;\s' }).Count
    if ($entryCount -lt 1) {
        Remove-Item -LiteralPath $dumpPath -Force -ErrorAction SilentlyContinue
        throw 'O arquivo não contém entradas de restauração; dump removido.'
    }
    $hash = (Get-FileHash -LiteralPath $dumpPath -Algorithm SHA256).Hash
    [pscustomobject]@{ Backup = $dumpPath; Sha256 = $hash; RestoreEntries = $entryCount; SizeBytes = (Get-Item -LiteralPath $dumpPath).Length }
}
catch {
    if ($_.Exception.Message -match 'pg_dump|pg_restore|arquivo|dump') { throw $_.Exception.Message }
    throw 'Backup falhou. A saída do cliente PostgreSQL foi suprimida para evitar vazamento de dados de conexão.'
}
finally {
    Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:PGSSLMODE -ErrorAction SilentlyContinue
    Remove-Item Env:PGCONNECT_TIMEOUT -ErrorAction SilentlyContinue
}
