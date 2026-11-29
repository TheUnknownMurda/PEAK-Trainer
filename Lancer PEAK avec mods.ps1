# Lance PEAK avec les mods du profil r2modman "Default" (BepInEx + PEAK Trainer),
# comme le bouton « Start modded » de r2modman. Utilisé par le raccourci « PEAK (mods) » du Bureau.

$ErrorActionPreference = 'Stop'
$appId = '3527290'
$r2Profile = Join-Path $env:APPDATA 'r2modmanPlus-local\PEAK\profiles\Default'
$preloader = Join-Path $r2Profile 'BepInEx\core\BepInEx.Preloader.dll'

function Show-Message([string]$text) {
    (New-Object -ComObject WScript.Shell).Popup($text, 0, 'PEAK (mods)', 48) | Out-Null
}

# Steam
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamExe
if ($steam) { $steam = $steam -replace '/', '\' } else { $steam = 'C:\Program Files (x86)\Steam\steam.exe' }
if (-not (Test-Path $steam)) { Show-Message "Steam introuvable : $steam"; exit 1 }
$steamDir = Split-Path $steam

# Dossier du jeu : bibliothèque Steam principale, puis les autres bibliothèques
$libraries = @($steamDir)
$vdf = Join-Path $steamDir 'steamapps\libraryfolders.vdf'
if (Test-Path $vdf) {
    $libraries += Select-String -Path $vdf -Pattern '"path"\s+"([^"]+)"' |
        ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\\\', '\' }
}
$game = $null
foreach ($lib in $libraries) {
    $candidate = Join-Path $lib 'steamapps\common\PEAK'
    if (Test-Path (Join-Path $candidate 'PEAK.exe')) { $game = $candidate; break }
}
if (-not $game) { Show-Message 'PEAK est introuvable dans les bibliothèques Steam.'; exit 1 }
if (-not (Test-Path $preloader)) { Show-Message "BepInEx est introuvable dans le profil r2modman :`n$r2Profile"; exit 1 }

if (Get-Process -Name 'PEAK' -ErrorAction SilentlyContinue) {
    Show-Message "PEAK est déjà ouvert.`nFerme-le, puis relance ce raccourci pour avoir les mods."
    exit 0
}

# Le lanceur de BepInEx (winhttp.dll) doit être dans le dossier du jeu : une mise à jour Steam peut l'effacer.
$source = Join-Path $r2Profile 'winhttp.dll'
$target = Join-Path $game 'winhttp.dll'
if ((Test-Path $source) -and ((-not (Test-Path $target)) -or ((Get-FileHash $source).Hash -ne (Get-FileHash $target).Hash))) {
    Copy-Item $source $target -Force
}

Start-Process -FilePath $steam -ArgumentList @('-applaunch', $appId, '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$preloader`"")
