# 余火天街 2.0 · 最后一船

这是乙线独立试玩，在本地 1.9 基础上继续打磨。玩家从灯市油坊出发，在盐饼坊的烘炉和账房找两枚半印，取走密窖中的麦种，从修桨间外登梯，经余火天街前往听铜阁。击退阁上的守卫后到钟下按 E。结局按回车可留在城里，继续探索 13 间内室和 14 处旧记。按 R 会立即另开一局。

## 试玩

- WASD 按画面方向移动，鼠标瞄准，左右键攻击，空格闪避。Q 在当前武器组内变形，Tab 换武器组。
- E 调查或重读，F 消耗一次祈愿。G 在任务和三条游览路线及隐藏引路间切换。H 查看操作。
- C 暂停并打开人物近景，左键拖动或 A / D 转身，滚轮缩放，Tab 或 Q 预览四种武器。C 或 Esc 返回。预览不会改变战斗装备。
- M 暂停并打开城郭图，Tab 切换全城、街巷、屋脊。滚轮缩放，左键拖动，悬停查看地点，Home 复位。M 或 Esc 返回。
- 减号拉远，等号或小键盘加号拉近，按住 V 远眺。V 和 H 均不会暂停战斗。Esc 关闭当前界面或暂停，暂停时回车退出。

## 导入

使用 Unity 6000.7.0f1 和带原素材 GUID 的独立 A05 项目副本。依次导入 [静态场景](../Poseidon-Study.unitypackage) 与 [1.8 试玩场景](../Poseidon-Trial.unitypackage)。关闭 Unity，把本目录 Assets 连同所有 .meta 合入副本的 Assets，更新 KiteWalk.cs，保留原来的 KiteCombat、Combat 和 PoseidonKite。本目录包含完整覆盖层，直接在 1.8 上应用即可。用 Assets/KiteTrial.unity 作为唯一启动场景，构建 Windows x64。

- 本版沿用水平 1.6 倍地图、93 个重建斜面、22 个哨位和 A05 的战斗判定。所有新增内容局限于独立试玩。没有改原场景、两份导入包、主工程和甲线脚本，不读写正式存档。
- EmberInteriors 以房间、平台、楼梯为单位切换前景与低墙，保留门洞、地板和物理碰撞。EmberSight 只在视线命中时暂时收起前景物件。近景不使用跟随角色的圆形透明区域。短时战斗预警、变形反馈与脚下接触阴影保留。
- EmberCast、EmberChisel、EmberSculpt、EmberPose 根据角色状态生成并驱动共享网格。武器的实际命中、伤害、硬直仍由 KiteCombat 控制。EmberJourney 只处理当前试玩的任务、界面与结局。

## 复测

在独立版目录运行以下命令。预览和界面模式会将核对用图片放入 Stills。测试模式会自行结束。

```powershell
.\ApolloTrial.exe -batchmode -teststreets -logFile "$PWD\checks.log"
.\ApolloTrial.exe -batchmode -checkdemo -logFile "$PWD\journey.log"
.\ApolloTrial.exe -batchmode -tourstreets -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$PWD\tour.log"
.\ApolloTrial.exe -batchmode -previewstreets -logFile "$PWD\views.log"
.\ApolloTrial.exe -batchmode -hudstreets -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$PWD\hud.log"
```

- 关闭刷怪后往返 36,264 步。独立测试 22 个哨位各 8 个方向，176 次闪避均在 9 帧内位移超过 3.14 米并落地。另查跨层隔伤、上下梯追击、死亡与重开。
- 任务自动试玩从出生点向正常输入通道送入移动、瞄准、攻击和互动，不强杀敌人、不传送、不补血。分别以 30 和 60 次输入每秒打通，均击退 7 人，剩 76 点生命。另查无敌人时仍不能绕过守钟条件、逆序拿印、结局后行动与重开。界面模式中的结算画面只用于排版，成绩以任务试玩为准。
- 按不超过 0.6 米的间距检查 14 条街道和楼层路线、13 间内室的进出路线以及密窖。共 3,406 帧。深度测试的 0.72 × 1.12 米矩形替代躯干，在 640 × 360 的画面中逐帧检查，低于 238 个像素视为未通过。已修正旧版 RGB24 按四字节读取的错误，旧计数与本版不可横比。
- 界面与场景都由实际游戏相机绘制。界面模式检查人物预览后的位置、武器、计时以及日弓蓄力和释放。全程渲染模式以固定 60 Hz 模拟，记录场景、人物与界面的离屏循环耗时，包含 CPU 和图形提交，不含窗口显示、垂直同步，不等于实际游玩帧率。
- 以上检查不覆盖任意角落、全部敌人围攻、所有分辨率或每个动作的完整轮廓。正式主线、永久归还、跨局奖励和首领关尚未在此试玩中联调。
