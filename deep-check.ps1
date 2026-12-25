$root = "D:\Project\MyCarCompany"

Write-Host "=== 1. All asmdef files and their locations ==="
Get-ChildItem "$root\Assets" -Recurse -Filter *.asmdef -Force | ForEach-Object {
    $j = Get-Content $_.FullName -Raw | ConvertFrom-Json
    Write-Host ("  " + $_.FullName.Replace($root + "\", "") + "  [name: " + $j.name + "]")
}

Write-Host "`n=== 2. Loose .cs files in Tests root (outside EditMode/PlayMode) ==="
Get-ChildItem "$root\Assets\Tests" -File -Filter *.cs -ErrorAction SilentlyContinue |
    ForEach-Object { Write-Host ("  " + $_.FullName.Replace($root + "\", "")) }
if (-not (Get-ChildItem "$root\Assets\Tests" -File -Filter *.cs -ErrorAction SilentlyContinue)) {
    Write-Host "  none"
}

Write-Host "`n=== 3. playModeTestRunnerEnabled flag in ProjectSettings ==="
Select-String -Path "D:\Project\MyCarCompany\ProjectSettings\ProjectSettings.asset" -Pattern "playModeTestRunnerEnabled|playmode|Tests" |
    ForEach-Object { Write-Host ("  " + $_.Line.Trim()) }

Read-Host "Press Enter to close"
