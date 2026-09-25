@echo off
chcp 65001 >nul
title Confere

rem Se o Confere ja estiver rodando, so abre o navegador.
powershell -NoProfile -Command "try { Invoke-WebRequest http://localhost:5220/health -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }"
if %errorlevel%==0 (
  start "" http://localhost:5220
  exit /b
)

cd /d "%~dp0src\Confere.Api"
echo.
echo   Confere - iniciando o servidor...
echo   O navegador abre sozinho quando estiver pronto.
echo   Para encerrar, feche esta janela.
echo.
dotnet run --no-launch-profile -- --urls http://localhost:5220 --AbrirNavegador=true
if errorlevel 1 pause
