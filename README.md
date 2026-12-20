# 星愿圣诞树 · Christmas Tree Wallpaper

一棵在极光下缓缓旋转的圣诞树。点击中央图案，21 万个光点会散开，依次聚成雪花、驯鹿、爱心，再回到圣诞树。每次切换都会带来一句新的祝福。

[下载 Windows x64 版](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.1.0/Noel-Windows-x64.exe) · [下载 Mac 动态壁纸](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.0.0/Noel-macOS-arm64.zip) · [下载独立 HTML](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.0.0/Noel.html) · [发布说明](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/tag/v1.1.0)

## Windows 动态壁纸

下载 **Noel-Windows-x64.exe** 并双击运行。也可下载 [ZIP 压缩包](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.1.0/Noel-Windows-x64.zip)，解压后运行其中的同一个 EXE。无需管理员权限或另装 .NET。首次运行时会在当前用户目录自动解包运行库并缓存 WebView2 数据。

- 面向 Windows 10 / 11 x64 主显示器，需要支持 WebGL 2 的显卡驱动及 [Microsoft Edge WebView2 运行时](https://developer.microsoft.com/microsoft-edge/webview2/)。如果系统缺少此组件，须先安装微软的 Evergreen Runtime。
- 鼠标划过桌面会留下星光。单击中央图案切换形态，拖动不触发。按住 **Alt** 可以临时跳过壁纸交互。
- 左键单击任务栏通知区域的圣诞树图标切换图案。右键菜单可重播、暂停、关闭交互、隐藏代码或退出。如未看到图标，请展开隐藏的托盘图标。
- 应用退出后恢复原桌面，不修改系统墙纸设置，不添加开机启动项。EXE 没有代码签名，Windows 可能提示未知发布者。

桌面挂载依赖资源管理器的窗口结构。不同系统更新、多屏排列和缩放比例可能影响显示和鼠标定位。

## Mac 动态壁纸

适用于 Apple 芯片的 Mac，最低部署目标为 macOS 14。本地测试环境为 macOS 26.5.1。

下载 ZIP，解压后双击 **星愿壁纸.app**。动画在主显示器的桌面图标下方运行。点击中央图案切换形态，按住 **Option ⌥** 可操作图案下方的文件。

从菜单栏的雪花图标可以切换图案、重新点亮圣诞树、暂停动画、关闭点击交互、隐藏左侧代码或退出。退出后即可看到原系统墙纸，应用不会更改墙纸设置或添加登录项。

> 预编译版使用本地临时签名，未经 Apple 公证。macOS 可能阻止打开从网络下载的应用。也可以检查源码后在自己的 Mac 上构建。

## 独立网页

下载 HTML 文件并用支持 WebGL 2 的浏览器打开。图片、着色器和动画逻辑均已内嵌，离线可用。仓库根目录的 `星愿圣诞树.html` 与下载页中的 `Noel.html` 内容相同。

| 操作 | 效果 |
| --- | --- |
| 点击画面、空格或 → | 切换到下一个图案 |
| ← | 返回上一个图案 |
| 移动鼠标 | 留下星光拖尾 |
| R | 重播生长动画 |
| H | 显示或隐藏代码 |
| F | 切换全屏 |

## 从源码构建

网页源码、WebGL 着色器和图片数据都在 [星愿圣诞树.html](./星愿圣诞树.html) 中。可直接编辑其中的 JavaScript。Mac 端用 [Swift、AppKit 和 WKWebView](noel/mac/main.swift) 加载该页面。

### Windows x64

在 Windows 上准备 .NET 10 SDK 和 Node.js，在仓库根目录运行以下命令。

```powershell
dotnet publish noel/windows/Noel.csproj -c Release -r win-x64 --self-contained true -o publish
```

发布目录中的 `Noel-Windows-x64.exe` 可单独使用。[Windows 源码](noel/windows) 与 Mac 版共用网页场景及交互逻辑。[自动测试](.github/workflows/windows.yml) 在独立窗口中运行 EXE，检查 WebGL 渲染、四种形态循环、拖尾、暂停恢复、代码显示与重播。测试不修改构建机的桌面。

### macOS

在 Apple 芯片 Mac 上准备 Node.js 和 Xcode 命令行工具。从仓库根目录运行以下命令，无需安装 npm 依赖。

```sh
./noel/mac/build.sh
```

构建脚本会读取根目录的 HTML，生成并临时签名 `星愿壁纸.app`。下载的 [应用压缩包](./Noel-macOS-arm64.zip) 和构建产物互相独立。

## 许可与致谢

视觉与交互参考来自 Echo 在小红书发布的[《让GPT6.3Astra做的圣诞树》](https://www.xiaohongshu.com/discovery/item/6b1d6e52000000002a00ed2b)。
