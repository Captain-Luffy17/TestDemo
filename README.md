# YesterdaysMe 录制回放 Demo

## 运行 Tian 三层终关

1. 在 Unity Hub 中从磁盘添加克隆下来的项目文件夹（包含 `Assets` 和 `ProjectSettings`），用 Unity `2022.3.62f3` 打开。
2. 在 Project 窗口双击 [Assets/TestFinalScene.unity](Assets/TestFinalScene.unity)，然后点击 Play。

Unity MCP 是可选的编辑器工具。需要它时，可在 Package Manager 里通过 **Add package from git URL** 安装 `https://github.com/AnkleBreaker-Studio/unity-mcp-plugin.git#v2.41.5`。

## 生成与运行录制回放 Demo

1. 打开这个 Unity 工程。
2. 在菜单栏点击 **YesterdaysMe > Build Demo Scene**。   
3. 打开并运行自动生成的 `Assets/Scenes/YesterdaysMeDemo.unity`，点击 Play。

## 操作

- `W / A / S / D`：四方向移动
- `R`：开始录制；录制中再次按下停止并保存
- `F`：从第 0 秒开始播放或重播已保存残影
- `E`：切换视角

录制最多 20 秒。再次按 `R` 会覆盖旧录制；再次按 `F` 会从头重播。
残影使用时间戳位置插值回放，不重放键盘输入，结束后保持最后一帧。
残影使用专用 Ghost 层，和 Default、Player 关闭碰撞，因此不会挡路、推动或碰到玩家；
但它仍可进入压力板 Trigger 并保持门打开。回放结束后残影本体和 Blob Shadow 自动消失；
再次按 F 会重新显示并从头回放。压力板与门间距足够大，必须依靠残影才能通过。

## Tian 地图美术版

[引导关与三层终关：Unity 场景、Blender 源文件、实景预览和逐物件清单](ArtSource/TianMaps/README.md)

[双面门、门框和楼梯的 Blender 源文件与 Unity 预览](ArtSource/TianMaps/GateAndStairs/README.md)
