# Signed Android App Bundle for Google Play. The first run also creates the upload key.
# Key and password live in the signing folder, which git ignores. Back that folder up; never share or commit it.
param([string]$Folder = "$PSScriptRoot\signing", [string]$Alias = 'emberfin')
$ErrorActionPreference = 'Stop'
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.5.0f1-x86_64\Editor'
$java = "$editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin"
$Keystore = "$Folder\emberfin-upload.keystore"; $PassFile = "$Folder\password.txt"

if (Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like '*Lumivore*' }) { Write-Host 'Close this project in Unity first.' -ForegroundColor Red; return }
try {
    if (-not (Test-Path $Keystore)) {
        if (Test-Path $PassFile) { Write-Host 'A password file exists without its key. Restore the key from your backup.' -ForegroundColor Red; exit 1 }
        New-Item -ItemType Directory -Force $Folder | Out-Null
        & icacls.exe $Folder /inheritance:r /grant:r "${env:USERNAME}:(OI)(CI)F" 'SYSTEM:(OI)(CI)F' | Out-Null
        $bytes = New-Object byte[] 24; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($bytes); $rng.Dispose()
        [IO.File]::WriteAllText($PassFile, [BitConverter]::ToString($bytes).Replace('-', '').ToLower())
        $env:LUMIVORE_KEYSTORE_PASS = [IO.File]::ReadAllText($PassFile).Trim()
        $ErrorActionPreference = 'Continue'
        & "$java\keytool.exe" -genkeypair -keystore $Keystore -alias $Alias -keyalg RSA -keysize 2048 -validity 10950 -dname 'CN=Emberfin' -storepass:env LUMIVORE_KEYSTORE_PASS -keypass:env LUMIVORE_KEYSTORE_PASS
        if ($LASTEXITCODE -ne 0) { Write-Host 'The key was not created.' -ForegroundColor Red; exit 1 }
        Write-Host 'Created the upload key.'
    }
    $env:LUMIVORE_KEYSTORE_PASS = [IO.File]::ReadAllText($PassFile).Trim()
    $ErrorActionPreference = 'Continue'
    & "$java\keytool.exe" -list -keystore $Keystore -alias $Alias -storepass:env LUMIVORE_KEYSTORE_PASS | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host 'Wrong password.' -ForegroundColor Red; exit 1 }
    $env:LUMIVORE_KEYSTORE = $Keystore; $env:LUMIVORE_KEY_ALIAS = $Alias; $env:LUMIVORE_KEY_PASS = $env:LUMIVORE_KEYSTORE_PASS
    $env:LUMIVORE_NDK = 'D:\dev\AndroidTools\android-ndk-r27c'; $env:LUMIVORE_SDK = "$env:LOCALAPPDATA\Android\Sdk"; $env:GRADLE_USER_HOME = "$PSScriptRoot\Build\gradle"
    Write-Host 'Building. This takes several minutes, leave the window open.'
    $p = Start-Process "$editor\Unity.exe" -ArgumentList "-batchmode -quit -buildTarget Android -projectPath `"$PSScriptRoot`" -executeMethod Lumivore.EditorTools.Builds.Aab -logFile `"$PSScriptRoot\Logs\aab-release.log`"" -PassThru -Wait
    if ($p.ExitCode -ne 0) { Write-Host 'The build failed. Go back to Claude, it can read the log.' -ForegroundColor Red; exit 1 }
    & "$java\jarsigner.exe" -verify "$PSScriptRoot\Build\Android\Emberfin.aab" | Select-Object -First 3
    Write-Host "Done. Go back to Claude. Keep a backup of $Folder" -ForegroundColor Green
}
finally { 'LUMIVORE_KEYSTORE', 'LUMIVORE_KEYSTORE_PASS', 'LUMIVORE_KEY_ALIAS', 'LUMIVORE_KEY_PASS' | ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue } }
