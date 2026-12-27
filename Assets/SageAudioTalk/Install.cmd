@echo off
setlocal
cd /d "%~dp0"
if not exist "Assets\Scripts\TalkMenu.cs" cd ..
if not exist "Assets\Scripts\TalkMenu.cs" goto location
if not exist ".git" goto location
set "base="
set "legacy="
set "choice="
if not exist "Assets\Scripts\SageAudio.cs" set base="%~dp0audio.patch"
if exist "Assets\Scripts\DeskFoley.cs" (
    if defined base set legacy="%~dp0legacy.patch"
    set choice="%~dp0choice.patch"
)
git branch --show-current || goto failed
git apply --ignore-space-change --check %base% %legacy% %choice% "%~dp0talk.patch" || goto failed
git apply --ignore-space-change %base% %legacy% %choice% "%~dp0talk.patch" || goto failed
echo SageAudioTalk installed. Open Unity. No commit or push was made.
pause
exit /b 0
:location
echo Place SageAudioTalk next to Assets and run Install.cmd again.
pause
exit /b 1
:failed
echo Check Git, branch and patch conflicts above. Do not force apply.
pause
exit /b 1
