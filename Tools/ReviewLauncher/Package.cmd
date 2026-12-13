@echo off
cd /d "%~dp0"
python -X utf8 preview.py --zip
if errorlevel 1 (pause & exit /b 1)
if not "%~1"=="--quiet" pause
