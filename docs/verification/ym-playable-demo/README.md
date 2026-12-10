# 可玩灰盒 v0.3 · 验证记录

日期：2026-11-21（北京时间）
工程：`F:\Codex\Workspace\TestDemo`（分支 `Yiyan`）
Unity：本机 **2022.3.62f1c1** 完成编译与构建；仓库 `ProjectSettings/ProjectVersion.txt` 保留组内的 **2022.3.62f2c1** 声明。

## 构建

- 命令：`Unity.exe -batchmode -quit -projectPath <项目> -executeMethod YesterdaysMe.Game.EditorTools.YmSetup.BuildWindows`
- 结果：`Succeeded`，0 error，1 warning；`Build/YesterdaysMe.exe`，约 101.8 MB（含两个 FBX 人物模型）。
- 摘要：`build-report.txt`（本目录）。

## 自动化自测

- 命令：`Build/YesterdaysMe.exe -batchmode -ymtest <结果 JSON>`
- 结果：**17/17 PASS**，见 `selftest.json`。
- 覆盖内容：
  - L1：初始桥收起；录像只在静止地面保存；影子压住 A；桥展开；**用 CharacterController 实际走过桥**（未跌落）；本人出口结算。
  - L4：门一关闭时实际挡住本人；录像保存；门一在 A 被压时开；门二在 A 被压时仍关；**本人实际进入凹室**；门二在 A 松开后开；**本人实际穿过门二**；重量板初始无箱；**本人把货箱推到 W**；门三在 W 被压时开；出口结算。
- 说明：行走与推箱使用 `PlayerActor.TestMove` / 真实碰撞，仍受门、桥、墙体和货箱约束；不是只比较状态位。自测运行在无图形设备下，材质创建有 null 保护。

## 截图

窗口模式命令：`Build/YesterdaysMe.exe -ymshots <目录>`（1600×900）。本目录保留：

- `01-title.png`：标题画面。
- `02-l1-overview.png`：L1 的**固定斜侧 2.5D** 全室总览（共同时间暂停；高墙按剖面隐藏，保留 0.85 米墙裙；左侧可见二层控制廊桥，人物为 `ModelA`）。
- `03-l1-attempt.png`：L1 正式尝试，影子压住 A、缺口桥已展开。
- `04-l4-overview.png`：L4 的 2.5D 总览。
- `05-l4-attempt.png`：L4 门前与凹室。
- `06-l4-cargo.png`：L4 货箱区第一人称，可见管线、墙面板、货箱与前挂灯 viewmodel。

## 已知限制

- 人物与影子模型**没有骨骼**（单一静态网格），动作只有程序化朝向/呼吸/步幅与第一人称手部摆动，不是骨骼动画。
- 单槽录像；多槽依赖、撤回、满槽提示未实现。
- 只有 L1、L4 两间房；镜光、移动平台、多段终关未做。
- 无音频；美术为灰盒方块与灯光。
- 截图是实际构建的运行画面，不是概念图；自动截图路径为验证服务，玩家正常流程不受影响。
