@echo off
rem Series Organizer - developer menu (Windows).
rem Linux / macOS counterpart: menu.sh

setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo The .NET SDK was not found. Install the .NET 10 SDK ^(see global.json^).
    exit /b 1
)

set "APP=SeriesOrganizer.App"

:menu
echo.
echo ==============================
echo  Series Organizer
echo ==============================
echo  1) Build   - Debug
echo  2) Build   - Release
echo  3) Run     - Debug
echo  4) Run     - Release
echo  5) Test    - Release
echo  0) Quit
echo.
set "choice="
set /p "choice=Choose an option: "

if "%choice%"=="1" ( call :step dotnet build SeriesOrganizer.sln -c Debug & goto menu )
if "%choice%"=="2" ( call :step dotnet build SeriesOrganizer.sln -c Release & goto menu )
if "%choice%"=="3" ( call :step dotnet run --project %APP% -c Debug & goto menu )
if "%choice%"=="4" ( call :step dotnet run --project %APP% -c Release & goto menu )
if "%choice%"=="5" ( call :step dotnet test -c Release & goto menu )
if "%choice%"=="0" exit /b 0
if /i "%choice%"=="q" exit /b 0
echo Invalid choice: %choice%
goto menu

:step
echo.
echo ^>^>^> %*
%*
set "code=%errorlevel%"
echo.
if not "%code%"=="0" goto step_failed
echo Done.
exit /b 0

:step_failed
echo FAILED ^(exit code %code%^).
exit /b 0
