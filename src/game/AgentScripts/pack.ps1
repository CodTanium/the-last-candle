# Makes the demo zip from dist/TheLastCandle + release texts, without Unity's debug folders. Usage: powershell -File AgentScripts/pack.ps1 0.1.0
param([string]$V="0.1.0")
$root=(Resolve-Path "$PSScriptRoot\..\..\..").Path; $src="$root\dist\TheLastCandle"; $zip="$root\dist\TheLastCandle-$V-win64.zip"
Copy-Item "$root\release\HOW-TO-PLAY.txt","$root\release\CREDITS.md","$root\LICENSE","$root\licences" $src -Recurse -Force
$items=Get-ChildItem $src | Where-Object { $_.Name -notmatch 'DoNotShip|BackUpThisFolder' }; Push-Location $src; & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip @($items.Name); Pop-Location
"$zip  $([math]::Round((Get-Item $zip).Length/1MB)) MB  sha256 $((Get-FileHash $zip -Algorithm SHA256).Hash)"
