@echo off
rem Makes a new version ready for everybody: checks, builds, packs, signs, and writes latest.txt, which the Update button looks at.
rem It reaches the others with: git add -A, git commit, git push
cd /d "%~dp0"
set KEY=powershell -NoProfile -ExecutionPolicy Bypass -File tools\khoa.ps1
rem first, so that a missing key does not leave a new exe with an old latest.txt
%KEY% thu || exit /b 1
call "%~dp0build.cmd" test || exit /b 1
%KEY% ky || exit /b 1
type latest.txt
