$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework csc.exe: $csc"
}

$speechDll = Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Speech' -Recurse -Filter 'System.Speech.dll' |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $speechDll) {
    throw "未找到 System.Speech.dll"
}

$srcFiles = Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object { $_.FullName }
$wordsFile = Join-Path $root 'data\words.tsv'
$outExe = Join-Path $root 'MoyuWordBar.exe'

$refs = @(
    (Join-Path $fx 'System.dll'),
    (Join-Path $fx 'System.Core.dll'),
    (Join-Path $fx 'System.Drawing.dll'),
    (Join-Path $fx 'System.Windows.Forms.dll'),
    (Join-Path $fx 'System.Web.Extensions.dll'),
    (Join-Path $fx 'System.Xaml.dll'),
    (Join-Path $fx 'WPF\PresentationCore.dll'),
    (Join-Path $fx 'WPF\PresentationFramework.dll'),
    (Join-Path $fx 'WPF\WindowsBase.dll'),
    $speechDll
)

$argList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    '/utf8output',
    "/out:$outExe",
    "/resource:$wordsFile,words.tsv"
)

foreach ($r in $refs) {
    $argList += "/reference:$r"
}
$argList += $srcFiles

Write-Host "正在编译 MoyuWordBar.exe ..."
& $csc @argList
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

Write-Host "编译成功: $outExe"
$info = Get-Item $outExe
Write-Host ("文件大小: {0:N1} KB" -f ($info.Length / 1024))
