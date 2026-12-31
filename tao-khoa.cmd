@echo off
rem Once, on the computer of the maker: makes the key that signs updates. Never replaces one that is there.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File tools\khoa.ps1 tao
pause
