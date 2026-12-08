@echo off
setlocal
cd /d "%~dp0"
set "ARTIFACTS_DIR=%LOCALAPPDATA%\UrsDBEngine\build"

call :find_dotnet10
if not errorlevel 1 goto start_engine

echo .NET 10 SDK was not found. Checking for winget...
where winget >nul 2>nul
if errorlevel 1 goto winget_missing

echo Installing the Microsoft .NET 10 SDK with winget.
winget install --id Microsoft.DotNet.SDK.10 --exact --accept-package-agreements --accept-source-agreements
if errorlevel 1 goto install_failed

call :find_dotnet10
if errorlevel 1 goto sdk_missing

:start_engine
echo Checking the .NET MAUI Windows workload...
"%DOTNET_EXE%" workload list | findstr /b /c:"maui-windows" >nul
if not errorlevel 1 goto restore_app

echo Installing the .NET MAUI Windows workload. This may take a few minutes on first launch.
"%DOTNET_EXE%" workload install maui-windows
if errorlevel 1 goto maui_install_failed

:restore_app
echo Restoring UrsDBEngine packages...
"%DOTNET_EXE%" restore "%~dp0src\UrsDBEngine.App\UrsDBEngine.App.csproj" --artifacts-path "%ARTIFACTS_DIR%"
if errorlevel 1 goto restore_failed

echo Opening the repository in VS Code if it is available...
where code >nul 2>nul
if not errorlevel 1 goto open_vscode_command
if exist "%LOCALAPPDATA%\Programs\Microsoft VS Code\Code.exe" goto open_vscode_user
if exist "%ProgramFiles%\Microsoft VS Code\Code.exe" goto open_vscode_machine
if exist "%ProgramFiles(x86)%\Microsoft VS Code\Code.exe" goto open_vscode_x86
echo VS Code was not found. The Workbench will still start; install VS Code and open this folder to use Copilot.
goto start_workbench

:open_vscode_command
start "" code --reuse-window "%~dp0"
goto start_workbench

:open_vscode_user
start "" "%LOCALAPPDATA%\Programs\Microsoft VS Code\Code.exe" --reuse-window "%~dp0"
goto start_workbench

:open_vscode_machine
start "" "%ProgramFiles%\Microsoft VS Code\Code.exe" --reuse-window "%~dp0"
goto start_workbench

:open_vscode_x86
start "" "%ProgramFiles(x86)%\Microsoft VS Code\Code.exe" --reuse-window "%~dp0"

:start_workbench
echo Starting the UrsDBEngine SQL Workbench...
"%DOTNET_EXE%" run --no-restore --project "%~dp0src\UrsDBEngine.App\UrsDBEngine.App.csproj" --artifacts-path "%ARTIFACTS_DIR%"
set "APP_EXIT_CODE=%ERRORLEVEL%"
echo.
pause
exit /b %APP_EXIT_CODE%

:find_dotnet10
set "DOTNET_EXE="
for /f "delims=" %%D in ('where dotnet 2^>nul') do if not defined DOTNET_EXE set "DOTNET_EXE=%%D"
if not defined DOTNET_EXE if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET_EXE=%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET_EXE exit /b 1
"%DOTNET_EXE%" --list-sdks | findstr /b /c:"10." >nul
exit /b %ERRORLEVEL%

:winget_missing
echo winget is unavailable. Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0 and run this file again.
goto failed

:install_failed
echo The .NET 10 SDK installation did not complete. Review the winget message above and try again.
goto failed

:sdk_missing
echo The .NET 10 SDK was not detected after installation. Restart Windows or install it manually, then run this file again.
goto failed

:maui_install_failed
echo The .NET MAUI Windows workload could not be installed. Review the message above and try again.
goto failed

:restore_failed
echo Package restore failed. Check your internet connection and NuGet access, then run this file again.
goto failed

:failed
echo.
pause
exit /b 1
