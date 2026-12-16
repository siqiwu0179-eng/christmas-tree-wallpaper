# 星愿圣诞树 · Christmas Tree Wallpaper

一棵在极光下缓缓旋转的圣诞树。点击中央图案，21 万个光点会散开，依次聚成雪花、驯鹿、爱心，再回到圣诞树。每次切换都会带来一句新的祝福。

[下载 Mac 动态壁纸](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.0.0/Noel-macOS-arm64.zip) · [下载独立 HTML](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/download/v1.0.0/Noel.html) · [发布说明](https://github.com/siqiwu0179-eng/christmas-tree-wallpaper/releases/tag/v1.0.0)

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

在 Apple 芯片 Mac 上准备 Node.js 和 Xcode 命令行工具。从仓库根目录运行以下命令，无需安装 npm 依赖。

```sh
./noel/mac/build.sh
```

构建脚本会读取根目录的 HTML，生成并临时签名 `星愿壁纸.app`。下载的 [应用压缩包](./Noel-macOS-arm64.zip) 和构建产物互相独立。

## 许可与致谢

视觉与交互参考来自 Echo 在小红书发布的[《让GPT6.3Astra做的圣诞树》](https://www.xiaohongshu.com/discovery/item/6b1d6e52000000002a00ed2b)。

项目代码采用 [MIT 许可](LICENSE)。网页和应用中的雪山湖景、驯鹿采样图及手写祝福取自该作品的录屏。代码许可不包含这些第三方素材。重新使用或分发时，请自行确认所需授权或替换素材。
