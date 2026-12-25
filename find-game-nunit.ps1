$root = "D:\Project\MyCarCompany"

Write-Host "=== NUnit/test refs in game code (outside Tests) ==="
Get-ChildItem "$root\Assets" -Recurse -Include *.cs |
    Where-Object { $_.FullName -notmatch "\\Tests\\" } |
    Select-String -Pattern "NUnit|UnityTest|TestTools|TestRunner|\[Test\b|\[Performance\b" |
    ForEach-Object {
        Write-Host ("  " + $_.Path.Replace($root + "\", "") + ":" + $_.LineNumber + ": " + $_.Line.Trim())
    }

Write-Host "`n=== GameCode.asmdef references ==="
$gasm = Get-ChildItem "$root\Assets" -Recurse -Filter "GameCode.asmdef"
if ($gasm) {
    Get-Content $gasm.FullName
} else {
    Write-Host "  GameCode.asmdef not found"
}

Read-Host "Press Enter to close"
