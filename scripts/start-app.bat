@echo off
REM ===============================================================================
REM  SMART STUDY WORKSPACE - CHAY DEV THU CONG (KHONG CHAY NEN / KHONG AUTOSTART)
REM  Mo 2 cua so terminal truc quan cho AI Service (:8000) va Backend+Web (:5000).
REM  Dong 2 cua so hoac chay stop-app.bat la tat sach 100%, khong luu gi duoi nen.
REM ===============================================================================
chcp 65001 >nul
setlocal
title Smart Study Workspace - Dev Launcher

set "PROJECT_ROOT=%~dp0.."

echo [*] Dang mo AI Microservice (port 8000)...
if exist "%PROJECT_ROOT%\ai-service\.venv\Scripts\python.exe" (
    start "SmartStudy AI (:8000)" cmd /k "cd /d "%PROJECT_ROOT%\ai-service" && .venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 8000"
) else (
    start "SmartStudy AI (:8000)" cmd /k "cd /d "%PROJECT_ROOT%\ai-service" && python -m uvicorn app.main:app --host 127.0.0.1 --port 8000"
)

echo [*] Dang mo Backend Core + Frontend All-in-One (port 5000)...
start "SmartStudy Backend (:5000)" cmd /k "cd /d "%PROJECT_ROOT%\backend-core\src\SmartStudy.API" && dotnet run --urls http://localhost:5000"

timeout /t 4 /nobreak >nul
start "" http://localhost:5000
echo [OK] Da mo 2 cua so Dev. Khi khong dung nua chi can dong 2 cua so do la tat han.
exit /b 0
