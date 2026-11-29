# YesterdaysMe 录制回放 Demo

## 关卡与交互试玩

在主菜单点「开始值班」从序章出发，或用「选关」直接测试 L1–L8。L8 有单影和三影两版。保留的镜光测试房和渡车测试台在「交互测试」。

WASD 移动，鼠标看，E 操作，R 开始或保存录制，F 同步播放已保存的轨迹，T 重试并保留已保存记录，Tab 暂停并切换总览。多段房间按顺序录制，旧轨迹在录制下一段时从零播放。回准备区后按 Backspace 只撤回最后一段。每段最长 20 秒，结束时站在静止地面。

| 房间 | 试玩要点 |
|---|---|
| L0 门缝 | 踩 A 看窗后桥伸出，离板看桥收回，右路门开启 |
| L1 留在昨天 | 录制在 A 上结束，播放后从另一路过桥 |
| L2 光的背面 | 左路取镜、插 M，站在 A 保存。F 后走右路取灯、扣入 L；A 与接收器同时有效才开门 |
| L3 两条地板 | 左路下楼压住 A；正式尝试从前廊尽头走固定横桥到后廊。Tab 可查看被顶板遮挡的位置 |
| L4 错时门廊 | 录制压 A、等待、松 A，依次过门。走到箱后推动箱 07 到 W |
| L5 重量会留下 | 左路在把手一侧按 E 发起一次推箱，再去 A 保存。残影重做该动作，箱到位后压 W，本人走围网外侧出口 |
| L6 第二个我 | Ⅰ 在最左廊踩 A，约第 8–9 秒离开。Ⅱ 在中廊先等 GA 打开，穿过后站住 B。本人走右廊，等 A 松开再走 |
| L7 末班货台 | Ⅰ 在左廊依次踩 A、B，约第 12 秒松 B。Ⅱ 沿中廊到 C 保存。本人正式尝试走右廊，提前登车。错过按 T |
| L8 单影 | 左廊插镜后踩 A，留出过检修闸的窗口，约第 11–12 秒离板。本人右廊扣灯后过闸，等 A 释放再过出口 |
| L8 三影 | Ⅰ 插镜、踩 A，约第 12 秒离开。Ⅱ 最左廊过 GA 后留在 B。Ⅲ 最左廊过 GA、GB，约第 14–15 秒站上 C。本人右侧扣灯、按 E 推箱、绕箱登车后从对岸离开 |
| 尾声 窗的另一面 | 可以在窗前看实际留下的残影，或直接走向晨光 |

打开 `Assets/YM/Scenes/PlayableDemo.unity` 后按 Play。源码保留项目原有 Unity 版本，关卡直接从布局生成。在 Scene 视图编辑请使用 `YesterdaysMe > Bake > 2 - Bake All Levels`。自动验收参数为 `-ymtest <结果 JSON 路径>`。资产导入自 [Yiyan 美术交付 c9ff7f1](https://github.com/Captain-Luffy17/TestDemo/tree/c9ff7f1e705d4ca9447e106aac0136bd449cdaae/ArtSource/YesterdaysMe)。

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
