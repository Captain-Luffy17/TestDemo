# 《昨日的我》八页 UI 自检与交互音效交接

2026-12-09 · Unity 2022.3.62f2c1 · `Assets/TestFinalScene.unity` · 本地工作树 `yiyan-tian-ui`

在「设置 → 信号干扰强度」依次点击，可从正常切到关、低，再回到正常。首次启动默认正常。关会立即结束随机或开页干扰，并停止其调度。低使用正常档的 45% 波形、错行、附加色差、亮度变化与扫条强度。常驻录像底噪和主动切页的崩解单独保留。偏好键为 `MistUI.SignalStrength`，旧存档无需迁移。可在 `YesterdayUI.prefab → 06 Settings → SignalStrength · 信号干扰强度` 编辑该按钮。

## 逐页核对

|页面|干扰已接|无矩形|字体等宽|12fps 动效|焦点可见|
|---|---|---|---|---|---|
|标题|通过|无可见面板，水塔与雾保留|IBM Plex Mono，中文思源黑体 Regular|标题出入场及撕裂通过，背景雾连续|进入游戏，子菜单可用方向键展开|
|局内 HUD|通过|功能例外，9 槽、双手框、R/F 键框|主读数等宽，混排旧 Text 的英文和数字有例外|页面与提示转场通过，计时、进度、对白打字各按原节奏|选中槽有光标，HUD 没有菜单按钮焦点|
|暂停|通过|无可见面板，保留 REC 点|时间码用等宽，中文用思源黑体|进出场通过，REC 点另按原周期闪烁|默认「继续游戏」|
|背包|通过|功能例外，30 个背包格、2 个手槽|Field Mono 配中文回退|出入场通过，拖拽跟随指针|返回键有键盘焦点，格子有鼠标高亮，格子无键盘导航|
|操作手册|通过|旧纸面、暗面与分隔线的 Image 已禁用|英文标题等宽，中英混排操作说明仍用思源黑体|通过|默认「返回」|
|设置|通过|无可见面板和按钮底色|英文标题等宽，语言和百分比混排仍用思源黑体|通过|默认「音量」，可移动到强度按钮|
|退出确认|通过|无可见面板和按钮底色|英文标题等宽，中文用思源黑体|通过|默认「留下」|
|片尾|通过|无可见面板，保留场景与暮色遮罩|中文思源黑体，本页无独立英文读数|通过，回标题前有退场|默认「回到标题」|

「干扰已接」由 Play Mode 核对当前根节点、激活页数量、订阅集合成员与数量。「无矩形」检查可见 UI 形状，透明的点击区域和全屏场景背景单列。字体结论来自组件和字体资产引用。12fps 指转场使用无缩放时间按每秒 12 拍取样，未测低性能机器上的呈现帧率。七个有菜单按钮的页面，实测选中、失焦、再选中时标签 alpha 为 1、0.76、1。选择测试由 EventSystem 驱动。

## 崩解与生命周期

- `Signal/UISignalPage.cs` 在 OnEnable 注册，在 OnDisable 注销。`Signal/UIInterference.cs` 管理当前订阅者、强度、临时画面和局部区域。
- `Signal/DissolveSignal.cs` 提供唯一的页面转场时钟。`Signal/DissolveSignal.cginc` 是横带位移与三重噪声侵蚀的公共实现。`WaveDistort.shader` 采样页面和局部图层。`TitleSignalTear.shader` 使用同一份函数处理标题字形，保留专用文字遮罩、尘屑与 2.2 秒演出。
- 八页进入和离开、暂停余像、背包开关、标题子菜单、对白、录制提示、视角准星、交互提示、信标提示和背包详情刻度都使用同一崩解家族。数字换值、文字逐字打印、指针跟随、选中反馈、灯点闪烁是状态反馈。世界内残影、光路及碰撞不属于界面转场。

## 交互音效调用清单

以下路径均相对于 `Assets/MistUI/`。所有调用汇入 `Signal/UIAudio.cs → UIAudio.Play(UICue)`。该接口为空实现，当前不会播放声音。

|动作|调用脚本与方法|占位事件|
|---|---|---|
|按钮获取键盘焦点或鼠标进入|`Signal/UIFocus.cs` 的 OnSelect、OnPointerEnter|Focus|
|鼠标进入物品格|`BagTape/BagCell.cs` 的 OnPointerEnter|Focus|
|进入游戏、标题开始撕裂、标题演出结束|`Scripts/MistInterface.cs` 的 Enter；`TitleTape/TapeTitlePage.cs` 的 PlaySnapBegin、PlaySnapEnd|Enter、SnapBegin、SnapEnd|
|打开暂停、背包、操作手册、设置、退出确认；在信标按 Enter 查看片尾|`Scripts/MistInterface.cs` 的 Pause、Bag、Guide、Settings、QuitDialog、Update|Open|
|返回上页、继续游戏、取消退出、关背包|同上，Back|Back|
|调音量、界面动态、信号强度|同上，Volume、ToggleMotion、CycleSignalStrength|Adjust|
|切换对白语言、补全或推进独白|`Dialogue/DialogueDirector.cs` 的 ToggleLanguage、Advance|Adjust、Advance|
|物品格点击、卸回背包、背包满|`BagTape/BagPage.cs` 的 Click|Inspect、Unequip、Full|
|开始拖动、成功装备、装备失败或取消拖动|同上，StartDrag、DropOn、StopDrag|Drag、Equip、CancelDrag|
|切换视角、更换残影槽、开始录制、结束录制|`FieldTape/FieldTapePage.cs` 的 Display，读取实际状态变化|View、Slot、Record、SaveRecording|
|开始重播残影|`Dialogue/DialogueDirector.cs` 的 Watch，收到 GhostPlayback.Started 后调用|Playback|
|确认退出、片尾返回标题|`Scripts/MistInterface.cs` 的 Leave，由 QuitGame 或 Home 进入|ConfirmExit、Home|

## 实测记录

在正式工程独立启动 Unity Play Mode，从标题调用进入、轮转全部八页、快速往返打开菜单，测试当前只有一个页面订阅。通过设置页 prefab 的实际 Button 回调验证三个档位、当帧取消和重新开页。经过片尾的正常退场和场景重载后检查低档恢复。背包关闭返回 HUD，短时间反向显隐的控件恢复可见。两个共用崩解的 shader 均经当前图形设备编译和支持检查。日志见同目录 `八页UI自检-运行记录.txt`。未执行整局解谜通关或最终退出应用的手动测试。
