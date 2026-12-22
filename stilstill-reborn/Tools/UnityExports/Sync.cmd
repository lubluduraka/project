@echo off
setlocal
set "source=%~1"
if not defined source set "source=G:\Episode2\_UnityExport"
python -I -X utf8 "%~dp0sync.py" "%source%" %2
set "result=%errorlevel%"
if "%~1"=="" pause
exit /b %result%
