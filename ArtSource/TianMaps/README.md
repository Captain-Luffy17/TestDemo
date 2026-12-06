# 《昨日的我》｜庭院与终关的工业设施场景

![终关一层装载区的 Unity 实拍](Previews/Unity-ReceivingBay.jpg)

这里是 `Tian` 分支两张白盒地图对应的美术版。Unity 工程从仓库根目录打开，然后在 Project 窗口打开下表对应的场景。两份 Blender 总场景使用相对路径引用 `Modules/`，给组员复制文件时请一起保留这个目录。单独修改箱子、门或镜架可以直接打开对应的小文件。

| 地图 | Unity 入口 | Blender 总场景 | 看图 |
| --- | --- | --- | --- |
| 引导关 · 检修庭院 | [TestScence_Art.unity](../../Assets/TianArt/Scenes/TestScence_Art.unity) | [TestScence.blend](TestScence.blend) | [庭院全景](Previews/Courtyard.jpg) · [压力板近景](Previews/EchoSwitch.jpg) |
| 终关 · 三层设施 | [TestFinalScene_Art.unity](../../Assets/TianArt/Scenes/TestFinalScene_Art.unity) | [TestFinalScene.blend](TestFinalScene.blend) | [Unity 三层总览](Previews/Unity-Tower.jpg) · [Unity 装载区](Previews/Unity-ReceivingBay.jpg) |

## 地图里有什么

| 原图区域 | 对应建模与读图方式 |
| --- | --- |
| 引导关：主廊、折返处与后景侧廊 | 八段原平台分别适配长度与朝向。侧廊和连接段另用两个模块。平台边沿和接缝帮助从斜侧面看清前后距离。原压力板换成带边框的踏面，滑桥与固定步道用不同结构。出口触发区中央放置可见出口标记。 |
| 终关一层：装载与取光 | 两块原地面承载货箱、手电、两个灯座、两个接收器、独立镜面、两块升降台，以及一组按钮和桥。背墙布置管道、吊灯、钢柜和局部破损。实际可拾取或可踩的位置以白盒原物件为准。 |
| 终关二层：门厅与镜架 | 两块地面、两道门、斜坡、桥、按钮和升降台。门框立柱、门楣和活动门扇分件。两套镜架与接收器共用空间，各自保留子件，可分别挂旋转和受光逻辑。 |
| 终关三层：连续闸门 | 一块主地面、三道门、灯座、接收器及终点标记。每道门楣有暖灯，从总览可以数出门的位置。斜坡保留原图朝向。 |

两张原图共扫描 101 个层级对象。引导关 31 个，其中 13 个对应模型，另放置 23 处装饰。终关 70 个，其中 50 个对应模型，另放置 29 处装饰。49 个模块包含按原图长度制作的地板、立柱等尺寸变体。[逐物件清单（位置、尺寸、组件与模型名）](地图物件清单.csv) · [所有模型的摆放坐标与旋转](Placement.json)

## 修改哪份文件

| 要改的东西 | 找这些模型 |
| --- | --- |
| 廊道、地面、坡道、支撑 | `Gallery`、`BayFloor`、`Incline`、`Pier` |
| 踏板、按钮、滑桥、升降台 | `EchoPlate`、`CallButton`、`SlidingBridge`、`ServiceBridge`、`LiftDeck` |
| 镜子、镜架、接收器、手电、灯座 | `MirrorGlass`、`MirrorYoke`、`PairedCell`、`OpticHead`、`OpticGantry`、`HandLamp`、`LampDock`；带 `Mast` 的文件配合高处安装 |
| 门框、门楣、门扇、出口 | `Bulkhead`、`Lintel`、`Shutter`、`ExitBeacon` |
| 货箱与工业布景 | `Cargo`、`ServiceBay`；可在对应 `.blend` 中分别编辑墙板、管道、吊灯和杂物 |

独立源文件在 [Modules](Modules)，Unity 引用 [Models 中的 FBX](../../Assets/TianArt/Models)、[24 个材质](../../Assets/TianArt/Materials) 和[贴图](../../Assets/TianArt/Textures)。要换活动物件的外形，先在场景层级找到原门、桥、按键等物件，展开 `Art - 模型名`，只替换其下的模型。原物件保留碰撞体、触发器和脚本引用；美术子节点跟随原物件移动。替换同一 FBX 时保留原 `.meta`、模型原点与坐标轴。纯装饰集中在 `Tian - Set dressing`。

## 机关联调时需要确认的原图位置

- 两组 `Receipter&Mirror` 的接收器和镜架中心重合。当前按一台组合设备建模，接收头和镜架可分别选中。联调时可在原接收器上定义受光方向。
- 两个高位接收器中心距世界零点约 27.5 米和 50.8 米。为保留原光路的几何关系，模型沿用该高度并增加细支架。最高处在当前 Unity 总览画幅顶部之外，可在 Scene 视图选中对应物件按 `F` 定位。
- `Layer2/LighterPlace` 与 `Layer2/Door/Door` 的中心重合。当前沿用原图的朝向和层级，灯座与活动门扇各自独立。请关卡作者确认灯座朝门的哪一面、开门时是否应随门移动，再决定是否挪位或改父节点。

## 预览与验证范围

![终关 Unity 正交总览](Previews/Unity-Tower.jpg)

[Blender 三层全景](Previews/Tower.jpg) · [装载区](Previews/ReceivingBay.jpg) · [二层门厅](Previews/GateHall.jpg) · [三层闸门](Previews/FinalGate.jpg)。以 `Unity-` 开头的两张图片来自 Unity 相机，其余六张来自 Blender Cycles。两套渲染器的照明与材质表现有差异。

原图依据为 `main` 的 `50d8fcd`，与本次开发起点 `Tian` 的 `377d9ed` 文件树一致。两份美术版均在独立的 Unity 2022.3.62f1c1 验证工程重新打开，仓库标注版本为 2022.3.62f2c1。已检查 36 / 79 处摆放、FBX 朝向与材质引用、缺失脚本，以及引导关和终关各自沿用的 20 / 50 个碰撞体。终关原型提供机关的位置与空间关系，镜面反射、残影时序和五道门的可玩流程仍待玩法联调与通关验收。
