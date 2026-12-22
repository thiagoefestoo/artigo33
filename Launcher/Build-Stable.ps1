[CmdletBinding()]
param(
    [Parameter(Mandatory)][uri]$Origin,
    [string]$PublicKey = (Join-Path $PSScriptRoot 'App\public-stable-1.1.3.pem'),
    [string]$Compiler = 'ISCC.exe',
    [string]$SigningThumbprint,
    [uri]$TimestampUrl
)
$ErrorActionPreference = 'Stop'
if ($Origin.Scheme -ne 'https' -or $Origin.IsLoopback -or $Origin.HostNameType -ne 'Dns' -or
    $Origin.Host -notmatch '\.' -or $Origin.Host -eq 'artigo33.onrender.com' -or
    $Origin.AbsolutePath.EndsWith('/stable/') -or
    $Origin.UserInfo -or $Origin.Query -or $Origin.Fragment -or !$Origin.AbsolutePath.EndsWith('/')) {
    throw 'Informe a raiz HTTPS permanente, sem credenciais, com barra final e sem o segmento stable.'
}
$key = (Get-Content -Raw -LiteralPath $PublicKey).Trim()
if ($key -cnotmatch '\A-----BEGIN PUBLIC KEY-----\s+[a-zA-Z0-9+/=\s]+-----END PUBLIC KEY-----\z') {
    throw 'Informe apenas a chave pública RSA em formato SubjectPublicKeyInfo.'
}
if ($SigningThumbprint -and (!$TimestampUrl -or $TimestampUrl.Scheme -ne 'https' -or $SigningThumbprint -notmatch '^[a-fA-F0-9]{40}$')) {
    throw 'Para assinar, forneça a impressão digital do certificado e o serviço HTTPS de carimbo de tempo.'
}
function Set-ReleaseSignature([string]$File) {
    if (!$SigningThumbprint) { return }
    & signtool.exe sign /sha1 $SigningThumbprint /fd SHA256 /tr $TimestampUrl.AbsoluteUri /td SHA256 $File
    if ($LASTEXITCODE -ne 0) { throw 'Falha na assinatura Authenticode.' }
}
$compilerPath = (Get-Command $Compiler -CommandType Application).Source
$project = Join-Path $PSScriptRoot 'App\Artigo33.Launcher.csproj'
$version = ([xml](Get-Content -Raw -LiteralPath $project)).Project.PropertyGroup.Version
$out = Join-Path $PSScriptRoot "out\stable-$version"
$payload = Join-Path $out 'windows'
$public = Join-Path $out 'public.pem'
$config = Join-Path $out 'origin.txt'
$installer = Join-Path $PSScriptRoot 'Installer\Stable.iss'
New-Item -ItemType Directory -Path $payload -Force | Out-Null
& dotnet run --project (Join-Path $PSScriptRoot 'Publisher') -c Release -- public-key $PublicKey $public
if ($LASTEXITCODE -ne 0) { throw 'Chave pública inválida.' }
Set-Content -LiteralPath $config -Value $Origin.AbsoluteUri -Encoding Ascii
& dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None "-p:StablePublicKey=$public" "-p:StableOrigin=$config" -o $payload
if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o launcher.' }
Set-ReleaseSignature (Join-Path $payload 'Artigo33.Launcher.exe')
& $compilerPath "/DVersion=$version" "/DPayload=$payload" "/O$out" $installer
if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o instalador.' }
Set-ReleaseSignature (Join-Path $out "Artigo33-Setup-$version-win-x64.exe")
Write-Output "Arquivos locais em $out"
