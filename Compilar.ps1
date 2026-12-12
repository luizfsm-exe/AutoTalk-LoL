param([string]$Output = (Join-Path $PSScriptRoot 'AutoTalkLoL.exe'))

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'O compilador do .NET Framework 4 não foi encontrado.'
}

$sources = @('Program.cs', 'MainWindow.cs', 'Microphone.cs', 'MuteHotkey.cs', 'PushToTalk.cs', 'VoiceGate.cs') |
    ForEach-Object { Join-Path $PSScriptRoot $_ }
$manifest = Join-Path $PSScriptRoot 'AutoTalkLoL.manifest'
$icon = Join-Path $PSScriptRoot 'AutoTalkLoL.ico'
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /warnaserror+ /codepage:65001 `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/win32manifest:$manifest" `
    "/win32icon:$icon" "/resource:$icon,AutoTalkLoL.Icon" "/out:$Output" @sources
if ($LASTEXITCODE -ne 0) {
    throw "Falha na compilação (código $LASTEXITCODE)."
}
