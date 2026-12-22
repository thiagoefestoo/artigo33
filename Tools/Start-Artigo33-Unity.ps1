param(
    [ValidateSet('Production', 'QA')]
    [string]$Environment = 'Production',
    [string]$UnityExe
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$projectVersionFile = Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt'
$versionLine = Get-Content -LiteralPath $projectVersionFile | Where-Object { $_ -match '^m_EditorVersion:\s*(.+)$' } | Select-Object -First 1
if (-not $versionLine) { throw 'ProjectSettings/ProjectVersion.txt não contém m_EditorVersion.' }
$editorVersion = [regex]::Match($versionLine, '^m_EditorVersion:\s*(.+)$').Groups[1].Value.Trim()
if (-not $UnityExe) {
    $UnityExe = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
    throw "Unity $editorVersion não encontrado em '$UnityExe'. Passe -UnityExe com o caminho instalado."
}

$target = $projectRoot.TrimEnd('\')
$existing = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $_.CommandLine -and $_.CommandLine.IndexOf($target, [StringComparison]::OrdinalIgnoreCase) -ge 0
} | Select-Object -First 1
if ($existing) {
    throw "O Editor original já está aberto (PID $($existing.ProcessId)). Não o reiniciei para preservar estado. Use ARTIGO33 > Ambiente > '$Environment API e LoginScene' no Editor atual."
}

$env:ARTIGO33_USE_PRODUCTION_API = if ($Environment -eq 'Production') { '1' } else { '0' }
$executeMethod = 'Artigo33.EditorTools.Artigo33EnvironmentStartup.OpenLoginForInheritedEnvironment'
$arguments = @('-projectPath', ('"' + $projectRoot + '"'), '-executeMethod', $executeMethod)
Start-Process -FilePath $UnityExe -ArgumentList $arguments -WorkingDirectory $projectRoot
Write-Host "Unity iniciado no projeto original: $projectRoot"
Write-Host "Profile: $Environment. Unity reopens its last saved scene; use ARTIGO33 > Environment > the corresponding API/LoginScene menu after import. No automatic sign-in occurs."
