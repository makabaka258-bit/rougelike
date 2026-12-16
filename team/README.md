# 三人协作指南

新成员从[丙线 C01](丙.md)开始。当前分工以本页与 [AGENTS.md](../AGENTS.md) 为准。旧计划书和进度页里关于两人分工、引擎待定与新建空工程的段落属于早期记录。

| 线 | 负责什么 | 当前入口 |
| --- | --- | --- |
| [甲 A](甲.md) | 角色、武器、战斗输入、敌人、首领、神力反应与训练厅 HUD | [A04 波塞冬分支](https://github.com/makabaka258-bit/rougelike/tree/codex/a-poseidon) · [试玩](https://github.com/makabaka258-bit/rougelike/releases/tag/apollo-a04) |
| [乙 B](乙.md) | 房间、祝福与武器抽取、价格与扣款、解锁、结算与存档 | B01 两房间，验证清场、开门、死亡与去重 |
| [丙 C](丙.md) | 非战斗选择界面、导航、按钮状态与反馈 | [C01 开局选择分支](https://github.com/makabaka258-bit/rougelike/tree/codex/c-loadout) · [测试数据](examples/C01.json) |

分工时 A04 已在甲线发布，主线还没有 Unity 工程。丙的起点含 A04 和协作说明，C01 界面待开发。乙可继续 B01，用测试按钮模拟清场和阵亡。

## 第一次连接

新成员把这段发给自己的 Codex 即可。

> 我是丙，负责玩家选择界面。请克隆 https://github.com/makabaka258-bit/rougelike.git 的 codex/c-loadout 分支，已有专用克隆时先保护本地工作并复用。仅在我的专用克隆设置 git config --local rougelike.role C。打开仓库根目录，读取 AGENTS.md、team/README.md、team/丙.md 和 team/examples/C01.json，核实远端进度，然后开始 C01，完成首个可玩界面、验证与交接。先不推送。

也可手动执行以下命令，再用 Codex 打开 `rougelike-c` 根目录，发“开始 C01”。

```sh
git clone --branch codex/c-loadout https://github.com/makabaka258-bit/rougelike.git rougelike-c
cd rougelike-c
git config --local rougelike.role C
git config --local --get rougelike.role
```

已有干净克隆时先 `git fetch origin`。没有本地分支就用 `git switch --track origin/codex/c-loadout`，已有则用 `git switch codex/c-loadout` 并检查是否落后。甲乙的专用克隆仍分别配置 A、B。

公开仓库可以直接克隆。角色配置只帮助 Codex 选任务。向原仓库推送需要写权限，仓库所有者可在[协作者设置](https://github.com/makabaka258-bit/rougelike/settings/access)检查权限和邀请成员。各自聊天与未推送的修改不会自动同步。

## 开发工具与工程交接

Unity Hub 打开仓库里的 `Apollo`。A04 使用 Unity `6000.7.0f1`，以所在分支的 `Apollo/ProjectSettings/ProjectVersion.txt` 为准。模型工具用 Blender，界面先用占位资源。各线复用同一工程，维护独立测试场景，提交资源与对应的 `.meta`。

## 首次联调

| 方向 | 发出方提供什么 | 接收方怎么验证 |
| --- | --- | --- |
| 乙 → 丙 | 开局轮次、两把武器、已解锁神力、一位神及三项祝福 | 丙按原顺序展示，返回时不重新抽取。 |
| 丙 → 乙 | 同轮编号、武器 ID、按槽位排序的 0–3 个神力 ID、一个祝福 ID | 乙检查轮次、归属、数量与重复提交，回复接受或拒绝原因。丙展示结果，拒绝后可改选。 |
| 乙 → 甲 | 乙保存当局选择，将武器与携带神力放进房间请求，永久归还单独传递 | 甲从出生点进入，应用装备和神力。祝福效果另行联调。 |
| 甲 → 乙 | 甲发出带本局、房间和结算编号的战斗结果 | 乙按结算编号去重，清场开门或处理死亡。首胜写入归还记录。 |
| 丙 ↔ 乙 | 商店由乙报价，丙提交商品 ID 与换装意向 | 乙校验、扣款、保存解锁并通知甲换装，丙显示余额与结果。 |

丙用[样例](examples/C01.json)模拟乙，乙可独立用同一数据测试校验规则。接入时替换数据来源和提交回调。字段为首次联调提案，变更时同步样例与两侧测试。

## 日常交接

| 发给 Codex 的话 | 预期动作 |
| --- | --- |
| 同步进度 | 对照三线记录、远端分支、主线和开放 PR，区分本机与已推送内容。 |
| 开始本线下一项任务 | 优先复用未合并的任务分支，按任务页开发并验证。 |
| 交接进度 | 更新本线记录，列出测试结果、未验证项、依赖和下一步。 |
| 检查改动后推送本线分支并建草稿 PR | 只提交本次工作，写清入口与验收步骤，请另一人检查后再合并。 |

可以用 `git show origin/分支名:team/丙.md` 等命令查看已推送进度。只有合入主线的内容才随主线更新。发生冲突时保留两侧工作，先核对场景归属和接口，再处理冲突。
