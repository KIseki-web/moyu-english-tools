$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$releaseRoot = Join-Path $root 'Release'
$pkgName = '零基础英语双件套_纯净版'
$stageDir = Join-Path $releaseRoot $pkgName
$zipPath = Join-Path $releaseRoot ($pkgName + '.zip')

if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

$wbOut = Join-Path $stageDir 'MoyuWordBar'
$wbDataOut = Join-Path $wbOut 'data'
$glOut = Join-Path $stageDir 'MoyuGrammarLab'
$glDataOut = Join-Path $glOut 'data'

New-Item -ItemType Directory -Path $wbDataOut -Force | Out-Null
New-Item -ItemType Directory -Path $glDataOut -Force | Out-Null

# Copy ONLY clean public files (NO progress.json, settings.json, studio_data.json, custom_words.tsv, error.log, src, build.ps1)
Copy-Item (Join-Path $root 'MoyuWordBar\MoyuWordBar.exe') (Join-Path $wbOut 'MoyuWordBar.exe') -Force
Copy-Item (Join-Path $root 'MoyuWordBar\使用说明.txt') (Join-Path $wbOut '使用说明.txt') -Force
Copy-Item (Join-Path $root 'MoyuWordBar\data\words.tsv') (Join-Path $wbDataOut 'words.tsv') -Force
Copy-Item (Join-Path $root 'MoyuWordBar\data\自定义词库示例.txt') (Join-Path $wbDataOut '自定义词库示例.txt') -Force

Copy-Item (Join-Path $root 'MoyuGrammarLab\MoyuGrammarLab.exe') (Join-Path $glOut 'MoyuGrammarLab.exe') -Force
Copy-Item (Join-Path $root 'MoyuGrammarLab\使用说明.txt') (Join-Path $glOut '使用说明.txt') -Force
Copy-Item (Join-Path $root 'MoyuGrammarLab\data\grammar_lessons.json') (Join-Path $glDataOut 'grammar_lessons.json') -Force
Copy-Item (Join-Path $root 'MoyuGrammarLab\data\words.tsv') (Join-Path $glDataOut 'words.tsv') -Force

$startGuide = @"
零基础英语双件套（纯净版）· 新手启动说明
========================================

【包含内容】
1. MoyuWordBar\MoyuWordBar.exe       —— 桌面摸鱼单词条（贴合任务栏、老板键 Ctrl+Alt+Q、离线发音）
2. MoyuGrammarLab\MoyuGrammarLab.exe —— 零基础语法与拼写实验室（12节语法课 + 72道闯关题 + 打字背词测试）

【使用步骤】
1. 将本压缩包【完整解压】到任意文件夹（不要直接在压缩包里双击运行）。
2. 不要修改 MoyuWordBar 和 MoyuGrammarLab 的文件夹名字，保持它们在同一上级目录下，两个软件就会自动联动：
   - 在单词条标记「不认识」的词，会自动进入打字测试的「错词/不认识专练」；
   - 打字测试完成后，可一键把结果同步回桌面单词条。
3. 分别双击里面的 .exe 即可直接运行（免安装、无需联网、无广告、数据全存本地）。

【常见问题（FAQ）】
Q1：支持什么系统？
答：Windows 10 / Windows 11（64 位）。暂不支持 macOS 或手机端。

Q2：首次双击弹出蓝色提示「Windows 已保护你的电脑」怎么办？
答：这是未购买商业数字签名证书的小工具常见提示。点击弹窗里的「更多信息」，再点击「仍要运行」即可。程序纯本地离线运行，不含联网和广告。

Q3：启动后找不到「桌面摸鱼单词条」？
答：它默认贴合在屏幕右下角任务栏上方，系统托盘（时间旁 ^ 展开）会有一个「W」图标，左键点击或按 Ctrl+Alt+Q 即可切换显隐。

Q4：如何备份或迁移自己的学习进度？
答：使用后各自 data\ 文件夹会自动生成记录文件（progress.json / settings.json / studio_data.json）。换电脑时把它们一起拷到新电脑对应 data\ 目录即可。

Q5：打字测试时弹出中文拼音怎么办？
答：打字框已默认尝试关闭中文输入法；若个别输入法未自动切换，按一下 Shift 切到英文即可。
"@

$utf8Bom = New-Object System.Text.UTF8Encoding($true)
[System.IO.File]::WriteAllText((Join-Path $stageDir '新手启动说明.txt'), $startGuide, $utf8Bom)

Compress-Archive -Path $stageDir -DestinationPath $zipPath -CompressionLevel Optimal -Force

Write-Host "打包完成: $zipPath"
$zi = Get-Item $zipPath
Write-Host ("压缩包大小: {0:N1} KB" -f ($zi.Length / 1024))
Write-Host "--- 压缩包内容清单 ---"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    foreach ($e in $z.Entries) {
        Write-Host ("  {0}  ({1} B)" -f $e.FullName, $e.Length)
    }
} finally {
    $z.Dispose()
}
