$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

$speechDll = Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Speech' -Recurse -Filter 'System.Speech.dll' |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName

$srcFiles = Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object { $_.FullName }
$lessonsFile = Join-Path $root 'data\grammar_lessons.json'
$wordsFile = Join-Path $root 'data\words.tsv'
$outExe = Join-Path $root 'MoyuGrammarLab.exe'

$refs = @(
    (Join-Path $fx 'System.dll'),
    (Join-Path $fx 'System.Core.dll'),
    (Join-Path $fx 'System.Drawing.dll'),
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
    "/resource:$lessonsFile,grammar_lessons.json",
    "/resource:$wordsFile,words.tsv"
)
foreach ($r in $refs) { $argList += "/reference:$r" }
$argList += $srcFiles

Write-Host "正在编译 MoyuGrammarLab.exe ..."
& $csc @argList
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Host ("编译成功: {0} ({1:N1} KB)" -f $outExe, ($info.Length / 1024))
