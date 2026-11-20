# 可玩灰盒 v0.2 · 验证记录

日期：2026-11-20（北京时间）
工程：`F:\Codex\Workspace\TestDemo`（分支 `codex/ym-playable-levels`）
Unity：本机 **2022.3.62f1c1** 完成编译与构建；仓库 `ProjectSettings/ProjectVersion.txt` 保留组内的 **2022.3.62f2c1** 声明。

## 构建

- 命令：`Unity.exe -batchmode -quit -projectPath <项目> -executeMethod YesterdaysMe.Game.EditorTools.YmSetup.BuildWindows`
- 结果：`Succeeded`，0 error，1 warning；`Build/YesterdaysMe.exe`，约 69.6 MB。
- 摘要：`build-report.txt`（本目录）。

## 自动化自测

- 命令：`Build/YesterdaysMe.exe -batchmode -nographics -ymtest <结果 JSON>`
- 结果：**14/14 PASS**，见 `selftest.json`。
- 覆盖内容：
  - L1：初始桥收起；录像只在静止地面保存；影子压住 A；桥展开；**用 CharacterController 实际走过桥**（未跌落）；本人出口结算。
  - L4：门一关闭时实际挡住本人；录像保存；门一在 A 被压时开；门二在 A 被压时仍关；**本人实际进入凹室**；门二在 A 松开后开；**本人实际穿过门二**；出口结算。
- 说明：行走进阶使用 `PlayerActor.TestMove`，仍受门、桥、墙体的物理碰撞约束；不是只比较状态位。自测运行在无图形设备下，材质创建有 null 保护。

## 截图

窗口模式命令：`Build/YesterdaysMe.exe -ymshots <目录>`（1600×900）。本目录保留：

- `01-title.png`：标题画面。
- `02-l1-attempt.png`：L1 正式尝试，影子压住 A、缺口桥已展开。
- `03-l4-gate-one-open.png`：站在门一前，门楣绿灯、门一已升起，远处门二红条。
- `04-l4-gate-two-closed.png`：凹室内看门二，红灯表示仍关闭。
- `05-l1-overview.png`：L1 的 2.5D 全室总览（共同时间暂停）。

## 已知限制

- 单槽录像；多槽依赖、撤回、满槽提示未实现。
- 只有 L1、L4 两间房；镜光、推箱、移动平台、多段终关未做。
- 无音频；美术为灰盒方块与灯光。
- 截图是实际构建的运行画面，不是概念图；自动截图路径与门边取景为验证服务，玩家正常流程不受影响。
