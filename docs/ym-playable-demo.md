# 《昨日的我》可玩灰盒 v0.2（两关）

2026-11-20。依据 2026-11-18《昨日的我 游戏设计与四人开发提案》，把原来的单房间录制 Demo 扩展成一版可以直接玩的灰盒：第一人称走动、R 录一段过去、F 同时重演、影子替你压住回声板、Tab 拉到 2.5D 总览。先做两间房：**L1 留在昨天**、**L4 错时门廊**。

## 运行

- 编辑器：用 Unity **2022.3.62f1c1** 打开工程，运行 `Assets/YM/Scenes/PlayableDemo.unity`。
- 打包：菜单 `YesterdaysMe > Playable > Build Windows Player`，或批处理
  - `Unity.exe -batchmode -quit -projectPath <项目目录> -executeMethod YesterdaysMe.Game.EditorTools.YmSetup.BuildWindows`
  - 产物：`Build/YesterdaysMe.exe`；构建摘要写在 `Build/build-report.txt`。

## 操作

| 按键 | 作用 |
| --- | --- |
| WASD / 鼠标 | 第一人称行走与观察 |
| Space | 跳跃 |
| R | 准备区：回到起点并开始录制；录制中：站到静止地面保存 |
| F | 房间复位，已录的过去从 0 秒重演，本人走另一条路 |
| T | 重试本轮（保留录像） |
| Backspace | 清空本房记录 |
| Tab | 2.5D 全室总览：共同时间、录制采样和输入都暂停 |
| Esc | 暂停菜单（继续 / 重试本轮 / 清空记录 / 返回标题） |

## 两间房的设计与解法

### L1 · 留在昨天

- 起点正对缺口，左边支路是回声板 A，右侧是登桥道；出口在对岸。
- 站上 A，桥伸出；离开，桥收回。玩家先自己体验一次“我离开，桥就收”。
- 录制：从起点走到 A 并停住，按 R 保存（必须在静止地面，桥面/门上不能保存）。
- 按 F：影子从 0 秒出发走到 A；影子站在板上时桥保持伸出；本人从右侧过桥到出口。
- 录像播完，影子留在 A 上，仍然压着板；这就是“昨天的我”留下的作用。

### L4 · 错时门廊

- 两条平行廊道被玻璃隔开：值班廊（主路，两扇门）与观察廊（回声板 A）。
- 门一：A 被压住时打开，离板后留 0.9 秒过门宽限。
- 门二：必须“A 压过再松开”才打开；只压不放不会开门。
- 录制：走进观察廊，站上 A 停几秒，再走离 A，在静止地面按 R 保存。
- 按 F：影子先压住 A，门一打开；本人趁门一开着进入凹室；影子离开 A 后门一关闭、门二打开；本人走出门二到出口。
- 如果影子一直踩住 A，会看到门一常开、门二始终不亮——这正是提案里“全亮却锁门”的教学时刻。

## 规则实现（对应提案的“回放规则”）

- 单槽录像，最长 20 秒；录制中按 R 只在静止地面成立；到时若不在安全地面则作废。
- 按 F 会复位整间房（玩家回起点、门/桥回关、板清空），所有已保存轨迹从 0 秒开始。
- 播放结束后影子停在最后一帧，不隐藏、不循环；下一次复位才清空。
- 影子不能挡人、不能当台阶；它只会被回声板读到。
- 出口只结算本人。
- Tab 总览冻结 `Time.timeScale`：世界刻、角色朝向、机关位置和录制采样都停在原处。

## 代码结构

```
Assets/YM/Scripts/
  YmCore.cs         材质调色板、关卡数据类型、房间构建器、RoomRuntime
  Actors.cs         第一人称角色、残影、脚下圆影
  Mechanisms.cs     回声板、门/桥、出口
  RecordingSystem.cs 录制、保存、复位、共同时间回放
  Hud.cs            全部 uGUI（战斗 HUD、总览、标题/暂停/结算）
  Levels.cs         L1 与 L4 的几何、机关、灯与文字
  GameApp.cs        流程、输入、总览、结算、自动化自测/截图
Assets/YM/Editor/YmSetup.cs   图层、入口场景、播放器参数与 Windows 构建
```

## 自动化验证

- 自测（无渲染，逻辑 + 真实碰撞）：
  - `Build/YesterdaysMe.exe -batchmode -nographics -ymtest F:/Codex/Temp/ym-unity/selftest.json`
  - 覆盖 14 项：L1 初始桥收起 → 录到静止地面 → 影子压板 → 桥展开 → **本人实际走过桥（未跌落）** → 出口结算；L4 门一关闭时挡住本人 → 录到静止地面 → 门一在压住时开 → 门二在压住时仍关 → **本人实际进入凹室** → 门二在松开后开 → **本人实际穿过门二** → 出口结算。
  - 行走检查使用 `PlayerActor.TestMove` 驱动 CharacterController，因此桥面、门体的真实碰撞参与判定，而不是只比较状态位。
- 截图（窗口模式）：
  - `Build/YesterdaysMe.exe -ymshots F:/Codex/Temp/ym-unity/shots`
  - 输出标题、L1 起点/总览/尝试、L4 起点/总览/尝试、门前与凹室共九张画面。

### 本轮实测结果（2026-11-20）

- Windows 构建：`result=Succeeded`，`Build/YesterdaysMe.exe`，0 error（见 `Build/build-report.txt`）。
- 自测：14/14 通过，结果文件 `docs/verification/ym-playable-demo/selftest.json`。
- 截图证据：`docs/verification/ym-playable-demo/` 下保留标题、L1 尝试、L4 门前与凹室四张。
- 过程中发现并修复：构建剥离 Standard shader 导致全场景品红；世界文字标签黑底且尺寸失控；结算按钮未排开；运动学刚体 `MovePosition` 让“门状态已开、门未升起”；自动化协程在结算冻结时间后停住。

## 本版的边界

- 只有两间房；L2 的镜光、L5 的推箱、L8 的多段终关尚未实现。
- 单槽录像；多槽依赖、撤回、满槽提示未做。
- 灰盒美术：方块、灯光与文字标签，不是最终场景；没有音频。
- 本版从组内仓库移除 `com.anklebreaker.unity-mcp`（仅开发用 Git 包，本机 Git 访问失败导致工程无法离线打开）。需要 MCP 时在联网环境恢复清单项即可，游戏本身不依赖它。
