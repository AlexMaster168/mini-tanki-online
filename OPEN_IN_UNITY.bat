@echo off
chcp 65001 >nul
title Mini Tanki - open in Unity Editor
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Editor
if errorlevel 1 pause
