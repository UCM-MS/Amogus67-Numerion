@echo off
cd /d "%~dp0"
where node >nul 2>&1
if errorlevel 1 (
 echo Najprv nainstaluj Node.js 24 alebo novsi z https://nodejs.org/en/download
 pause
 exit /b 1
)
node "lan/start.mjs"
if errorlevel 1 pause
