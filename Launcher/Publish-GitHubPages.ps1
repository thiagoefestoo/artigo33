[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PublisherSiteRoot,
    [Parameter(Mandatory)][string]$PagesRepositoryPath,
    [string]$Owner = 'thiagoefestoo',
    [string]$Repository = 'artigo33-distribution',
    [string]$GameVersion = '1.0.34',
    [string]$LauncherVersion = '1.1.3'
)
$ErrorActionPreference = 'Stop'
$remoteExpected = "https://github.com/$Owner/$Repository.git"
$remoteActual = (& git -C $PagesRepositoryPath remote get-url origin).Trim()
if ($remoteActual -cne $remoteExpected) { throw 'Pages worktree nao corresponde ao repositorio de distribuicao autorizado.' }
if ((& git -C $PagesRepositoryPath branch --show-current).Trim() -cne 'main') { throw 'Pages deve publicar a branch main.' }
if ((& git -C $PagesRepositoryPath status --porcelain).Length -gt 0) { throw 'Worktree Pages contem alteracoes; nenhuma foi sobrescrita.' }
$stableSource = Join-Path $PublisherSiteRoot 'stable'
$stableTarget = Join-Path $PagesRepositoryPath 'stable'
$required = @(
    (Join-Path $stableSource 'game.json'),
    (Join-Path $stableSource 'launcher.json'),
    (Join-Path $stableSource "releases\game\$GameVersion.json"),
    (Join-Path $stableSource "releases\launcher\$LauncherVersion.json")
)
foreach ($path in $required) { if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Manifesto ausente: $(Split-Path $path -Leaf)." } }
if (Test-Path -LiteralPath $stableTarget) { throw 'stable/ ja existe; exige reconciliacao manual antes de atualizar.' }
New-Item -ItemType Directory -Path (Join-Path $stableTarget 'releases\game') -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stableTarget 'releases\launcher') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $stableSource 'game.json') -Destination $stableTarget
Copy-Item -LiteralPath (Join-Path $stableSource 'launcher.json') -Destination $stableTarget
Copy-Item -LiteralPath $required[2] -Destination (Join-Path $stableTarget "releases\game\$GameVersion.json")
Copy-Item -LiteralPath $required[3] -Destination (Join-Path $stableTarget "releases\launcher\$LauncherVersion.json")
$installerUrl = "https://github.com/$Owner/$Repository/releases/download/launcher-$LauncherVersion/Artigo33-Setup-$LauncherVersion-win-x64.exe"
$index = @"
<!doctype html>
<html lang="pt-BR"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>ARTIGO33 — Launcher</title><style>body{margin:0;background:#101115;color:#f4f4f0;font:16px Segoe UI,Arial,sans-serif;display:grid;min-height:100vh;place-items:center}.card{max-width:620px;margin:24px;padding:40px;background:#272930;border-radius:18px}h1{color:#ff683b}a{display:inline-block;padding:14px 20px;border-radius:9px;background:#ff683b;color:#101115;text-decoration:none;font-weight:700}p{color:#abb0bc}</style>
<main class="card"><h1>ARTIGO33</h1><p>Launcher oficial para Windows x64. O jogo inicia conectado ao ambiente Production.</p><a href="$installerUrl">Baixar Launcher $LauncherVersion</a><p>O Launcher verifica manifestos RSA-PSS/SHA-256 e os hashes dos arquivos antes da instalação.</p></main></html>
"@
Set-Content -LiteralPath (Join-Path $PagesRepositoryPath 'index.html') -Value $index -Encoding UTF8
Set-Content -LiteralPath (Join-Path $PagesRepositoryPath '.nojekyll') -Value '' -Encoding ASCII
& git -C $PagesRepositoryPath add -- index.html .nojekyll stable
if ($LASTEXITCODE -ne 0) { throw 'git add falhou no repositorio Pages.' }
& git -C $PagesRepositoryPath commit -m "Publish signed Stable catalogs for game $GameVersion and Launcher $LauncherVersion"
if ($LASTEXITCODE -ne 0) { throw 'Commit Pages falhou.' }
& git -C $PagesRepositoryPath push origin main
if ($LASTEXITCODE -ne 0) { throw 'Push Pages falhou; o catalogo ainda nao foi confirmado como live.' }
Write-Output 'Catalogos e landing page enviados; aguarde o estado Pages published e valide HTTPS antes de anunciar.'
