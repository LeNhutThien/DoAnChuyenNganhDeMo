$adbOutput = adb devices
$deviceIds = @()

foreach ($line in $adbOutput) {
    if ($line -match '^([^\s]+)\s+device$') {
        $deviceIds += $Matches[1]
    }
}

if ($deviceIds.Count -eq 0) {
    Write-Host "Khong tim thay thiet bi Android nao o trang thai 'device'." -ForegroundColor Yellow
    Write-Host "Hay bat USB Debugging va chap nhan ket noi ADB tren dien thoai."
    exit 1
}

foreach ($id in $deviceIds) {
    Write-Host "Dang map cong tcp:62293 cho thiet bi: $id" -ForegroundColor Cyan
    adb -s $id reverse tcp:62293 tcp:62293
    Write-Host "Danh sach reverse cua ${id}:"
    adb -s $id reverse --list
}
