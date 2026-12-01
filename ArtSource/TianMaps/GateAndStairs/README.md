# 终关补件 · 双面检修门与钢梯

在 Unity 打开 [Assets/TestFinalScene.unity](../../../Assets/TestFinalScene.unity) 即可查看组员合入后的终关。下面从左到右依次为二层第二道门的正面、背面，以及二层通往三层的钢梯。画面使用 Unity 编辑器中的临时检视灯光。

![门的两侧与楼梯全景](Unity-Doors-And-Stairs.jpg)

- [门和门框的 Blender 源文件](InspectionGate.blend) 包含独立门扇、两个侧框和门楣。两面都有观察窗、手轮、格栅和门框压边。四道门继承 [Door.prefab](../../../Assets/Prefab/Final/Door.prefab)，二层第二道门已拆开，四个部件直接挂在原场景对象上。
- [楼梯的 Blender 源文件](ServiceStair.blend) 包含 60 级折边钢踏步、两条侧梁和双侧扶手。场景对象位于 `Layer2/Stairs`。楼梯模型沿用原斜坡的碰撞体，首末级踏面的高度分别为约 11.30 米和 23.25 米。[踏步近景](Unity-StairDetail.jpg)
- 五个 FBX 在 [Unity 模型目录](../../../Assets/TianArt/Models)。`GateLeaf_TwoSided` 是活动门扇，`GateFrame_East`、`GateFrame_West` 和 `GateFrame_Header` 对应门框的三个固定部件。`ServiceStair_45deg` 对应楼梯。这些 FBX 的顶点按原占位物的缩放制作，重复放置整扇门可直接拖入 `Door.prefab`，复用楼梯可复制场景中的 `Stairs`。Blender 源文件使用米制尺寸。
