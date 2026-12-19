$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
Set-Location $PSScriptRoot
& "$fx\csc.exe" /nologo /target:winexe /win32icon:PointX.ico /resource:PointX.ico,PointX.ico /optimize+ /codepage:65001 /out:PointX-0.8.10.exe /resource:Main.xaml,Main.xaml /reference:"$fx\WPF\PresentationFramework.dll" /reference:"$fx\WPF\PresentationCore.dll" /reference:"$fx\WPF\WindowsBase.dll" /reference:System.Xaml.dll /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll PointX.cs Studio.cs Preferences.cs Extras.cs Reliability.cs Notices.cs Tray.cs Profiles.cs Layout.cs Locale.cs
exit $LASTEXITCODE










