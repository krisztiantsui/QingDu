Push-Location $PSScriptRoot
try {
$fw="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$dll=(Get-ChildItem C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Speech -Filter System.Speech.dll -Recurse)[0].FullName
& "$fw\csc.exe" /nologo /target:winexe /out:轻读Fluent.exe /win32icon:QingDu.ico /win32manifest:fluent.manifest /resource:Fluent.xaml,Fluent.xaml /r:System.Security.dll /r:$dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /r:$fw\WPF\WindowsBase.dll /r:$fw\WPF\PresentationCore.dll /r:$fw\WPF\PresentationFramework.dll FluentReader.cs PreviewTest.cs
} finally {Pop-Location}
