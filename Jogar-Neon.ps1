$ErrorActionPreference = 'Stop'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.1f1\Editor\Unity.exe'
if (!(Test-Path $unity)) { throw 'Unity 6000.6.1f1 ausente' }
$backend = Join-Path $PSScriptRoot Backend
$env:ARTIGO33_USE_PRODUCTION_API = '0'
$listener = Get-NetTCPConnection -LocalPort 3000 -State Listen -ErrorAction SilentlyContinue
if ($listener) {
    $api = Get-CimInstance Win32_Process -Filter "ProcessId=$($listener.OwningProcess)"
    if (!$api -or !$api.CommandLine.Contains((Join-Path $backend 'scripts\play-neon.cjs'))) { throw 'Porta 3000 ocupada por outro processo.' }
} else {
    Push-Location $backend
    try {
        npm.cmd run build
        if ($LASTEXITCODE) { throw 'Falha ao compilar o Backend' }
        $api = Start-Process node.exe -ArgumentList ('"'+(Join-Path $backend 'scripts\play-neon.cjs')+'"') -WorkingDirectory $backend -WindowStyle Hidden -PassThru
        for ($i=0; $i -lt 45; $i++) {
            if ($api.HasExited) { throw 'API encerrou. Verifique npm.cmd --prefix Backend run neon:verify' }
            if (Get-NetTCPConnection -LocalPort 3000 -State Listen -OwningProcess $api.Id -ErrorAction SilentlyContinue) { break }
            Start-Sleep -Milliseconds 750
        }
        if ($i -eq 45) { throw 'Timeout da API' }
    } finally { Pop-Location }
}
if ((Invoke-RestMethod http://127.0.0.1:3000/health -TimeoutSec 15).status -ne 'ok') { throw 'API indisponivel' }
if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$PSScriptRoot*" }) {
    Write-Host 'No Editor aberto, use Artigo33 > Jogar pelo login.'
} else {
    Start-Process $unity -ArgumentList ('-projectPath "'+$PSScriptRoot+'" -executeMethod Artigo33.PlayNeon.StartLogin')
}


