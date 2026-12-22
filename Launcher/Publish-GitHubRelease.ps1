[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('game','launcher')][string]$Channel,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [Parameter(Mandatory)][string]$SiteRoot,
    [string]$InstallerPath,
    [string]$Owner = 'thiagoefestoo',
    [string]$Repository = 'artigo33-distribution'
)
$ErrorActionPreference = 'Stop'

$stable = Join-Path $SiteRoot 'stable'
$manifestPath = Join-Path $stable "$Channel.json"
if (!(Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw 'Manifesto Stable ainda nao foi empacotado.' }
$envelope = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$payload = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String([string]$envelope.Payload)) | ConvertFrom-Json
if ($payload.Channel -ne $Channel -or $payload.Version -ne $Version -or !$payload.AssetBaseUrl) {
    throw 'Manifesto nao corresponde ao canal, versao ou base de assets esperados.'
}
$expectedBase = "https://github.com/$Owner/$Repository/releases/download/$Channel-$Version/"
if ($payload.AssetBaseUrl -cne $expectedBase) { throw 'AssetBaseUrl nao corresponde ao Release imutavel esperado.' }

$credentialOutput = "protocol=https`nhost=github.com`nusername=$Owner`n`n" | & git credential fill 2>$null
if ($LASTEXITCODE -ne 0) { throw 'A credencial GitHub local nao esta disponivel.' }
$credential = @{}
foreach ($line in $credentialOutput) {
    $separator = $line.IndexOf('=')
    if ($separator -gt 0) { $credential[$line.Substring(0,$separator)] = $line.Substring($separator+1) }
}
$token = [string]$credential['password']
if ([string]::IsNullOrWhiteSpace($token)) { throw 'A credencial GitHub local nao forneceu autorizacao.' }
$headers = @{ Authorization = "Bearer $token"; Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }
$repoUrl = "https://api.github.com/repos/$Owner/$Repository"
$tag = "$Channel-$Version"
try { $release = Invoke-RestMethod -Uri "$repoUrl/releases/tags/$tag" -Headers $headers }
catch {
    if ($_.Exception.Response.StatusCode.value__ -ne 404) { throw 'Falha ao consultar o Release; detalhes de autenticacao omitidos.' }
    $body = @{ tag_name=$tag; name="ARTIGO33 $Channel $Version"; body='Arquivos de distribuicao. O catalogo assinado permanece no GitHub Pages.'; draft=$false; prerelease=$false } | ConvertTo-Json
    $release = Invoke-RestMethod -Uri "$repoUrl/releases" -Headers $headers -Method Post -ContentType 'application/json' -Body $body
}
$existing = @{}
foreach ($asset in $release.assets) { $existing[[string]$asset.name] = $asset }
foreach ($file in $payload.Files) {
    $blob = Join-Path (Join-Path $stable 'blobs') ([string]$file.Sha256)
    if (!(Test-Path -LiteralPath $blob -PathType Leaf)) { throw "Blob ausente para $($file.Path)." }
    $actual = Get-FileHash -LiteralPath $blob -Algorithm SHA256
    if ($actual.Hash -cne $file.Sha256 -or (Get-Item -LiteralPath $blob).Length -ne $file.Size) {
        throw "Integridade local invalida para $($file.Path)."
    }
    if ($existing.ContainsKey($file.Sha256)) {
        $published = $existing[$file.Sha256]
        if ($published.size -ne $file.Size -or $published.digest -and $published.digest -cne "sha256:$($file.Sha256.ToLowerInvariant())") {
            throw "Asset existente diverge do manifesto: $($file.Sha256)."
        }
        continue
    }
    $uploadBase = ([string]$release.upload_url -replace '\{.*$','')
    $name = [Uri]::EscapeDataString([string]$file.Sha256)
    $uploaded = Invoke-RestMethod -Uri "$uploadBase`?name=$name" -Headers $headers -Method Post -ContentType 'application/octet-stream' -InFile $blob
    if ($uploaded.size -ne $file.Size -or $uploaded.digest -and $uploaded.digest -cne "sha256:$($file.Sha256.ToLowerInvariant())") {
        throw "GitHub confirmou asset com tamanho/digest divergente: $($file.Sha256)."
    }
    $existing[$file.Sha256] = $uploaded
}
if ($InstallerPath) {
    if (!(Test-Path -LiteralPath $InstallerPath -PathType Leaf)) { throw 'Instalador local ausente.' }
    $installer = Get-Item -LiteralPath $InstallerPath
    $installerHash = (Get-FileHash -LiteralPath $installer.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($existing.ContainsKey($installer.Name)) {
        $published = $existing[$installer.Name]
        if ($published.size -ne $installer.Length -or $published.digest -and $published.digest -cne "sha256:$installerHash") {
            throw 'Instalador ja publicado com conteudo diferente; nao sera sobrescrito.'
        }
    }
    else {
        $uploadBase = ([string]$release.upload_url -replace '\{.*$','')
        $name = [Uri]::EscapeDataString($installer.Name)
        Invoke-RestMethod -Uri "$uploadBase`?name=$name" -Headers $headers -Method Post -ContentType 'application/octet-stream' -InFile $installer.FullName | Out-Null
    }
}
Write-Output "Assets $Channel $Version publicados/verificados no Release $tag. O indice Pages ainda nao foi atualizado."
[Array]::Clear($credentialOutput,0,$credentialOutput.Length)
$credential.Clear()
$token = $null
