# Signed Android App Bundle for Google Play. The first run also creates the upload key.
# The password is typed here, lives only in this window's memory, and is never written to disk.
param([string]$Keystore = "$env:USERPROFILE\EmberfinKey\emberfin-upload.keystore", [string]$Alias = 'emberfin')
$ErrorActionPreference = 'Stop'
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.5.0f1-x86_64\Editor'
$java = "$editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin"
function Read-Password([string]$Prompt) { [Net.NetworkCredential]::new('', (Read-Host $Prompt -AsSecureString)).Password }

if (Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like '*Lumivore*' }) { Write-Host 'Close this project in Unity first.' -ForegroundColor Red; return }
try {
    if (Test-Path $Keystore) { $env:LUMIVORE_KEYSTORE_PASS = Read-Password 'Emberfin key password' }
    else {
        Write-Host 'Creating the upload key. Choose a password (6+ characters) and save it in your password manager.'
        $env:LUMIVORE_KEYSTORE_PASS = Read-Password 'New password'
        if ($env:LUMIVORE_KEYSTORE_PASS.Length -lt 6) { Write-Host 'Too short, run it again.' -ForegroundColor Red; return }
        if ($env:LUMIVORE_KEYSTORE_PASS -cne (Read-Password 'Same password again')) { Write-Host 'The two did not match, run it again.' -ForegroundColor Red; return }
        New-Item -ItemType Directory -Force (Split-Path $Keystore) | Out-Null
        $ErrorActionPreference = 'Continue'
        & "$java\keytool.exe" -genkeypair -keystore $Keystore -alias $Alias -keyalg RSA -keysize 2048 -validity 10950 -dname 'CN=Emberfin' -storepass:env LUMIVORE_KEYSTORE_PASS -keypass:env LUMIVORE_KEYSTORE_PASS
        if ($LASTEXITCODE -ne 0) { Write-Host 'The key was not created.' -ForegroundColor Red; return }
    }
    $ErrorActionPreference = 'Continue'
    & "$java\keytool.exe" -list -keystore $Keystore -alias $Alias -storepass:env LUMIVORE_KEYSTORE_PASS | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host 'Wrong password.' -ForegroundColor Red; return }
    $env:LUMIVORE_KEYSTORE = $Keystore; $env:LUMIVORE_KEY_ALIAS = $Alias; $env:LUMIVORE_KEY_PASS = $env:LUMIVORE_KEYSTORE_PASS
    $env:LUMIVORE_NDK = 'D:\dev\AndroidTools\android-ndk-r27c'; $env:LUMIVORE_SDK = "$env:LOCALAPPDATA\Android\Sdk"; $env:GRADLE_USER_HOME = "$PSScriptRoot\Build\gradle"
    Write-Host 'Building. This takes several minutes, leave the window open.'
    $p = Start-Process "$editor\Unity.exe" -ArgumentList "-batchmode -quit -projectPath `"$PSScriptRoot`" -executeMethod Lumivore.EditorTools.Builds.Aab -logFile `"$PSScriptRoot\Logs\aab-release.log`"" -PassThru -Wait
    if ($p.ExitCode -ne 0) { Write-Host 'The build failed. Go back to Claude, it can read the log.' -ForegroundColor Red; return }
    & "$java\jarsigner.exe" -verify "$PSScriptRoot\Build\Android\Emberfin.aab" | Select-Object -First 3
    Write-Host "Done. Go back to Claude. Keep a backup of $Keystore" -ForegroundColor Green
}
finally { 'LUMIVORE_KEYSTORE', 'LUMIVORE_KEYSTORE_PASS', 'LUMIVORE_KEY_ALIAS', 'LUMIVORE_KEY_PASS' | ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue } }
