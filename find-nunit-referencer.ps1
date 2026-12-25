$assemblies = "D:\Project\MyCarCompany\Library\Bee\PlayerScriptAssemblies\*.dll"

Write-Host "=== DLLs referencing nunit.framework ==="
Get-ChildItem $assemblies | ForEach-Object {
    $bytes = [System.IO.File]::ReadAllBytes($_.FullName)
    $text = [System.Text.Encoding]::ASCII.GetString($bytes)
    if ($text -match "nunit.framework") {
        Write-Host ("  FOUND: " + $_.Name)
    }
}
Write-Host "=== done ==="
Read-Host "Press Enter to close"
