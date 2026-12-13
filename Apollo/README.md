# 阿波罗 · 九庭遗迹

在 Unity Hub 添加仓库里的 `Apollo` 文件夹，使用 Unity 6000.7.0f1。打开 [TrainingHall.unity](Assets/Combat/TrainingHall.unity) 后按播放，点进 Game 窗口。编辑模式显示小测试庭，运行后默认生成九庭遗迹。占位模型全部由 Unity 方块组成，无需安装 Blender 插件。

## 先玩一局

按 WASD 开始，鼠标指向敌人，左键挥镰，看到蓝色月痕后按 Q 切弓，按住左键移动蓄力，松开射击引爆月痕。红色预警出现时按空格闪避。左上角细蓝条表示闪避恢复。Tab 快速切到双刀，连续命中攒音符，按 Q 合琴后左键释放音波。也可以靠近中央庭南侧蓝色祭坛按 E 换装。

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

## 复测

Unity 菜单 Apollo → Check Layouts 检查 1000 至 9999 的地图种子。进入 TrainingHall 播放后执行 Apollo → Check Training Hall in Play Mode 会重置当前试炼并运行战斗检查。Windows 构建可用 `Apollo.exe -batchmode -nographics -verifyTraining -logFile smoke.log` 自检，日志通过标记为 `PASS Apollo Player`。
