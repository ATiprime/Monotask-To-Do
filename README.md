# Monotask To Do

轻量待办工具，包含 Windows 桌面悬浮窗和手机端版本。数据本地优先，结构已为后续云端多端同步预留。

- 用法指南：[用法指南.md](用法指南.md)（用《单核工作法》的方式使用这个软件）

## 当前版本

| 平台 | 版本 | 下载 |
| --- | --- | --- |
| Windows 桌面端 | 1.2 正式版 | [desktop-v1.2](https://github.com/ATiprime/Monotask-To-Do/releases/tag/desktop-v1.2) |
| Android 手机端 | 1.1 测试版 | [android-v1.1](https://github.com/ATiprime/Monotask-To-Do/releases/tag/android-v1.1) |

- 手机网页版入口：https://atiprime.github.io/Monotask-To-Do/
- 快捷清单 PWA：https://atiprime.github.io/Monotask-To-Do/quick/
- 除草器 PWA：https://atiprime.github.io/Monotask-To-Do/weeder/
- 历史版本：[android-v1.0](https://github.com/ATiprime/Monotask-To-Do/releases/tag/android-v1.0)

网页版支持日期显示、双击编辑和底部提示；长按发送与跨天转移依赖 Android 两个 APK 的系统接口。

本次两个版本的差异见 [CHANGELOG.md](CHANGELOG.md)。

`main` 分支的专注计时器在 1.2 正式版之后又有以下改进：桌面壁纸虚化滑杆、顶部提示条拖动并记住位置、壁纸缓存回退、Esc 改为按键轮询；新的安装包尚未发布，详见 [CHANGELOG.md](CHANGELOG.md)。

## 功能

### 桌面端 1.2

- 除草器右键待办，可「发送到快捷清单」，移动到清单末尾。
- 除草器每条待办显示添加日期「——2026-12-02」，旧数据升级当天补记。
- 除草器按添加顺序排列，新增待办在最下方。
- 拖动除草器底边中间把手调节高度，自动记住，最小两行、最大到屏幕底部。
- 快捷清单最多 5 项；已满时发送会提示，待办留在除草器。
- 快捷清单未运行时也能接收，自动写入并启动快捷清单。
- 快捷清单跨天自动转入除草器，保留勾选状态和原添加日期。
- 双击待办编辑：回车保存、Esc 取消、点其它地方保存。
- 快捷清单底部提示「任务分解到半个小时内完成」。
- 快捷清单底部显示「累计添加 N 项」，记录从 1.2 起累计添加过的待办数；旧清单升级时以现有项数作为起点。
- 除草器关闭时记住列表滚动位置，下次打开回到上次看到的地方。
- 除草器里被省略号截断的长待办，鼠标悬停时文字自动来回滚动显示完整内容。
- 添加或编辑待办时检查重复文字，重复时在窗口内弹窗提示「已有相同待办哦」。
- 除草器一键清除已勾选后直接生效，不再提供撤回。
- 专注计时器 `FocusTimer.exe`（暗蓝主题）：点击「开始专注」进入 25 分钟倒计时。桌面会换成专注壁纸：自动读取当前的 Windows 桌面壁纸，模糊、压暗并叠加淡蓝色后铺满屏幕；直接读取失败时会依次尝试注册表、系统转码缓存 `TranscodedWallpaper` 和主题缓存 `CachedFiles`（兼容幻灯片、Windows 聚焦），仍读不到时退回暗蓝渐变。屏幕中心显示「正在专注于XX」（XX 为快捷清单从上到下第一条待办），屏幕最上方显示常驻的剩余时间提示条。壁纸层位于普通窗口下方，不接收鼠标也不抢焦点，照常打开和使用其他软件不受影响；点提示条右侧的 × 结束，在桌面上按 Esc 也可以结束（Esc 只响应桌面在前台的情况，用按键轮询实现，不安装全局键盘钩子）。开始前可用「桌面壁纸虚化」滑杆（0–100%）调节虚化程度，顶部提示条可拖动并记住位置。25 分钟结束后提示起来活动一下。

### 手机端 1.1

- 除草器显示添加日期「——2026-12-02」。
- 除草器和快捷清单都支持双击编辑。
- 长按除草器待办，选择「发送到快捷清单」；满 5 项时提示并保留。
- 快捷清单跨天自动转入除草器，保留勾选状态和原添加日期。
- 快捷清单底部提示「任务分解到半个小时内完成」。
- 支持离线使用、添加到主屏幕、独立 App 安装。

## 目录结构

- `WidgetCore.cs`、`QuickList.cs`、`WeederList.cs`、`FocusTimer.cs`：Windows C# WinForms 桌面端 1.2 源码。
- `android/src/`、`android/web/`、`android/res/`：Android 1.1 外壳、JS Bridge、ContentProvider 与前端源码。
- `android/build-apks.ps1`：Android APK 构建脚本。
- `docs/`：手机端 PWA 源码，包含两个独立应用和共享数据层。
- `build-widgets.ps1`：Windows EXE 构建脚本。
- `package-widgets.ps1`：Windows EXE 打包脚本。
- `docs/make-mobile-icons.ps1`：手机端图标生成脚本。

## 构建

Windows EXE：

```powershell
powershell -ExecutionPolicy Bypass -File .\build-widgets.ps1
powershell -ExecutionPolicy Bypass -File .\package-widgets.ps1
```

Android APK：

需要 JDK 17、Android SDK 34 和 build-tools 34.0.0。设置 `JAVA_HOME`、`ANDROID_HOME` 后运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\android\build-apks.ps1
```

输出目录为 `android/dist/`。签名文件生成在 `android/keys/`，该目录不会提交到仓库；正式更新时必须保留同一签名文件，否则无法覆盖升级。

## 数据与升级

- 桌面端数据保存在 `%LOCALAPPDATA%\FloatingTodoWidgets\`，1.2 与 1.1 数据格式兼容。
- 手机端除草器数据键为 `monotask.weeder.v1`，快捷清单为 `monotask.quick.v1`。
- 手机端 1.1 使用新的签名，不能直接覆盖安装 1.0。若已安装 1.0，请先卸载再安装 1.1；卸载会清除旧版数据。
- 两个手机端 APK 需要一起安装；长按发送和跨天转移依赖两个应用同时存在。
- 桌面端与手机端目前尚未实现云端同步。
