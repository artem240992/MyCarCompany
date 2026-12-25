$root = "D:\Project\MyCarCompany"

$rsp = Get-ChildItem "$root\Library\Bee\artifacts\rsp\*.rsp" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
Write-Host ("=== 1. Reading rsp: " + $rsp.FullName + " ===")

Write-Host "`n--- lines with nunit ---"
Get-Content $rsp.FullName | Select-String -Pattern "nunit" |
    ForEach-Object { Write-Host $_.Line }

Write-Host "`n--- lines with Tests ---"
Get-Content $rsp.FullName | Select-String -Pattern "Tests" |
    ForEach-Object { Write-Host $_.Line }

Write-Host "`n--- lines with PerformanceTesting ---"
Get-Content $rsp.FullName | Select-String -Pattern "PerformanceTesting" |
    ForEach-Object { Write-Host $_.Line }

Write-Host "`n=== 2. Which packages depend on test-framework.performance ==="
Get-ChildItem "$root\Library\PackageCache" -Directory | ForEach-Object {
    $pj = Join-Path $_.FullName "package.json"
    if (Test-Path $pj) {
        $j = Get-Content $pj -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($j.dependencies -and ($j.dependencies.PSObject.Properties.Name -contains "com.unity.test-framework.performance")) {
            Write-Host ("  " + $j.name + " v" + $j.version + " -> depends on test-framework.performance " + $j.dependencies."com.unity.test-framework.performance")
        }
    }
}

Read-Host "Press Enter to close"
