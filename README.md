# YesterdaysMe 录制回放 Demo

## 镜光测试房

打开 `Assets/YM/Scenes/PlayableDemo.unity` 并点击 Play，在标题页选择「镜光测试房」。

1. 按 `R` 开始录制。面朝两条路时走青色左路，靠近镜子按 `E` 取镜，再靠近镜架 M 按 `E` 插镜。站在地面按 `R` 保存。
2. 按 `F` 从头开始。自己走金色右路，靠近工作灯按 `E` 取灯，再到灯座 L 按 `E` 扣灯。残影插好的镜子会把光反到接收器，右路镜光门打开后走到出口。
3. `T` 从零重试并保留录像。想重录时，按 `Esc` 选择「返回准备」。插镜后在镜架附近再按 `E` 可以切到另一档，确认反光照不到接收器时门会关闭。

准备区可以亲手接通光路，正式通关需要让残影负责插镜。总览 `Tab` 可以同时查看两条路线，并暂停回放。

验证入口沿用播放器参数 `-ymtest <结果JSON路径>`。除 L1 和 L4 外，自测覆盖单一部件、扣灯在先、镜面反向、实体遮挡、重录失败、回放冲突、暂停、重试和实际穿过镜光门。

关卡布局在 `Assets/YM/Scripts/MirrorLightRoom.cs`。可用编辑器的 `YesterdaysMe > Bake > 2 - Bake All Levels` 生成 `Assets/YM/Scenes/Levels/MirrorLab.unity`，再从 Scene 视图编辑。镜光逻辑集中在 `MirrorLightPuzzle`，`ReceiverLit` 可供其他房间接入门或出口条件。

## 可玩灰盒 v0.3（2026-11-21）

依据 2026-11-18 小组提案扩展为两关可玩灰盒：**L1 留在昨天**（过去的自己站上回声板，桥为你伸出）与 **L4 错时门廊**（门一靠压住、门二靠压过再松开、门三靠把货箱推上重量板）。含第一人称移动、R 录制 / F 重演、单槽 20 秒、影子播完留在最后位置、Tab **固定斜侧 2.5D 全室总览**与暂停。

v0.3 的重点：总览从俯视改回提案里的斜侧 2.5D（正交相机 + 高墙剖面 + 0.85 米墙裙）；两关都加了二层廊桥、楼梯、管线、窗、储物柜、长椅、货箱等结构；人物与影子换成组里提供的 `ModelA` / `ModelB` 两个 FBX，因为它们没有骨骼，动作用程序化方式适配（朝向、呼吸、步幅、第一人称手脚与挂灯摆动）。

- **只想试玩、不想装 Unity**：到 [Releases · ym-v0.3](https://github.com/Captain-Luffy17/TestDemo/releases/tag/ym-v0.3) 下载 `YesterdaysMe-v0.3-win64.zip`，解压后双击 `YesterdaysMe.exe`。
- **要看工程**：`git checkout Yiyan` → 用 Unity **2022.3.62f1c1** 打开工程 → 运行 `Assets/YM/Scenes/PlayableDemo.unity`。
- **要改关卡**：两关已经是真正的场景文件（[L1.unity](Assets/YM/Scenes/Levels/L1.unity)、[L4.unity](Assets/YM/Scenes/Levels/L4.unity)），双击就能在 Scene 视图里看见地面、墙、楼梯、廊桥、管线、货箱、机关，直接拖动和改数值，不用读代码。材质在 `Assets/YM/Resources/Palette/`。改了 `Levels.cs` 的布局代码后，用菜单 `YesterdaysMe > Bake > 3 - Bake Everything` 重新生成。
- `Build/` 不进 Git；需要自己打包时走菜单 `YesterdaysMe > Playable > Build Windows Player`。
- 详细规则、两关解法、代码结构、自测与截图命令见 [docs/ym-playable-demo.md](docs/ym-playable-demo.md)。

> 说明：为让工程能在本机离线打开，已从 `Packages/manifest.json` 移除仅开发用的 `com.anklebreaker.unity-mcp` Git 包；游戏本身不依赖它。需要 MCP 时在联网环境恢复即可。

## 生成与运行（旧版单房 Demo）


1. 打开 Unity 2022.3.62f1c1 工程。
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
