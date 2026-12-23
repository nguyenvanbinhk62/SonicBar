# Build SonicBar. Ket qua (ghi de ban cu):
#   build\SonicBar\SonicBar.exe                  launcher nho (~vai tram KB): lan dau tai SonicBar tu GitHub release roi chay
#   release\SonicBar-<ver>-win-x64.zip           goi day du (kem file .sha256), commit + push len repo: launcher tai tu day
# SonicBar chi cai qua GitHub: khong co ban offline.
# Dung .NET SDK portable trong .tools\dotnet (cai bang dotnet-install.ps1, khong can admin).
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dotnet = Join-Path $root '.tools\dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) { throw "Khong tim thay $dotnet - can cai lai .NET 10 SDK portable." }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'
$app = Join-Path $root 'src\SonicBar\SonicBar.csproj'
$version = ([xml](Get-Content $app)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$build = Join-Path $root 'build'
if (Get-Process SonicBar -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$build*" }) {
    throw 'SonicBar trong thu muc build dang chay - hay tat truoc khi build.'
}
function Invoke-Dotnet { & $dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) loi (exit $LASTEXITCODE)" } }

# 1. Goi day du cho GitHub release: self-contained, dang thu muc (khoi dong nhanh hon ban 1 file).
$stage = Join-Path $build 'stage'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
Invoke-Dotnet publish $app -c Release -r win-x64 --self-contained true -o $stage -p:DebugType=none
# Nam o thu muc release\ cua repo (khong phai build\) de commit len GitHub. Ban cu bi xoa: chi giu ban moi nhat.
$release = Join-Path $root 'release'
New-Item -ItemType Directory -Force $release | Out-Null
Get-ChildItem $release -Filter 'SonicBar-*-win-x64.zip*' | Remove-Item -Force
$zip = Join-Path $release "SonicBar-$version-win-x64.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
[IO.File]::WriteAllText("$zip.sha256", "$hash  $(Split-Path $zip -Leaf)`n")
Remove-Item $stage -Recurse -Force
if ((Get-Item $zip).Length -ge 100MB) { Write-Warning "Goi zip >= 100 MB: GitHub se tu choi khi push. Can giam dung luong goi." }

# 2. Launcher nho.
$launcher = Join-Path $build 'SonicBar'
if (Test-Path $launcher) { Remove-Item $launcher -Recurse -Force }
Invoke-Dotnet build (Join-Path $root 'src\SonicBar.Launcher\SonicBar.Launcher.csproj') -c Release -o $launcher
# Ban sao trong release\ de nguoi dung tai SonicBar.exe tu GitHub (README tro toi thu muc nay).
Copy-Item (Join-Path $launcher 'SonicBar.exe') (Join-Path $release 'SonicBar.exe') -Force

Get-ChildItem $build, $release -Recurse -File -Include SonicBar.exe, *.zip, *.sha256 |
    Select-Object @{n='File';e={$_.FullName.Substring($root.Length+1)}}, @{n='MB';e={[math]::Round($_.Length/1MB,2)}}, LastWriteTime
