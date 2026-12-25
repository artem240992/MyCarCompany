$root = "D:\Project\MyCarCompany"

# --- 1. Delete .bak files created by the previous script ---
Write-Host "=== 1. Deleting .bak files under Assets\Tests ==="
Get-ChildItem "$root\Assets\Tests" -Recurse -Filter *.asmdef.bak -ErrorAction SilentlyContinue |
    ForEach-Object {
        Remove-Item $_.FullName -Force
        Write-Host ("  Deleted: " + $_.FullName)
    }
if (-not (Get-ChildItem "$root\Assets\Tests" -Recurse -Filter *.asmdef.bak -ErrorAction SilentlyContinue)) {
    Write-Host "  None found."
}

# --- 2. Verify GameSmokeTests.asmdef has nunit reference ---
Write-Host "`n=== 2. Checking GameSmokeTests.asmdef ==="
$asmdef = Join-Path $root "Assets\Tests\PlayMode\GameSmokeTests.asmdef"
if (Test-Path $asmdef) {
    $content = Get-Content $asmdef -Raw
    if ($content -match "nunit\.framework\.dll" -and $content -match "UnityEngine\.TestRunner" -and $content -match "UnityEditor\.TestRunner") {
        Write-Host "  OK: nunit + TestRunner references are present."
    } else {
        Write-Host "  PROBLEM: references are missing! Restore the asmdef content manually."
        Write-Host ("  Current content:`n" + $content)
    }
} else {
    Write-Host "  File not found: $asmdef"
}

# --- 3. Disable playmode tests in player builds (ProjectSettings.asset) ---
Write-Host "`n=== 3. Disabling 'Enable playmode tests for all assemblies' ==="
$settings = Join-Path $root "ProjectSettings\ProjectSettings.asset"
if (Test-Path $settings) {
    $text = Get-Content $settings -Raw
    if ($text -match "enableUnityPlayModeTests:\s*1") {
        $text = $text -replace "enableUnityPlayModeTests:\s*1", "enableUnityPlayModeTests: 0"
        Copy-Item $settings "$settings.bak" -Force
        Set-Content -Path $settings -Value $text -Encoding UTF8
        Write-Host "  Changed enableUnityPlayModeTests: 1 -> 0 (backup saved as ProjectSettings.asset.bak)"
    } elseif ($text -match "enableUnityPlayModeTests:\s*0") {
        Write-Host "  Already disabled."
    } else {
        Write-Host "  Flag not found in ProjectSettings.asset - turn it off manually:"
        Write-Host "  Edit > Project Settings > Test Framework"
    }
} else {
    Write-Host "  ProjectSettings.asset not found!"
}

# --- 4. Delete Library (stale Bee artifacts with nunit) ---
Write-Host "`n=== 4. Deleting Library folder ==="
$lib = Join-Path $root "Library"
if (Test-Path $lib) {
    $sizeMb = [math]::Round((Get-ChildItem $lib -Recurse -File -ErrorAction SilentlyContinue |
                Measure-Object -Property Length -Sum).Sum / 1MB)
    Write-Host ("  Library size: " + $sizeMb + " MB. Deleting (may take a few minutes)...")
    Remove-Item $lib -Recurse -Force -ErrorAction Continue
    if (Test-Path $lib) {
        Write-Host "  WARNING: some files could not be deleted (Unity still running?)"
        Write-Host "  Close Unity and run this script again."
    } else {
        Write-Host "  Library deleted."
    }
} else {
    Write-Host "  Library not found (already deleted)."
}

# --- 5. Delete Temp leftovers from previous builds ---
Write-Host "`n=== 5. Deleting Temp folder ==="
$tmp = Join-Path $root "Temp"
if (Test-Path $tmp) {
    Remove-Item $tmp -Recurse -Force -ErrorAction Continue
    Write-Host "  Temp deleted."
} else {
    Write-Host "  Temp not found."
}

Write-Host "`nAll done. Now:"
Write-Host "  1. Open the project in Unity and wait for recompile."
Write-Host "  2. Build the player."
Read-Host "Press Enter to close"
