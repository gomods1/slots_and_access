# Builds the release zip: BepInEx 5 (x64) + the Release plugin + prism.dll with its licences + README, laid out as the game folder.
# No game code or art is included, and the game folder is not touched. Staged in release\, zipped into dist\; neither is committed.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "SlotsAndAccess\SlotsAndAccess.csproj"
$version = ([xml](Get-Content $proj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if ((Get-Content (Join-Path $root "SlotsAndAccess\Plugin.cs") -Raw) -notmatch ('Version = "' + [regex]::Escape($version) + '"')) { throw "Plugin.cs and the csproj ($version) do not agree on the version" }
Push-Location $root
try {
    python tools\check_lang.py; if ($LASTEXITCODE -ne 0) { throw "Not every language is complete" }
    python tools\check_keys.py; if ($LASTEXITCODE -ne 0) { throw "Texts are missing" }
} finally { Pop-Location }
$stage = Join-Path $root "release"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
$bepinex = Join-Path $root "vendor\BepInEx_win_x64_5.4.23.5.zip"
if ((Get-FileHash $bepinex -Algorithm SHA256).Hash -ne "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4") { throw "BepInEx zip: wrong SHA-256" }
Expand-Archive -Path $bepinex -DestinationPath $stage
Remove-Item (Join-Path $stage "changelog.txt") -Force
dotnet build $proj -c Release --no-incremental -nologo -v minimal "-p:NoDeploy=true"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
$plugin = Join-Path $stage "BepInEx\plugins\SlotsAndAccess"
New-Item -ItemType Directory -Force $plugin | Out-Null
$dll = Get-ChildItem (Join-Path $root "SlotsAndAccess\bin") -Recurse -Filter SlotsAndAccess.dll | Where-Object { $_.FullName -match "Release" } | Sort-Object LastWriteTime | Select-Object -Last 1
$bytes = [IO.File]::ReadAllBytes($dll.FullName)
if ([Text.Encoding]::Unicode.GetString($bytes).Contains("lastfight") -or [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1).Contains("lastfight")) { throw "The plugin holds test tools" }
Copy-Item $dll.FullName $plugin
$prism = Join-Path $root "vendor\prism"
Copy-Item (Join-Path $prism "prism.dll") $plugin
Copy-Item (Join-Path $prism "NOTICE") (Join-Path $plugin "prism-NOTICE.txt")
Copy-Item (Join-Path $prism "LICENSES") (Join-Path $plugin "prism-LICENSES") -Recurse
Copy-Item (Join-Path $root "README.md") $plugin
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "SlotsAndAccess-v$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Get-ChildItem $stage -Force | Compress-Archive -DestinationPath $zip
Write-Output "Created $zip"
