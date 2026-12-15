@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /optimize+ /platform:x64 /target:winexe /out:..\LumaDesk.exe /resource:Studio.html,ui /resource:Core.cjs,core /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll Desk.cs Bridge.cs CoreFrame.cs Direct.cs ReportIO.cs DisplayMode.cs Runtime.cs Aura.cs AuraScene.cs SceneControl.cs || exit /b 1
for %%A in (64 86) do "%CSC%" /nologo /target:winexe /platform:x%%A /r:System.ServiceProcess.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:..\AuraCheck_x%%A.exe AuraCheck.cs || exit /b 1
echo Build OK

