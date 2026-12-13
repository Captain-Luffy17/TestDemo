# YesterdaysMe · 昨日的我

**Windows 64 位试玩版**：下载 [Windows-x64](Windows-x64/) 内的 YesterdayMe.zip.001、YesterdayMe.zip.002 和 Unpack.cmd 到同一目录。双击 Unpack.cmd 合并并校验，完整解压生成的 YesterdayMe.zip，运行 YesterdayMe.exe。无需安装 Unity。

Unity 源工程，使用 **Unity 2022.3.62f3 (96770f904ca7)**。

本地合并版沿用 Yiyan 的正式三层关卡，接入 Jry 的可行走水库、三层外壳和支柱碰撞。探索外景可从一楼坡道出入。三楼靠终点的侧开口装有固定观景玻璃，从室内完成解谜即可触发结局。

## 打开与运行

1. 在 Unity Hub 中选择“添加项目”，选中本工程根目录。
2. 使用上述 Unity 版本打开，等待首次资源导入及包解析完成。首次打开需访问 Unity 包注册服务或具备相应标准包缓存。
3. 在 Project 面板打开 **Assets/TestFinalScene.unity**。
4. 点击 Play，在 Game 视图操作。建议使用正常16:9比例。
5. 点击 Game 画面锁定鼠标；按 Esc 释放鼠标。结束或重新开始游戏时退出 Play，再点击 Play。

WASD 移动，鼠标观察，Space 跳跃，E 拾取/安装/取回，Q 切换携带物。1、2选残影槽，R开始/结束录制，F播放当前槽，G同时播放两槽。Tab切换俯视，俯视中M切换区域/全图，滚轮缩放；Esc只释放指针，不暂停世界时间。

具体操作见 [游戏操作说明](docs/游戏操作说明.md)，关卡设计见 [关卡设计说明](docs/关卡设计说明.md)。

> 仓库说明：上游 `Yiyan` 分支已用这份完整交付版替换早先的两关灰盒。旧版说明留存在 [docs/ym-playable-demo.md](docs/ym-playable-demo.md)，仅作历史参考，入口以 `Assets/TestFinalScene.unity` 为准。

正式游戏由场景内Bootstrap正常初始化，无需运行任何生成场景或自动演示菜单。其他原有场景及美术源素材一并保留；正式入口为TestFinalScene。本工程需要支持该Unity版本的桌面系统和键盘鼠标。

原始素材、源代码中的作者信息及许可证声明保持原样；相关权利归原权利人所有。
