@echo off
rem Omotac za run-tests.ps1 koji radi i kada je izvrsavanje PowerShell skripti zabranjeno.
rem Primer: .\run-tests.cmd -Category Unit
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run-tests.ps1" %*
exit /b %ERRORLEVEL%
