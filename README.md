# 光栈 · LumaDesk

Windows x64 桌面应用，独立排版水冷屏和机箱屏，统一控制 ASUS Aura 灯效。当前版本为 0.6.0 测试版。

| 设备 | 实现 |
| --- | --- |
| Cooler Master MasterLiquid Core LCD | 960 × 480，USB 实时画面 |
| JONSBO DS916 | 462 × 1920，串口输出 |
| ASUS Aura | 通过 LightingService 控制整机灯光，另有 SDK 模式 |

两屏可分别设置背景、旋转、缩放和控件透明度。场景可以保存两屏和灯光组合，也可以按本地时间自动切换。监控项包括时钟、日期、占用率和温度，具体取决于本机传感器。

## 构建与验证

使用 Windows x64、.NET Framework 4.x 的 64 位 C# 编译器、Microsoft Edge 和 Node.js 22 或 24。前端组装与测试仅使用 Node.js 内置模块。

从仓库根目录运行以下 PowerShell 命令。

~~~powershell
node src/assemble.cjs
node src/Verify.cjs
node src/SceneVerify.cjs
.\src\Build.cmd
~~~

生成的 LumaDesk.exe 位于仓库根目录。直接打开 src/Studio.html 可用模拟数据预览。修改界面时请编辑 src/studio 下的文件，再重新组装。

## 使用

1. 首次接管前备份原有灯光和屏幕设置，退出正在控制同一块屏幕的原厂程序。保留华硕 LightingService 运行。
2. 启动 LumaDesk.exe，在场景台选择方案，分别确认两块屏幕的方向，再开启需要的输出。
3. 在「后台与启动」中设置托盘常驻和登录启动。升级时先退出托盘中的旧版，再运行新版并保存一次启动设置。0.6.0 的登录启动副本仍沿用 LumaDesk-05.exe 文件名。

更多说明见 [使用指南](GUIDE.txt)。配置和日志保存在 %LOCALAPPDATA%\LumaDesk。旧版厂商桥接功能依赖本机安装路径，其他设备型号尚未验证。厂商软件、用户图片、个人方案和硬件抓包不随源码分发。
