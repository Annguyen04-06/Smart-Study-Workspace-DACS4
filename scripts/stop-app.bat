@echo off
REM ===============================================================================
REM  SMART STUDY WORKSPACE - DUNG DICH VU DEV (CONG 5000 & 8000)
REM ===============================================================================
chcp 65001 >nul
title Dung Smart Study Dev
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
    "$ports = @(5000, 5500, 8000);" ^
    "foreach ($p in $ports) { Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess -Unique | ForEach-Object { if ($_ -gt 4) { taskkill /PID $_ /T /F *> $null; Write-Host \"[STOP] Da dung cong $p (PID $_)\" } } };" ^
    "Write-Host '[OK] Da dung sach cong 5000, 5500, 8000.' -ForegroundColor Green"
pause
exit /b 0
