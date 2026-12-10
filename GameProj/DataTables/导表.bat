@echo off
rem ============================================================
rem  Export tables -- double-click this file.
rem  Same as running, from the repo root:   python Tools\export-tables.py
rem
rem  It reads  GameProj\DataTables\*.xlsx
rem      and writes  Assets\Resources\Data\*.json  +  Assets\Scripts\Data\Generated\*.cs
rem
rem  Set NOPAUSE=1 first if you do not want the final "press any key".
rem
rem  NOTE: keep this file ASCII-only. cmd parses .bat with the console
rem  code page, so non-ASCII characters here break the script.
rem ============================================================
setlocal
chcp 65001 >nul

rem repo root = two levels up from this file (GameProj\DataTables\ -> repo root)
cd /d "%~dp0..\.."
if not exist "Tools\export-tables.py" (
  echo [X] Tools\export-tables.py not found.
  echo     Put this bat back under GameProj\DataTables\ and double-click it again.
  if not defined NOPAUSE pause
  exit /b 1
)

where python >nul 2>nul
if errorlevel 1 (
  echo [X] python is not in PATH. Install Python 3, or run:  py -3 Tools\export-tables.py
  if not defined NOPAUSE pause
  exit /b 1
)

rem so that the python script can print UTF-8 (it prints Chinese messages)
set PYTHONIOENCODING=utf-8

echo ===== exporting tables =====
python "Tools\export-tables.py"
set RC=%ERRORLEVEL%
echo.
if "%RC%"=="0" (
  echo [OK] JSON  --^> GameProj\Assets\Resources\Data\
  echo [OK] C#    --^> GameProj\Assets\Scripts\Data\Generated\
  echo      Next: open the project and press Play.
) else (
  echo [X] export FAILED ^(exit %RC%^) -- read the message above.
)
if not defined NOPAUSE pause
exit /b %RC%
