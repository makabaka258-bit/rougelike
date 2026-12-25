# A08 游戏数值调整

日常改数值从 Unity 菜单 **Apollo → 游戏数值** 进入。12 张 UTF-8 CSV 共 1157 项。窗口和 [Balance 目录](Assets/Combat/Resources/Balance) 编辑的是同一份项目数据。使用 Git 协作时提交改动的表即可。新表要连同 Unity 生成的 .meta 一起提交。

## 第一次调试海神震怒

1. 打开 TrainingHall，选择 **Apollo → 游戏数值**，搜索“海神震怒”或 `Quake.startup`。
2. 将“三叉戟前摇”从 1.2 改到 1.6。勾选“仅改动”核对，点“校验并保存”。“撤回”只撤销该行未保存的编辑。
3. 已在播放时，点回 Game 窗口，按 **F8**。重载会使用原地图种子重开当前试炼、清除本场状态和统计、恢复表里的 F4 战斗参数，并停在 F5 面板。当前调试开关和音量偏好保留。未在播放时直接启动即可。
4. 在 F5 选“波塞冬招式”，指定“海神震怒”，关闭面板观察前摇。可用 F6 暂停、F7 单步。想恢复原值，把 1.6 改回 1.2，保存后再按 F8。

F4 用于临时比较。要让一个参数成为以后每次启动的初始值，请在数值窗口保存。音频事件的录音和单项音量继续使用 [音频管理](Audio.md)。

## Windows 开发版

解压整个开发包。打开与 Apollo.exe 同级的 `Balance` 文件夹，在 CSV **第二列 value** 修改数值。保持 UTF-8、英文逗号分隔、小数点为英文句点。保留第一行和所有编号，说明里用中文逗号。使用表格软件时按文本导入编号列，保存为 CSV UTF-8。

- 启动时自动读取外部表。运行时改好保存，再按 F8 或 F5 左下角“重载并重开”。重载失败会显示问题，原有数据和场景保留。修好后可以再试。
- 缺少某一整张外部表时使用对应的包内表。启动时如果某张外部表无效，整套回退到包内配置并记录原因。恢复出厂值可在退出后把外部 Balance 目录改名留作备份，再启动游戏。
- 修改开发包不会同步回 Unity。确定要采用的参数后，在项目窗口同步相应数值。重新构建到已有开发目录时保留外部表，建议每次构建到新目录。普通版只读取构建时打包的表，不读取外部改动。

## 到哪里改

| 文件 | 项数 | 例子 |
| --- | ---: | --- |
| [Hero](Assets/Combat/Resources/Balance/Hero.csv) | 64 | 生命、闪避、预输入、移动、步频、顿帧、震动、辅助瞄准 |
| [Arsenal](Assets/Combat/Resources/Balance/Arsenal.csv) | 523 | 十二种形态各四段普攻、特殊、切入变形斩的七项参数，以及格挡、转速、蓄力、回收、击杀特写等参数 |
| [Scythe](Assets/Combat/Resources/Balance/Scythe.csv) | 51 | 四段普通攻击、横扫、拉拽倍率、标记与引爆 |
| [SunBow](Assets/Combat/Resources/Balance/SunBow.csv) | 59 | 箭数、散射、巨箭蓄力、弹速、判定宽度 |
| [TwinBlades](Assets/Combat/Resources/Balance/TwinBlades.csv) | 48 | 横扫、突进长度、沿途伤害与击退 |
| [Lyre](Assets/Combat/Resources/Balance/Lyre.csv) | 57 | 索敌、音符、追踪、颂歌持续时间、冷却与三种效果 |
| [Enemies](Assets/Combat/Resources/Balance/Enemies.csv) | 32 | 普通敌人血量、前摇、移速、伤害、警戒、韧性与协同 |
| [World](Assets/Combat/Resources/Balance/World.csv) | 25 | 浅水三神力、地图桥宽、掩体、出生点、训练镜头 |
| [Tactics](Assets/Combat/Resources/Balance/Tactics.csv) | 31 | 波塞冬血量、韧性、反制、连招重复限制、五档选招权重 |
| [Normals](Assets/Combat/Resources/Balance/Normals.csv) | 140 | 首领九种普通招式、珊瑚和泡沫 |
| [Strong](Assets/Combat/Resources/Balance/Strong.csv) | 107 | 六种强力招式、巨浪缺口与回响、震波、水柱、触手及洪水 |
| [Harmony](Assets/Combat/Resources/Balance/Harmony.csv) | 20 | 神弦囚笼、诸神交响曲 |

## 调整时需要一起考虑的值

- 时间按秒，距离按米，速度按米每秒。角度保留正负方向。标注“距离平方”的参数要填半径的平方。倍率 1.15 表示放大到 115%，颂歌防御的受伤倍率 0.9 表示减伤 10%。
- 每种形态的 First 至 Fourth 是普攻一至四，Special 是特殊，Morph 是变形切入，Dash 是闪避攻击。windup、active、recovery 依次控制出招前、生效中和收招时间，F4 的全局手感倍率仍会生效。step 可为负，代表后撤。
- 弓箭伤害按每支箭算。满蓄力巨箭为 SunBowSpecial.damage 加 SunBow.bonus。镰刀特殊范围为 Scythe.reach 乘 Scythe.pullScale。琴的特殊攻击只施加增益。
- Boss 的 threshold 是允许出招的生命百分比上限，cooldown 从起手计时，duration 决定何时开始下一次选招。延长预警时也要检查 duration。权重按比例抽取，冷却、距离、连续出招限制及琴律归属仍参与筛选。固定开场和 F5 指定招式独立于普通抽选。首战与复战仍是单阶段。
- 只在允许范围内修改。某些参数组合会改变难度或让预警重叠。校验覆盖类型、主键、范围和关键时序约束，实战体验要在试炼中复核。

## 开发与验收

配置结构和允许范围见 [BalanceData.cs](Assets/Combat/Runtime/BalanceData.cs)，文件加载与组合校验见 [Balance.cs](Assets/Combat/Runtime/Balance.cs)。运行时读取强类型字段，加载时才解析表。新增数值要在结构里添加带 Range 的字段，并在对应 CSV 加同名编号，再让使用方读取它。新分表还需在 [BalanceEditor.cs](Assets/Combat/Editor/BalanceEditor.cs) 注册中文分类。构建前自动校验包内表。

编辑器菜单 **Apollo → Check A08 balance tables** 验证表结构和非法输入，**Check A08 reload in Play Mode** 用临时数据验证重载，会重开训练房。原有战斗检查使用首版平衡值作为验收基准，主动调整数值后需要同步评估相关断言。

本次覆盖现有玩法的主要可调数值。武器形态和招式行为、地图生成算法与网格架构、输入按键、模型和界面布局、提示文案、视觉细节与自动测试基准仍由代码或预制体管理。祝福评审稿未接入。
