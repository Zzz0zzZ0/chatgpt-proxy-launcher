param([ValidateRange(1,65535)][int]$Port=7890)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'ChatGPT-Proxy.exe'
if (!(Test-Path -LiteralPath $source)) { $source=Join-Path $PSScriptRoot 'dist\ChatGPT-Proxy.exe' }
if (!(Test-Path -LiteralPath $source)) { throw 'Build first or extract the release ZIP.' }
$dir=Join-Path $env:LOCALAPPDATA 'Programs\ChatGPT-Proxy'
$exe=Join-Path $dir 'ChatGPT-Proxy.exe'
$shell=New-Object -ComObject WScript.Shell
$label='ChatGPT ('+[char]0x4ee3+[char]0x7406+').lnk'
$desktop=[Environment]::GetFolderPath('DesktopDirectory')
$legacy=Join-Path $desktop 'ChatGPT.lnk'
$name=$label
if ((Test-Path -LiteralPath $legacy) -and $shell.CreateShortcut($legacy).TargetPath -eq $exe) { $name='ChatGPT.lnk' }
$links=@((Join-Path $desktop $name),(Join-Path ([Environment]::GetFolderPath('Programs')) $label))
foreach ($link in $links) {
    if ((Test-Path -LiteralPath $link) -and $shell.CreateShortcut($link).TargetPath -ne $exe) {
        throw "Shortcut already belongs to another application: $link"
    }
}
New-Item -ItemType Directory -Path $dir -Force | Out-Null
if ($source -ne $exe) {
    if ((Test-Path -LiteralPath $exe) -and (Get-FileHash $source).Hash -ne (Get-FileHash $exe).Hash) {
        Copy-Item -LiteralPath $exe -Destination "$exe.bak" -Force
    }
    Copy-Item -LiteralPath $source -Destination $exe -Force
}
$app=& $exe --locate | Select-Object -Last 1
$resolved=($LASTEXITCODE -eq 0 -and $app -and (Test-Path -LiteralPath $app))
foreach ($link in $links) {
    $s=$shell.CreateShortcut($link)
    $s.TargetPath=$exe
    $s.WorkingDirectory=$dir
    if (!(Test-Path -LiteralPath $link)) { $s.IconLocation="$exe,0" }
    $s.Arguments="--port=$Port"
    $s.Description="ChatGPT Proxy Launcher (127.0.0.1:$Port)"
    $s.Save()
    Write-Output $link
}
if ($resolved) {
    & $exe --repair "--port=$Port" | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Check shortcut status with --shortcuts.' }
}
