Push-Location $PSScriptRoot
try {
$fw="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wm=(Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\*\Windows.winmd" | Where-Object Length -gt 1000000 | Sort-Object FullName -Descending | Select-Object -First 1).FullName
$dll=(Get-ChildItem C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Speech -Filter System.Speech.dll -Recurse)[0].FullName
& "$fw\csc.exe" /nologo /target:winexe /out:轻读.exe /win32icon:QingDu.ico /win32manifest:fluent.manifest /resource:Fluent.xaml,Fluent.xaml /r:$fw\System.Runtime.dll /r:$fw\System.Runtime.WindowsRuntime.dll /r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll /r:$wm /r:System.Security.dll /r:$dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /r:$fw\WPF\WindowsBase.dll /r:$fw\WPF\PresentationCore.dll /r:$fw\WPF\PresentationFramework.dll FluentReader.cs PreviewTest.cs Integration.cs Continuous.cs
} finally {Pop-Location}
