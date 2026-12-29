# 桌面摸鱼英语双件套（MoyuWordBar + MoyuGrammarLab）

两个零依赖、纯离线、免安装、无广告的 Windows 桌面英语学习小工具（`.NET Framework 4.x` + `WPF` 原生编译，无需额外安装运行库），通过同级本地数据文件自动联动。

## 📸 界面预览

### 桌面摸鱼单词条（`MoyuWordBar`）
![桌面摸鱼单词条悬停释义预览](screenshots/wordbar-hover.png)

### 零基础语法与拼写实验室（`MoyuGrammarLab`）
![学习总览与 4 阶段 12 课路线图](screenshots/grammarlab-home.jpg)

![L01 英语语序核心公式与中英对比](screenshots/grammarlab-lesson.jpg)

## ✨ 包含工具

### 1. 桌面摸鱼单词条（`MoyuWordBar`）
- 约 30px 高窄条，贴合任务栏或屏幕顶部，支持自由拖动与深浅配色
- 鼠标悬停查看释义与例句，老板键 **`Ctrl+Alt+Q`** 一键隐藏，系统托盘常驻
- 内置 439 条分级词库（`words.tsv`：生活词 / 实用词 / 高频短语），含音标、音节、简短例句与中文释义
- 间隔复习调度（已认识按 1/3/7/14/30 天复习，不认识约隔 3 个词再出现）
- 支持本地语音朗读（默认静音）、导入 TXT/CSV/TSV 自定义词库与导出 CSV 进度

### 2. 零基础语法与拼写实验室（`MoyuGrammarLab`）
- 4 个阶段、12 节语法课、72 道练习题（`grammar_lessons.json`），含中文讲解、易错对比与句子拼图
- 支持看中文默写、跟打与听音拼写，逐字母提示正误，记录速度、正确率与错词
- 深浅两套主题

### 🔗 双件套联动
保持解压后的 `MoyuWordBar/` 与 `MoyuGrammarLab/` 在同一上级目录下即可自动联动：
- 在单词条标为「不认识」的词，会自动进入拼写实验室的「错词/不认识专练」；
- 拼写测试完成后，可把结果同步回桌面单词条。

## ⬇️ 直接下载使用（Windows 10 / 11）

前往右侧 **[Releases](https://github.com/KIseki-web/moyu-english-tools/releases/latest)** 下载 `MoyuEnglishSuite-v1.0.0-win.zip`，**完整解压**后分别双击 `MoyuWordBar\MoyuWordBar.exe` 与 `MoyuGrammarLab\MoyuGrammarLab.exe` 即可使用。

> **关于 Windows 安全提示与校验**：本工具为个人开源小软件，未购买商业代码签名证书。若首次双击出现 SmartScreen 提示，可先自行审阅本仓库源码、用 `build.ps1` 本地编译，或核对以下 `SHA256` 校验值：
> - `MoyuEnglishSuite-v1.0.0-win.zip`: `8BC181BEE4349CC25B3456C921980D2312E73C6D962AE7EDBA80E4A5369C0C34`
> - `MoyuWordBar.exe`: `96723B0E13A3536B967957E9295E16AEDDBF41FF0BBAEB87215EB37AEC8CA4C9`
> - `MoyuGrammarLab.exe`: `24C674ABB449B2FFF5136BA672AEC39D788B86662DB83B9527241F61F546DE15`

## 🛠️ 从源码编译（无需 Visual Studio）

仓库内使用 Windows 自带 `.NET Framework 4.0` 的 `csc.exe` 直接编译，在 PowerShell 中执行：

```powershell
# 编译桌面单词条
.\MoyuWordBar\build.ps1

# 编译语法与拼写实验室
.\MoyuGrammarLab\build.ps1

# 生成纯净发布压缩包（不含个人学习记录）
.\make_release.ps1
```

## 🔒 隐私说明

- 所有学习进度仅保存在本地 `data\` 目录（如 `progress.json`、`settings.json`、`studio_data.json`），软件不含联网、遥测或广告代码。
- 本仓库已通过 `.gitignore` 排除所有个人学习记录与编译产物。

## 🔎 补充说明

仓库内单词与语法课程内容为自整理/AI 辅助生成，如发现释义、音标或题目瑕疵欢迎提 Issue 指正。如果你还想看看其他优秀开源背词工具，也可以参考：
- [ToastFish](https://github.com/Uahh/ToastFish)
- [WordMem](https://github.com/ZengChin/WordMem)
- [moyu-beici-lite](https://github.com/haremank/moyu-beici-lite)
