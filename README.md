# 下班倒计时（Offwork Countdown）

一个 Windows 原生桌面悬浮小工具：实时倒计时到下班、把月薪折算成每秒收入、统计今日已赚，并附带午休扣除、时间提醒、深浅色主题和节假日倒计时。

零依赖，只用 Windows 自带的 .NET Framework 编译，运行时不带任何控制台窗口。

## 功能

- **下班倒计时**：无边框置顶小窗，显示距离下班还剩 `HH:MM:SS`，支持拖动和位置记忆。
- **加班计时**：下班时间一到，倒计时切换成 `加班 HH:MM:SS` 正计时，今日已赚停止累计并封顶在当天满额。
- **午休扣除**：12:00–13:30 不计入倒计时，也不计薪，倒计时在午休期间暂停。
- **薪资可视化**：输入月薪后按 `月薪 ÷ (工作日数 × 每日有效工作秒数)` 折算每秒收入，每秒从上往下滑出一条 `+n 元` 并淡出；底部显示今日累计已赚。
- **时间提醒**：11:50 提示「午饭时间到！」，17:50 提示「准备下班啦！」。
- **久坐提醒**：工作时段每连续坐满 50 分钟（午休不计），提示「起来走两步」，持续一分钟并响一声系统提示音。
- **星期与鼓励**：显示今天星期几、距周末还有几个工作日，并按星期切换一句鼓励语。
- **节假日倒计时**：显示距下一个法定节假日还有几天。
- **深色 / 浅色主题**：标题栏的半月/太阳图标切换，选择会保存。

## 编译

不需要 Visual Studio，用系统自带的 C# 编译器即可：

```powershell
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
& $csc /nologo /target:winexe /out:OffworkCountdown.exe `
    /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    /codepage:65001 OffworkCountdown.cs
```

`/target:winexe` 是关键，它保证运行时不会弹出控制台窗口。

## 使用

双击 `OffworkCountdown.exe`。点标题栏的齿轮进入设置，填写：

- 月薪（元）
- 上班时间、下班时间（`HH:mm`）
- 是否仅计算工作日

配置保存在 `%APPDATA%\OffworkCountdownWidget.ini`，下次启动自动恢复。

## 计算口径

```
lunchDaily   = 上班区间与 12:00-13:30 的重叠秒数
dailySeconds = (下班时间 - 上班时间) - lunchDaily
perSecond    = 月薪 / (工作日数 × dailySeconds)
今日已赚      = perSecond × 今日已工作秒数
```

默认每月按 22 个工作日计算。这个数字只是把月薪粗估到「工作时间内的每秒价值」，**不是工资条金额**，未考虑五险一金、个税、加班和调休。

下班时间之后不再累计工资，也不增长加班费；此时今日已赚封顶在当天满额，界面转为加班正计时。

## 节假日表

节假日起始日期写在 `OffworkCountdown.cs` 的 `Holidays` 数组里，逻辑是取第一个「日期 ≥ 今天」的条目算天数差。

这张表是手写的，元旦、劳动节、国庆是固定日期；春节、端午、中秋是按农历换算出的公历日期，春节以除夕为第一天。**国务院每年公布的放假与调休安排才是官方口径**，表内日期需要按当年通知核对，年度更新时直接改数组并重新编译即可。

## 目录说明

| 文件 | 说明 |
| --- | --- |
| `OffworkCountdown.cs` | 主程序源码（当前版本） |
| `offwork-countdown-reusable-prompt.md` | 可复用 Prompt：把整套需求复刻给其他 AI 用 |
| `offwork-countdown.ps1` | 早期 PowerShell 版本，已弃用（会弹 PowerShell 窗口） |
| `启动下班倒计时.bat` | 早期启动器，已弃用 |

## 许可

个人自用小工具，未指定开源协议。使用或转载前请先联系作者。