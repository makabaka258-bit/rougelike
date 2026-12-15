# 阿波罗 · 九庭遗迹

在 Unity Hub 添加仓库里的 `Apollo` 文件夹，使用 Unity 6000.7.0f1。打开 [TrainingHall.unity](Assets/Combat/TrainingHall.unity) 后按播放，点进 Game 窗口。编辑模式显示小测试庭，运行后默认生成九庭遗迹。占位模型全部由 Unity 方块组成，无需安装 Blender 插件。

[查看更新日志](../CHANGELOG.md)

## A03 战斗操作

WASD 移动，鼠标瞄准，左键点按或持续按住连打，右键特殊攻击。Q 单独按变形。近战普攻命中后可立刻接 Q，或在普攻收招期及收招后 0.56 秒内接 Q 触发变形斩。空格可以取消起手的前 44%、近战命中后的有效动作、蓄力和收招。空格与 Q 同时可用时优先闪避。两格蓝条显示剩余闪避与恢复进度。Tab 测试换装，或在中央庭南侧蓝色祭坛按 E。

### F4 实时调参

打开时暂停试炼。拖动滑块调整数值，再按 F4 或点继续试炼。设置保留到退出程序，可随时恢复默认。按 M 查看地图时也可以调参。

| 动作 | 建议体验 |
| --- | --- |
| 空格后接左键 | 闪避中预输入或结束后 0.16 秒内普攻，分别触发镰刀回旋、弓双射、双刀突进或琴追踪积音。 |
| 空格连按 | 闪避两次，每次耗一格，按顺序每 0.41 秒恢复一格。可穿过敌人。 |
| 长按左键后松开 | 持续攻击只在可出招时检查按住状态，新的单击可提前 0.17 秒输入。 |
| 群战 | 金色预警条提示时机，紫条显示敌方韧性损耗。命中时只有当前近战动作及受击者短暂停顿。 |

### 武器形态

| 形态 | 左键四段 | 右键特殊 | 从该形态接 Q |
| --- | --- | --- | --- |
| 镰刀 | 踏步横扫、回扫、转身大回环、踏进重劈。附加月痕 | 前方 174° 扇区群拉，半径 5.3，为普攻 2.65 的两倍 | 退步变弓，射出三支扇形箭引爆月痕 |
| 弓 | 单发、双发、扇射、重矢 | 按住蓄力，松开射出单支巨箭。1.6 秒蓄满，基础伤害从 35 提至 140，穿过路径上的敌人，碰墙停止 | 进身变镰大回旋 |
| 双刀 | 左切、右切、交叉斩、旋身斩。命中积音符 | 前冲 6 个单位穿斩，遇墙停止 | 合琴消耗音符，震开周围敌人 |
| 里拉琴 | 四段追踪音弹，第四段消耗音符增伤 | 随机增益，持续 15 秒，从生效时起冷却 20 秒 | 拆琴向前交叉斩 |

琴在 12 单位内选取最靠近鼠标落点且无遮挡的敌人，滚轮可切换，移动瞄准点可恢复自动选择。目标死亡后重新选取，已经发出的音弹不会改打其他目标。

颂歌等概率抽取防御 +10%、攻击 +15% 或攻速 +20%。原型将防御提升按承伤乘 0.9 计算，整数伤害取整。计时在地图暂停时冻结，换装保留，重建测试房间时清空。训练厅界面会显示剩余时间。

敌人起手时地面显示红色攻击边界和向外推进的金色提示。重击能打断普通敌人。第 7 项完美闪避暂未启用。

| 按键 | 试炼 |
| --- | --- |
| F1 | 九庭遗迹。15 个敌人，红点代表剩余敌人，金色为自己，蓝色为祭坛。M 暂停看地图，N 换一张。 |
| F2 | 潮汐守卫。看潮墙预警并躲开第二道回声。击败后按 R 再战，B 可手动切换归还记录并重启。 |
| F3 | 浅水。移动开始后，鼠标指向水格，1 降疫、2 琴律扩散、3 净化。T 切断或恢复中央水道。 |
| R | 重试当前模式，保留本次生成的地图。 |

