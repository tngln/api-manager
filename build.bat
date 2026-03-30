@echo off
setlocal

set "ROOT=%~dp0"
set "MSBUILD_EXE=C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe"

if not exist "%MSBUILD_EXE%" (
  echo MSBuild not found:
  echo %MSBUILD_EXE%
  exit /b 1
)

pushd "%ROOT%"
"%MSBUILD_EXE%" "api-manager.sln" /restore /t:Rebuild /p:Configuration=Release
set "EXIT_CODE=%ERRORLEVEL%"
popd

if not "%EXIT_CODE%"=="0" (
  exit /b %EXIT_CODE%
)

echo.
echo Build succeeded.
echo Output: %ROOT%APIMgr\bin\Release\net48\APIMgr.exe
exit /b 0
