# dsh-yanhand · 看得见的手

> ## ⚠️ 请先读：风险与副作用
>
> **这是一个高权限工具。** 它能在你的电脑上移动鼠标、点击、打字、读取窗口文字、截取窗口画面。装之前请确认你知道自己在做什么。
>
> 1. **默认不碰你的真实指针**：AI 的点击默认走「隔空」模式（把消息发给目标窗口，你的鼠标不动）。但 `click ... real` 模式会短暂借你的真实指针（约 0.1 秒）——那是为兼容不认隔空点击的程序（游戏等）准备的。
> 2. **所有操作都会记日志**：`bin/ops.log` 记录每一次命令（时间、内容、结果），超过 512KB 自动轮转。这是本工具「可见性」的一部分，不是可以关掉的开关。日志在本地，有权限的人可以删——删了就没痕迹了，这一点防不住。
> 3. **限流**：每秒最多 30 条命令，防止被高频刷屏式操作。
> 4. **托盘常驻 + 视界面板 + 启动气泡**：它的设计是「让用户看见」，不是隐身。任何时刻你都能从托盘打开面板，看 AI 认到了什么、做了什么。
> 5. **不是给偷偷控制别人电脑用的**。这个工具的一切都倾向于被看见；如果有人用它做隐蔽操作，这里没有为你准备的功能。
> 6. **仅支持 Windows 10/11**（.NET Framework 4、Win32 API、UI Automation）。其他系统不会启动。
> 7. **读不全的程序**：Chromium/Electron（浏览器、QQ、DSH 本身）默认只暴露窗口框架，页面内容读不到；游戏、提权窗口点不动或读不到。这些是 Windows 无障碍机制的限制，不是 bug。
> 8. **面板会挡住屏幕一块**：视界窗是置顶小窗，可拖动/缩放/收起；需要点被挡的东西时把它缩到角落。

## 它是什么

- **虚拟键鼠**：一个独立的指针（朱砂描边）和虚拟键盘，作用在真实屏幕上，但**不碰用户的真实指针**。AI 的 move/click/type 通过命名管道发给孩子进程 `yanhand.exe`。
- **视界面板**：一个无边框小窗，显示「AI 认到的窗口」——每个窗口一块带进程名/标题的数据色块，位置和主屏一一对应；默认显示**最上层窗口**的内容，AI 操作时切换到它指针所在的窗口。
- **数据转译**：不是截图直播。窗口内容用 Windows 无障碍接口（UIA）读成文本树——AI 和用户看到的是**同一份数据**。
- **托盘图标**：任务栏右下角，双击显示/隐藏面板，右键退出。

## 工具

插件注册一个工具 `yanhand`：

| op | 作用 |
| --- | --- |
| `start` / `stop` / `status` | 拉起 / 停止 / 查看 `yanhand.exe` |
| `move x y` | 把虚拟指针移到屏幕坐标 |
| `click [x y] [btn] [mode]` | 点击；`mode=msg`（默认）隔空发窗口消息，`real` 短暂借真实指针 |
| `key vk [up]` | 按键（虚拟键码） |
| `type text` | 输入文字（Unicode，支持中文） |
| `scroll dy` | 滚轮 |
| `read` | 读当前焦点窗口的 UIA 控件树（文本） |
| `vision_on` / `vision_off` | 显示 / 收起视界面板 |

## 安装

1. 把本目录放进 profile 的 dependencies：
   ```json
   "dsh-yanhand": "link:<本目录绝对路径>"
   ```
2. 在 `dsh.profile.bundles` 里加 `"dsh-yanhand"`。
3. 建目录联接（Windows）：
   ```
   mklink /J %USERPROFILE%\.dsh\profiles\desktop\node_modules\dsh-yanhand <本目录绝对路径>
   ```
4. 重启 DSH。看到 `[dsh-yanhand] v0.1 已加载` 即生效。

`bin/yanhand.exe` 是预编译的；要改源码就编辑 `src/Overlay.cs` 再编译：

```
csc /nologo /codepage:65001 /target:winexe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll ^
  /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" ^
  /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" ^
  /out:bin\yanhand.exe src\Overlay.cs
```

## 卸载与清理

1. 托盘右键 → 退出（或 `yanhand` 工具 `op=stop`，或任务管理器结束 `yanhand.exe`）。
2. 从 profile 的 dependencies 和 bundles 里删掉 `dsh-yanhand`。
3. 删掉 `node_modules\dsh-yanhand` 联接和本目录。
4. 日志在 `bin\ops.log`、`bin\err.log`，一并删除。

## 维护说明

- 这是一个**按需维护**的小工具：有明确问题时修，不承诺实时响应、不保证每周更新。
- 日志：`bin/err.log`（程序异常与启动记录）；`bin/ops.log`（**全部操作记录**，超过 512KB 自动轮转为 `ops.log.1`）。
- 已知边界写在上面「风险与副作用」里；遇到不支持的窗口属于预期行为。

## 为什么这样做

- 截图给模型看：每步一张图，token 贵、会认错字。
- UIA 数据：按需读、文本小、精确——但覆盖面窄。
- 两者取长：**数据给 AI 省 token，面板给用户看状态**。
