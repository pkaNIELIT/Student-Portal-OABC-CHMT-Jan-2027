# Diagnostic script for Aspir.dll block issue
# Run as Administrator

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Aspir.dll Block Diagnostic" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check file status
$aspirPath = "D:\Student Portal OABC CHMT Jan 2027\NIELIT_WEB\Bin\Aspir.dll"

Write-Host "1. Checking file properties..." -ForegroundColor Yellow
$file = Get-Item $aspirPath -ErrorAction SilentlyContinue
if ($file) {
	Write-Host "   File exists: YES" -ForegroundColor Green
	Write-Host "   Size: $($file.Length) bytes"
	Write-Host "   Last Modified: $($file.LastWriteTime)"

	# Check for Zone.Identifier stream (indication of download block)
	$zoneId = Get-Item $aspirPath -Stream Zone.Identifier -ErrorAction SilentlyContinue
	if ($zoneId) {
		Write-Host "   Zone.Identifier stream: EXISTS (downloaded file)" -ForegroundColor Red
	} else {
		Write-Host "   Zone.Identifier stream: NOT FOUND" -ForegroundColor Green
	}
}
Write-Host ""

# Check digital signature
Write-Host "2. Checking digital signature..." -ForegroundColor Yellow
$sig = Get-AuthenticodeSignature $aspirPath
Write-Host "   Signature Status: $($sig.Status)" -ForegroundColor $(if($sig.Status -eq 'Valid'){'Green'}else{'Red'})
if ($sig.SignerCertificate) {
	Write-Host "   Signed by: $($sig.SignerCertificate.Subject)"
}
Write-Host ""

# Check Windows Defender status
Write-Host "3. Checking Windows security policies..." -ForegroundColor Yellow
$smartScreen = Get-MpPreference -ErrorAction SilentlyContinue | Select-Object DisableRealtimeMonitoring
Write-Host "   Real-time protection: $($smartScreen.DisableRealtimeMonitoring)" -ForegroundColor Gray

# Try to read WDAC policy
$wdacPolicy = Get-CimInstance -Namespace 'root\cimv2\mdm\dmmap' -ClassName 'MDM_DeviceGuard_Policy02_Platform' -ErrorAction SilentlyContinue
if ($wdacPolicy) {
	Write-Host "   WDAC/AppControl ENABLED (corporate policy)" -ForegroundColor Red
} else {
	Write-Host "   WDAC/AppControl not detected" -ForegroundColor Green
}
Write-Host ""

# Check IIS App Pool identity
Write-Host "4. Checking IIS configuration..." -ForegroundColor Yellow
$appPool = Get-IISAppPool | Where-Object { $_.Name -like "*NIELIT*" -or $_.Name -eq "DefaultAppPool" } | Select-Object Name, ManagedRuntimeVersion, ManagedPipelineMode, ProcessModel
if ($appPool) {
	Write-Host "   App Pool: $($appPool.Name)" -ForegroundColor Green
	Write-Host "   Runtime: $($appPool.ManagedRuntimeVersion)"
	Write-Host "   Identity: $($appPool.ProcessModel.IdentityType)"
} else {
	Write-Host "   Could not identify app pool" -ForegroundColor Yellow
}
Write-Host ""

# Check web.config for Aspir reference
Write-Host "5. Checking web.config for Aspir reference..." -ForegroundColor Yellow
$webConfigPath = "D:\Student Portal OABC CHMT Jan 2027\NIELIT_WEB\web.config"
if (Test-Path $webConfigPath) {
	$webConfig = [xml](Get-Content $webConfigPath)
	$aspirRef = $webConfig.SelectNodes("//add[@assembly='*Aspir*']") | Select-Object -First 1
	if ($aspirRef) {
		Write-Host "   Found in web.config: YES" -ForegroundColor Yellow
		Write-Host "   Assembly binding: $($aspirRef.assembly)"
	} else {
		Write-Host "   Found in web.config: NO" -ForegroundColor Green
	}
}
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "NEXT STEPS:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "If WDAC/AppControl is ENABLED:"
Write-Host "  1. Contact your IT department with this error:"
Write-Host "     'HRESULT 0x800711C7 - Aspir.dll blocked by AppControl policy'"
Write-Host "  2. Ask them to allow-list: D:\Student Portal OABC CHMT Jan 2027\NIELIT_WEB\Bin\Aspir.dll"
Write-Host ""
Write-Host "If signature status is NOT Valid:"
Write-Host "  The DLL may be corrupted. Contact your IT team for a fresh copy."
Write-Host ""
