# Compile PEAK Trainer, l'installe dans le profil r2modman et fabrique les fichiers à distribuer.
# A relancer après chaque mise à jour de PEAK (la DLL "publicisée" du jeu doit être régénérée).
#
#   .\build.ps1                 # build + installation r2modman + dist\ (installateur et paquet r2modman)
#   .\build.ps1 -NoInstall      # sans toucher au profil r2modman
#   .\build.ps1 -NoDist         # sans fabriquer l'installateur ni le paquet
#
# Résultat dans dist\ :
#   PEAK-Trainer-Setup-<version>.exe   installateur Windows (pour tout le monde)
#   PEAK_Trainer-<version>.zip         paquet pour r2modman / Thunderstore (« Importer un mod local »)

param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\PEAK",
    [string]$Profile = "$env:APPDATA\r2modmanPlus-local\PEAK\profiles\Default",
    [switch]$NoInstall,
    [switch]$NoDist
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$bepinex = Join-Path $Profile "BepInEx"
$managed = Join-Path $GameDir "PEAK_Data\Managed"
$dist = Join-Path $root "dist"

if (-not (Test-Path (Join-Path $managed "Assembly-CSharp.dll"))) { throw "PEAK introuvable : $GameDir" }
if (-not (Test-Path (Join-Path $bepinex "core\BepInEx.dll"))) { throw "BepInEx introuvable dans le profil : $Profile" }

Write-Host "1/4  Publicisation d'Assembly-CSharp..." -ForegroundColor Cyan
dotnet build "$root\tools\Publicizer" -c Release -o "$root\tools\Publicizer\bin" -p:BepInExDir="$bepinex" -v q -nologo
if ($LASTEXITCODE -ne 0) { throw "Echec de compilation du Publicizer" }
dotnet "$root\tools\Publicizer\bin\Publicizer.dll" (Join-Path $managed "Assembly-CSharp.dll") "$root\lib\Assembly-CSharp.dll"
if ($LASTEXITCODE -ne 0) { throw "Echec de la publicisation" }

Write-Host "2/4  Compilation du trainer..." -ForegroundColor Cyan
dotnet build "$root\src" -c Release -o "$root\bin" -p:GameDir="$GameDir" -p:BepInExDir="$bepinex" -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "Echec de compilation (une mise à jour du jeu a peut-être renommé quelque chose)" }
$version = (Get-Item "$root\bin\PeakTrainer.dll").VersionInfo.ProductVersion -replace '\+.*$', ''

if (-not $NoInstall) {
    Write-Host "3/4  Installation dans r2modman..." -ForegroundColor Cyan
    $dest = Join-Path $bepinex "plugins\PeakTrainer"
    New-Item -ItemType Directory -Force $dest | Out-Null
    try { Copy-Item "$root\bin\PeakTrainer.dll" $dest -Force; Write-Host "     $dest" }
    catch { Write-Warning "Copie impossible (PEAK est-il ouvert ?) : $($_.Exception.Message)" }
}

if (-not $NoDist) {
    Write-Host "4/4  Fichiers à distribuer (version $version)..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Force $dist | Out-Null

    # Paquet r2modman / Thunderstore
    $stage = Join-Path $env:TEMP "PeakTrainer-package"
    Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force $stage | Out-Null
    $manifest = [ordered]@{
        name           = "PEAK_Trainer"
        version_number = $version
        website_url    = ""
        description    = "Menu de mods en jeu (Inser/F1) : vol, invincibilité, objets, caméra 3e personne, ESP, préréglages en un clic."
        dependencies   = @("BepInEx-BepInExPack_PEAK-5.4.75301")
    }
    [IO.File]::WriteAllText((Join-Path $stage "manifest.json"), ($manifest | ConvertTo-Json), (New-Object Text.UTF8Encoding($false)))
    Copy-Item "$root\assets\icon.png" $stage
    Copy-Item "$root\packaging\README.md" $stage
    Copy-Item "$root\bin\PeakTrainer.dll" $stage
    $zip = Join-Path $dist "PEAK_Trainer-$version.zip"
    Compress-Archive -Path "$stage\*" -DestinationPath $zip -Force
    Write-Host "     $zip"

    # Installateur Windows (Inno Setup)
    $iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    $payload = Join-Path $root "installer\payload\BepInExPack"
    if (-not (Test-Path (Join-Path $payload "winhttp.dll"))) {
        $pack = Get-ChildItem "$env:APPDATA\r2modmanPlus-local\PEAK\cache\BepInEx-BepInExPack_PEAK" -Directory -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending | Select-Object -First 1
        if ($pack) {
            New-Item -ItemType Directory -Force $payload | Out-Null
            Copy-Item "$($pack.FullName)\BepInExPack_PEAK\*" $payload -Recurse -Force
            # L'antivirus peut analyser les DLL fraîchement copiées : on attend qu'elles soient toutes là.
            $expected = (Get-ChildItem "$($pack.FullName)\BepInExPack_PEAK" -Recurse -File -Force).Count
            for ($i = 0; $i -lt 20 -and (Get-ChildItem $payload -Recurse -File -Force).Count -lt $expected; $i++) { Start-Sleep -Milliseconds 500 }
        }
    }
    if (-not $iscc) { Write-Warning "Inno Setup introuvable : installateur non généré (https://jrsoftware.org/isdl.php)." }
    elseif (-not (Test-Path (Join-Path $payload "winhttp.dll"))) { Write-Warning "Pack BepInEx introuvable : installateur non généré." }
    else {
        & $iscc "/Q" "/DAppVersion=$version" "$root\installer\PeakTrainer.iss"
        if ($LASTEXITCODE -ne 0) { throw "Echec de compilation de l'installateur" }
        Write-Host "     $dist\PEAK-Trainer-Setup-$version.exe"
    }
}

Write-Host "Terminé." -ForegroundColor Green
