@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist YesterdayMe.zip.001 goto fail
if not exist YesterdayMe.zip.002 goto fail
if exist YesterdayMe.zip goto fail
copy /b YesterdayMe.zip.001+YesterdayMe.zip.002 YesterdayMe.zip >nul || goto fail
certutil -hashfile YesterdayMe.zip SHA256 | findstr /i B188DD1A0CDD404CFB937C2E014EF2D8A47F2E6F5DCB97E5ACA54883853A333B >nul || goto fail
echo Verified. Extract YesterdayMe.zip, then launch YesterdayMe.exe.
exit /b 0
:fail
echo Check both parts and available disk space. Move any existing YesterdayMe.zip before retrying.
pause
exit /b 1
