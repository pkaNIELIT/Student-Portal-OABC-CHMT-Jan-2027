$workspacePath = "D:\Student Portal OABC CHMT Jan 2027"
$tempAspNetPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\Temporary ASP.NET Files"

Write-Host "===============================================" -ForegroundColor Cyan
Write-Host "DLL Block Fix Script" -ForegroundColor Cyan
Write-Host "===============================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Unblock all files in the workspace
Write-Host "[STEP 1] Unblocking all files in workspace..." -ForegroundColor Yellow
Write-Host "Path: $workspacePath" -ForegroundColor Gray

$unblockCount = 0
Get-ChildItem -Recurse -Path $workspacePath -ErrorAction SilentlyContinue | ForEach-Object {
    Unblock-File -Path $_.FullName -ErrorAction SilentlyContinue
    $unblockCount++
}
Write-Host "Unblocked $unblockCount files" -ForegroundColor Green
Write-Host ""

# Step 2: Clear temporary ASP.NET files
Write-Host "[STEP 2] Clearing temporary ASP.NET files..." -ForegroundColor Yellow
Write-Host "Path: $tempAspNetPath" -ForegroundColor Gray

if (Test-Path $tempAspNetPath) {
    Remove-Item -Path $tempAspNetPath -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Cleared temporary ASP.NET files" -ForegroundColor Green
}
else {
    Write-Host "Temporary ASP.NET path does not exist (may be first build)" -ForegroundColor Yellow
}
Write-Host ""

# Step 3: Unblock specific Bin folder
Write-Host "[STEP 3] Unblocking Bin folder DLLs specifically..." -ForegroundColor Yellow
$binPath = "$workspacePath\NIELIT_WEB\Bin"

if (Test-Path $binPath) {
    $binFiles = Get-ChildItem -Path $binPath -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.Extension -eq ".dll" -or $_.Extension -eq ".exe" }
    $binFiles | ForEach-Object {
        Unblock-File -Path $_.FullName -ErrorAction SilentlyContinue
    }
    $count = ($binFiles | Measure-Object).Count
    Write-Host "Unblocked $count files in Bin folder" -ForegroundColor Green
}
else {
    Write-Host "Bin folder not found at $binPath" -ForegroundColor Yellow
}
Write-Host ""

Write-Host "===============================================" -ForegroundColor Cyan
Write-Host "FIX COMPLETE" -ForegroundColor Cyan
Write-Host "===============================================" -ForegroundColor Cyan
Write-Host ""

