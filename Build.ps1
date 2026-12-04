param([string]$OutputPath = (Join-Path $PSScriptRoot 'Teacher PowerToys.exe'))

$ErrorActionPreference = 'Stop'

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$wpf = Join-Path $framework 'WPF'
$sources = Join-Path $PSScriptRoot 'src'
$options = @(
    '/nologo', '/target:winexe', '/optimize+', '/codepage:65001',
    "/out:$OutputPath",
    "/win32manifest:$(Join-Path $sources 'app.manifest')",
    "/reference:$(Join-Path $wpf 'WindowsBase.dll')",
    "/reference:$(Join-Path $wpf 'PresentationCore.dll')",
    "/reference:$(Join-Path $wpf 'PresentationFramework.dll')",
    "/reference:$(Join-Path $framework 'System.Xaml.dll')",
    "/reference:$(Join-Path $framework 'System.Runtime.Serialization.dll')",
    "/reference:$(Join-Path $framework 'System.Windows.Forms.dll')",
    "/reference:$(Join-Path $framework 'System.Drawing.dll')",
    "/reference:$(Join-Path $framework 'System.Net.Http.dll')",
    "/reference:$(Join-Path $framework 'System.Xml.Linq.dll')",
    "/resource:$(Join-Path $sources 'Theme.xaml'),TeacherPowerToys.Theme.xaml",
    "/resource:$(Join-Path $sources 'ocean-class-robot.png'),TeacherPowerToys.Hero.png",
    "/resource:$(Join-Path $sources 'banner-groups.png'),TeacherPowerToys.GroupsBanner.png"
)
foreach ($theme in 'electronics', 'modeling', 'drones', 'kits') {
    $options += "/resource:$(Join-Path $sources ('banner-' + $theme + '.png')),TeacherPowerToys.Hero.$theme.png"
}
$icon = Join-Path $sources 'teacher-powertoys.ico'
if (Test-Path -LiteralPath $icon) {
    $options += "/win32icon:$icon"
}

& (Join-Path $framework 'csc.exe') @options (Get-ChildItem -LiteralPath $sources -Filter '*.cs').FullName
if ($LASTEXITCODE -ne 0) { throw "Compiler exit code $LASTEXITCODE" }
Get-Item -LiteralPath $OutputPath
