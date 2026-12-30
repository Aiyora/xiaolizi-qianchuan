# 小梨子千川助手

在一个窗口查看千川直播追投任务、设置托管规则，并通过飞书或企业微信接收投放通知和经营报表。

**0.11.3** · [Windows 通用版](Windows/) · [Mac 预览版](Mac/) · [使用说明](Windows/使用说明.txt) · [API Key 申请指南](Windows/申请攻略.txt)

## 直播投放

![直播投放主页，展示追投任务、消耗、成交金额和支付及净 ROI](docs/images/Ops.png)

> 本页图片均由 Windows 通用版生成，使用演示数据。点击图片可查看大图。

| 智能托管 · 设置监控范围和止损条件 | 账号管理 · 申请 API Key 和连接直播间 |
| --- | --- |
| [![智能托管中心](docs/images/WatchCenter.png)](docs/images/WatchCenter.png) | [![账号管理](docs/images/Accounts.png)](docs/images/Accounts.png) |

## 飞书消息卡片

| 计划变动通知 | 投流日报 | 经营月报 |
| --- | --- | --- |
| [![计划止损通知](docs/images/alert.png)](docs/images/alert.png) | [![投流日报](docs/images/day.png)](docs/images/day.png) | [![经营月报](docs/images/month.png)](docs/images/month.png) |

## 源码与构建

两个独立目录均可直接修改。只含通用版代码、默认策略、美术资源、内置指南和构建脚本。个人版生成工具、授权、运行数据和编译产物未随包提供。首次使用请在账号管理中自行申请并验证 API Key。测试时不要连接真实广告账户。公开版使用梨子吉祥物。请勿将账号凭据、群机器人地址或业务数据提交到仓库。

## Windows
Windows 64 位，.NET Framework 4.8（WPF 和 Framework64 的 csc.exe），PowerShell 7，NSIS 3 Unicode（makensis.exe 加入 PATH）。在 Windows 目录执行
    ./compile.ps1
    ./installer/package.ps1
若未加入 PATH，第二条改用 ./installer/package.ps1 -Makensis "完整的 makensis.exe 路径"
程序及安装包位于 Windows/out。安装选项可更换位置。Main.xaml、Main.cs 是界面入口，Watch.cs、Guard.cs 与 Trade.cs 涉及托管，消息与报表见 Messages.cs、Schedule.cs 和 Send.cs。详见使用说明.txt。

## Mac 预览版
基于 Electron 的独立实现，目标 macOS 13+。仅支持自动监测和规则提示，暂停及恢复需手动确认。没有 Windows 的自动补停、群推送与定时报表。退出清除会话密钥。
在 Windows 上安装 PowerShell 7、Node.js 24 和 Zig 0.13.0，在 Mac 目录执行
    ./build.ps1
可使用 -Zig 指定 zig.exe。首次下载 Electron 39.8.10 两种架构的官方压缩包并核对 SHA256。生成的 ZIP 在 Mac 目录内，未签名公证，系统可能阻止运行。入口为 launch.c、server.cjs、ui.js，接口见 api.cjs。


## 许可与使用提醒

本项目按 [MIT 协议](LICENSE) 开源。第三方运行时、平台服务及商标遵循各自的许可和使用条款。本工具为独立项目。启用真实账户调控会影响广告投放并可能产生费用，请先核对账户、预算和规则。
