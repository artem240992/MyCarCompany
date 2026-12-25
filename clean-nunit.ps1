$root = "D:\Project\MyCarCompany"

Write-Host "=== 1. Direct entry in manifest.json ==="
Select-String -Path "$root\Packages\manifest.json" -Pattern "performance"

Write-Host "`n=== 2. Who depends on performance package ==="
Get-ChildItem "$root\Library\PackageCache" -Recurse -Filter package.json |
    Select-String -Pattern "test-framework.performance" -List |
    ForEach-Object { Write-Host ("  " + $_.Path) }

Write-Host "`n=== 3. Cleaning Unity.PerformanceTesting from asmdef ==="
Get-ChildItem "$root\Assets" -Recurse -Filter *.asmdef | ForEach-Object {
    $json = Get-Content $_.FullName -Raw | ConvertFrom-Json
    if ($json.references) {
        $before = @($json.references) -join ";"
        $json.references = @($json.references | Where-Object { $_ -notmatch "Unity\.PerformanceTesting|TestRunner" })
        if ((@($json.references) -join ";") -ne $before) {
            Copy-Item $_.FullName "$($_.FullName).bak" -Force
            ($json | ConvertTo-Json -Depth 6) | Set-Content $_.FullName -Encoding UTF8
            Write-Host ("  Cleaned: " + $_.FullName)
        }
    }
}

Write-Host "`n=== 4. NUnit/PerfTesting in game code (outside Tests) ==="
Get-ChildItem "$root\Assets" -Recurse -Include *.cs |
    Where-Object { $_.FullName -notmatch "\\Tests\\" } |
    Select-String -Pattern "using NUnit\.Framework|using UnityEngine\..TestTools|using Unity\.PerformanceTesting|\[Performance\]" -List |
    ForEach-Object { Write-Host ("  " + $_.Path + ":" + $_.LineNumber) }

Write-Host "`n=== 5. Game asmdef referencing test assemblies ==="
Get-ChildItem "$root\Assets" -Recurse -Filter *.asmdef |
    Where-Object { $_.FullName -notmatch "\\Tests\\" } |
    Select-String -Pattern '"TestRunner"|GameSmokeTests|"Tests' -List |
    ForEach-Object { Write-Host ("  " + $_.Path) }

Write-Host "`nDone."
Read-Host "Press Enter to close"
