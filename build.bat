@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo Khong tim thay csc.exe tai %CSC%
    exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /win32icon:app.ico /out:RobloxTurboFix.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Web.Extensions.dll Program.cs NativeInterop.cs BackupManager.cs RobloxEngineOptimizer.cs MemoryAndProcessOptimizer.cs WindowsAndNetworkOptimizer.cs ThemeControls.cs MainForm.cs MainForm.Pages.cs
if %ERRORLEVEL% NEQ 0 (
    echo BIEN DICH THAT BAI!
    exit /b %ERRORLEVEL%
)
echo Bien dich thanh cong: RobloxTurboFix.exe
endlocal
