@echo off
"%~dp0ashikuOS.exe" --quit
timeout /t 2 /nobreak >nul
"%~dp0ashikuOS.exe" --restore