测试中的首领、形态参数与神力效果均为提案。F2 的归还状态只在本次运行有效。没有写入正式存档。F1 的九座庭院是一张战斗地图，共同触发一次清场。

## 乙线接入

使用 [CombatRoom](Assets/Combat/Runtime/CombatRoom.cs) 和 [CombatContract](Assets/Combat/Runtime/CombatContract.cs)。在乙的独立场景空节点上挂 CombatRoom，指定正交摄像机 view、[玩家预制体](Assets/Combat/ApolloPlayer.prefab) 和 [方块材质](Assets/Combat/Palette/FFFFFF.mat)。保持节点坐标原点和单位缩放。场地为 XZ 平面，脚底 Y=0。静态墙体用 Default 层实体碰撞盒，角色用 Ignore Raycast 层。矩形 bounds 描述外围，岛内障碍由实体碰撞盒负责。乙的场景不用挂 TrainingHall 或 TrainingHud。

```csharp
// 在房间初始化时订阅一次，离开时取消订阅。以下 ID 仅用于本地测试。
room.Resolved += HandleCombatResult;
room.Begin(new RoomRequest {
    runId = "run-01", roomId = "shore", settlementId = "run-01-visit-02",
    bounds = new Rect(-11,-7,22,14), spawn = new Vector3(0,0,-3),
    health = 100, weapon = Weapon.Crescent,
    enemies = new[] { new EnemySpawn(EnemyKind.Pursuer, 0, 4) }
});
```

- 每次进入提供唯一的 settlementId、可行走的出生点和非空敌方名单。首领房指定 bossId、TideKeeper 和永久记录 powerReturned，独立于本局 powers。
- 甲在终局发送一次 CombatResult。乙按 settlementId 去重，接管生命、首胜、开门、死亡与持久化。重战传新的结算编号。
- 乙处理 E 键请求时订阅 Interacted，并自行校验距离和交易。购买成功且选择立即装备后调用 room.Player.Equip，保留生命。换神力调用 room.SetPowers，先由乙核验解锁。浅水传入边长 2 的水格中心数组。
- 测试地图的导航由 TrainingMap 提供，正式随机房间需联调乙的地形数据。没有正式神力解锁、祝福或商店逻辑。

## 扩展武器与输入

- [WeaponForms.cs](Assets/Combat/Runtime/WeaponForms.cs) 定义 IWeaponForm 和 WeaponForm。为一把新武器追加 Weapon 枚举值，在玩家预制体 forms 末尾追加两种模型。实现对应的形态类，通过 Model 关联模型索引。Chain 按顺序提供四段 Motion，分别配置前摇、有效期、后摇、挥动角度和踏步。Impact 每招只调用一次，变形斩由切换后的形态实现。
- 在第一次 Begin 前订阅 CombatRoom.ConfigureWeapons，在回调中调用 player.Register(武器编号, 形态一, 形态二)。训练厅的 Tab 和右键提示仍需在 TrainingHall、TrainingHud 添加对应的展示与选择。
- [CombatInput.cs](Assets/Combat/Runtime/CombatInput.cs) 提供 ICombatInput。将后续手柄适配器赋给 room.InputSource 即可统一控制移动、瞄准、普攻、特殊按下和松开、变形、闪避、换装、神力和切换目标。aim 是从玩家出发的世界坐标偏移，cycle 为 1 或 -1。测试房快捷键仍使用键盘。
- 播放时从 Apollo 菜单执行 Check weapon actions in Play Mode 可复测武器行为。会重置试炼。

## 复测

进入 TrainingHall 播放后，执行 Apollo → Check A03 feel in Play Mode。此项会重置当前试炼，请使用默认参数。新输入适配器可通过 attackDown 表达单次按下，attack 代表持续按住，stick 选择手柄辅助强度。

Unity 菜单 Apollo → Check Layouts 检查 1000 至 9999 的地图种子。进入 TrainingHall 播放后执行 Apollo → Check Training Hall in Play Mode 会重置当前试炼并运行战斗检查。Windows 构建可用 `Apollo.exe -batchmode -nographics -verifyTraining -logFile smoke.log` 自检，日志通过标记为 `PASS Apollo Player`。
