# ChatGPT Proxy Launcher

[下载 Windows 版](https://github.com/Zzz0zzZ0/chatgpt-proxy-launcher/releases/latest/download/ChatGPT-Proxy.exe) · [版本记录与 SHA-256](https://github.com/Zzz0zzZ0/chatgpt-proxy-launcher/releases) · [English](#english)

给 Windows 商店版 ChatGPT 和随附的 Codex 配置本机 HTTP 代理。适用于浏览器能访问 ChatGPT，但桌面端首次发消息反复重连，或远程控制连不上这台电脑的情况。

这是独立的非官方启动器，与 OpenAI 无隶属关系。它不提供代理服务，无需开启 TUN，不修改应用安装包或 Windows 全局代理。

## 快速使用

1. 启动可信的本机代理，确认 HTTP 或 Mixed 端口。默认使用 `127.0.0.1:7890`。仅支持 SOCKS 的端口不适用。
2. 保存工作，**从系统托盘完全退出 ChatGPT**。只关窗口可能保留旧进程，旧进程不会继承新的代理配置。
3. 下载并双击 `ChatGPT-Proxy.exe`。建议给它创建快捷方式。原来的任务栏图标、开机自启和应用链接仍可能调用原版程序。
4. 新建对话测试发送。需要远程控制时，再用另一台已配对设备验证。

若端口不同，在快捷方式的「目标」末尾加一个空格和 `--port=端口号`。例如代理监听 10809 时，可以写成

```text
"D:\Tools\ChatGPT-Proxy.exe" --port=10809
```

要恢复原状，完全退出 ChatGPT 后从原版入口启动即可。可直接删除启动器和自建快捷方式。

## 自动定位和快捷方式

每次启动都检查已手动确认的路径。若未设置或文件已移动，启动器会重新查找 Windows 商店注册的应用，在已找到的版本中优先使用版本号最高的可用程序。商店版用户通常不需要配置路径。

找不到商店版时，启动器会检查 Windows App Paths、当前用户的 Programs 和系统 Program Files 中的常见目录。请先核对弹窗里的文件路径和来源。选择「否」继续查找，选择「取消」退出。没有合适的候选时，可以手动选择。文件名检查不能验证发行者身份。

| 操作 | PowerShell 命令 |
| --- | --- |
| 显示当前应用路径，不启动应用 | `.\ChatGPT-Proxy.exe --locate 2>&1 \| Out-String` |
| 重新选择桌面应用并保存，不启动应用 | `.\ChatGPT-Proxy.exe --select` |
| 创建或更新当前用户的快捷方式 | `.\install.ps1 -Port 7890` |

手动确认的路径保存在 `%LOCALAPPDATA%\ChatGPT-Proxy\selected-path.txt`。移除此文件可恢复自动查找。未确认的非商店候选只在交互启动时询问，命令行定位返回 1 并列出候选。

**可选安装**：下载 [Windows ZIP](https://github.com/Zzz0zzZ0/chatgpt-proxy-launcher/releases/latest/download/ChatGPT-Proxy-Windows.zip)，解压后在所在目录运行上表中的安装命令。脚本把启动器复制到 `%LOCALAPPDATA%\Programs\ChatGPT-Proxy`，更新时保留上一版为 `ChatGPT-Proxy.exe.bak`，在桌面和开始菜单创建快捷方式，检查并修复失效的旧版快捷方式（规则见下文）。若系统限制脚本运行，直接使用独立 EXE 即可。卸载时可移除上述目录中的启动器、备份、已保存路径和自建快捷方式。

## 图标和快捷方式自检

安装版每次启动时从本机应用读取图标，内容发生变化时更新 `%LOCALAPPDATA%\ChatGPT-Proxy\ChatGPT.ico`。快捷方式使用这个固定路径。发布包不包含 ChatGPT 图标。只要应用还在，删除缓存后下次正常启动即可重建。

在**安装目录**中打开 PowerShell，用以下命令检查或修复，无需启动 ChatGPT。

```powershell
.\ChatGPT-Proxy.exe --shortcuts 2>&1 | Out-String
.\ChatGPT-Proxy.exe --repair --port=7890 2>&1 | Out-String
```

- `--shortcuts` 只读检查当前用户桌面、开始菜单 Programs 和任务栏固定目录下的 `ChatGPT*.lnk`。输出 `proxy` 表示目标为当前启动器且图标路径有效，`other` 表示其他程序，`stale` 表示已失效的商店版入口。未找到任务栏文件时显示 `unknown`，无法判断仅由 Windows 应用 ID 管理的固定项。
- `--repair` 和正常启动会修复已指向本启动器的图标，并保留原有端口参数。安装版还会把指向已删除的 OpenAI.Codex 商店版本、且不带参数的旧快捷方式改为通过代理启动。有效的原版入口保持不变。便携版只维护指向自身的快捷方式。
- 快捷方式首次修复前的副本保存在 `%LOCALAPPDATA%\ChatGPT-Proxy\Backups` 对应子目录。需要回滚时，将副本复制回原目录。旧版应用已被移除时，备份中的原路径仍然无效。
- 退出码 3 表示有未修复的入口、任务栏指向其他程序或检查出错。工具不改写 Windows 固定列表。若任务栏仍显示旧图标，可取消固定后重新固定代理快捷方式。

## 连接检查

在启动器所在文件夹打开 PowerShell，执行

```powershell
.\ChatGPT-Proxy.exe --check --port=7890 2>&1 | Out-String
$LASTEXITCODE
```

返回 0 表示找到了应用且本机端口接受 TCP 连接。返回 1 时请检查安装来源、代理状态和端口参数。检查不会启动 ChatGPT，也不会验证代理协议、登录、WebSocket 握手或远程配对。

若仍反复重连，请检查旧进程是否完全退出，以及代理能否转发 HTTPS CONNECT 和 WebSocket。Codex 日志中的 `successfully connected to Responses WebSocket status=101` 表示对话握手成功。远程控制另看 `remote control websocket status changed` 中的 `next_status=Connected`。反馈问题时请勿上传完整日志、令牌或设备标识。

## 工作原理与限制

- 已在 Windows 商店包 `OpenAI.Codex_2p2nqsd0c76g0` 上验证自动定位。其他安装方式需提供 ChatGPT.exe 或带有相邻 resources/app.asar 的 Codex.exe。实际代理支持取决于客户端。
- 给新进程传入 `--proxy-server`、`HTTP_PROXY`、`HTTPS_PROXY`、`ALL_PROXY` 和 `NODE_USE_ENV_PROXY=1`，通过 `NO_PROXY` 排除本机回环地址。启动器随后退出。
- 子进程（包括从 Codex 启动的开发工具）也可能继承这些变量。具体连接取决于各组件是否遵循代理配置。
- 程序不读取账号凭据、不安装证书、不注入 DLL。发布文件未做代码签名，可对照 Release 的 SHA-256 检查下载完整性，或从源码编译。

## 从源码构建

在带有 .NET Framework 4.x C# 编译器的 Windows 上，于仓库根目录运行 `.\build.cmd`。生成文件为 `dist\ChatGPT-Proxy.exe`。无需下载 NuGet 依赖。

## English

Unofficial Windows launcher for the Microsoft Store package containing ChatGPT and Codex. Start a trusted local HTTP or mixed proxy, fully quit ChatGPT from the system tray, then run [ChatGPT-Proxy.exe](https://github.com/Zzz0zzZ0/chatgpt-proxy-launcher/releases/latest/download/ChatGPT-Proxy.exe). The default endpoint is `127.0.0.1:7890`. Add `--port=10809` to change the port.

Use `--check` to test package discovery and TCP reachability without launching the app. Exit code 0 means both checks passed. This does not test authentication or WebSocket connectivity. Child tools may inherit the proxy variables. To revert, quit the app and use the original shortcut. Build with `build.cmd` on Windows with the .NET Framework 4.x compiler.

Run `--locate` to print the application path, or `--select` to remember a trusted desktop executable. If the saved path is missing, the launcher checks registered Store versions, App Paths and common installation folders. Non-Store candidates require confirmation. For optional per-user shortcuts, extract the release ZIP and run `.\install.ps1 -Port 7890` in PowerShell.

Use `--shortcuts` for a read-only check and `--repair` to refresh shortcuts. On launch the installed version caches the local icon and migrates broken, argument-free OpenAI.Codex Store shortcuts on the desktop, in Start and in the taskbar shortcut directory. Existing valid native shortcuts are preserved. Backups are under `%LOCALAPPDATA%\ChatGPT-Proxy\Backups`. Pins without a shortcut file cannot be verified.

[MIT License](LICENSE)
