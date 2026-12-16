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

## 连接检查

在启动器所在文件夹打开 PowerShell，执行

```powershell
.\ChatGPT-Proxy.exe --check --port=7890 2>&1 | Out-String
$LASTEXITCODE
```

返回 0 表示找到了应用且本机端口接受 TCP 连接。返回 1 时请检查安装来源、代理状态和端口参数。检查不会启动 ChatGPT，也不会验证代理协议、登录、WebSocket 握手或远程配对。

若仍反复重连，请检查旧进程是否完全退出，以及代理能否转发 HTTPS CONNECT 和 WebSocket。Codex 日志中的 `successfully connected to Responses WebSocket status=101` 表示对话握手成功。远程控制另看 `remote control websocket status changed` 中的 `next_status=Connected`。反馈问题时请勿上传完整日志、令牌或设备标识。

## 工作原理与限制

- 通过 Windows 包 API 查找 `OpenAI.Codex_2p2nqsd0c76g0` 下的 `app\ChatGPT.exe`。其他包名、旧版独立客户端、macOS 和 Linux 暂不支持。
- 给新进程传入 `--proxy-server`、`HTTP_PROXY`、`HTTPS_PROXY`、`ALL_PROXY` 和 `NODE_USE_ENV_PROXY=1`，通过 `NO_PROXY` 排除本机回环地址。启动器随后退出。
- 子进程（包括从 Codex 启动的开发工具）也可能继承这些变量。具体连接取决于各组件是否遵循代理配置。
- 程序不读取账号凭据、不安装证书、不注入 DLL。发布文件未做代码签名，可对照 Release 的 SHA-256 检查下载完整性，或从源码编译。

## 从源码构建

在带有 .NET Framework 4.x C# 编译器的 Windows 上，于仓库根目录运行 `.\build.cmd`。生成文件为 `dist\ChatGPT-Proxy.exe`。无需下载 NuGet 依赖。

## English

Unofficial Windows launcher for the Microsoft Store package containing ChatGPT and Codex. Start a trusted local HTTP or mixed proxy, fully quit ChatGPT from the system tray, then run [ChatGPT-Proxy.exe](https://github.com/Zzz0zzZ0/chatgpt-proxy-launcher/releases/latest/download/ChatGPT-Proxy.exe). The default endpoint is `127.0.0.1:7890`. Add `--port=10809` to change the port.

Use `--check` to test package discovery and TCP reachability without launching the app. Exit code 0 means both checks passed. This does not test authentication or WebSocket connectivity. Child tools may inherit the proxy variables. To revert, quit the app and use the original shortcut. Build with `build.cmd` on Windows with the .NET Framework 4.x compiler.

[MIT License](LICENSE)
