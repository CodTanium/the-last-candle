@echo off
title Make a new TheLastCandle.exe
"%ProgramFiles%\Git\bin\bash.exe" "%~dp0make-exe.sh" %*
pause
