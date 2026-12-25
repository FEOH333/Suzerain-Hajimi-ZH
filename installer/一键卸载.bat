@echo off
chcp 65001 >nul 2>&1
title 宗主国 4.00(Build 220/db91) 哈基米汉化整合包 V6.2 - 分项卸载与还原
setlocal DisableDelayedExpansion
set "SCRIPT_DIR=%~dp0"
if "%SCRIPT_DIR:~-1%"=="\" set "SCRIPT_DIR=%SCRIPT_DIR:~0,-1%"
set "PS_SCRIPT=%SCRIPT_DIR%\安装器核心组件_请勿手动复制\v62_installer.ps1"
if not exist "%PS_SCRIPT%" goto :missing_script
set "PS_EXE=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS_EXE%" set "PS_EXE=powershell.exe"
set "TARGET_ARG=%~1"
if defined TARGET_ARG goto :run_with_target
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -STA -File "%PS_SCRIPT%" -Action uninstall -SourceRoot "%SCRIPT_DIR%"
goto :done
:run_with_target
if "%TARGET_ARG:~-1%"=="\" set "TARGET_ARG=%TARGET_ARG:~0,-1%"
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -STA -File "%PS_SCRIPT%" -Action uninstall -SourceRoot "%SCRIPT_DIR%" -TargetDir "%TARGET_ARG%"
goto :done
:missing_script
echo.
echo [错误] 找不到脚本：安装器核心组件_请勿手动复制\v62_installer.ps1
echo 请先将压缩包完整解压到文件夹中，切勿在压缩软件内直接双击运行！
echo.
pause
exit /b 1
:done
set "EXIT_CODE=%ERRORLEVEL%"
echo.
pause
exit /b %EXIT_CODE%
