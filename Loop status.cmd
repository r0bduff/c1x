@echo off
rem Opens the build loop's status page. Closing this window turns off the page, not the loop.
title Loop status page
"%ProgramFiles%\Git\bin\bash.exe" -lc "exec node \"$0\" --open" "%~dp0.claude\scripts\loop-page.mjs"
if errorlevel 1 pause
