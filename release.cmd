@echo off
rem Makes a new version ready for everybody: checks, builds, packs, and writes latest.txt, which the Update button looks at.
rem It reaches the others with: git add -A, git commit, git push
cd /d "%~dp0"
call "%~dp0build.cmd" test || exit /b 1
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; Compress-Archive -Force MeoCung.exe MeoCung.zip; [IO.File]::WriteAllText((Join-Path $pwd 'latest.txt'), (Get-FileHash MeoCung.exe -Algorithm SHA256).Hash + [char]10)" || exit /b 1
type latest.txt
