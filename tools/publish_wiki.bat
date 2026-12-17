@echo off
setlocal
rem Publishes docs\wiki to the wiki on GitHub (Help, User Guide opens it).
rem docs\wiki is the master copy: the wiki ends up the same as it, pages
rem removed or renamed here included. Shows the changes and asks first.

set "WIKI=https://github.com/asheimo/Transcode-Tools.wiki.git"
set "SOURCE=%~dp0..\docs\wiki"
set "WORK=%TEMP%\transcode_tools_wiki"

if not exist "%SOURCE%\Home.md" (
    echo The guide was not found: %SOURCE%
    goto :failed
)
if exist "%WORK%" rmdir /s /q "%WORK%"

echo Getting the wiki...
git clone --quiet --depth 1 "%WIKI%" "%WORK%" || goto :failed

rem Robocopy's exit codes up to 7 mean it worked.
echo Copying the pages...
robocopy "%SOURCE%" "%WORK%" /mir /xd .git /njh /njs /ndl /nc /ns /nfl >nul
if errorlevel 8 goto :failed

git -C "%WORK%" add --all || goto :failed
git -C "%WORK%" diff --cached --quiet && (
    echo The wiki already matches. Nothing to publish.
    goto :done
)
echo.
echo These pages will change:
git -C "%WORK%" --no-pager diff --cached --stat
echo.
choice /m "Publish them"
if errorlevel 2 (
    echo Nothing was published.
    goto :done
)
git -C "%WORK%" commit --quiet -m "Update the user guide" || goto :failed
git -C "%WORK%" push --quiet || goto :failed
echo Published: https://github.com/asheimo/Transcode-Tools/wiki

:done
rmdir /s /q "%WORK%"
pause
exit /b 0

:failed
echo.
echo The wiki was not published.
pause
exit /b 1
