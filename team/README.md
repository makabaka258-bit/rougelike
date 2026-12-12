# 两台电脑怎样一起开发

用 GitHub 共享代码、设计和交接记录。各自的 Codex 读取同一个仓库里的 [AGENTS.md](../AGENTS.md)，再结合本机角色继续工作。需要另一人知道的决定，写进进度文件或拉取请求（PR）。仅在本机的聊天和未推送的编辑不会随 Git 同步。

## 第一次连接

1. 仓库所有者到 [GitHub 协作者设置](https://github.com/makabaka258-bit/rougelike/settings/access) 检查乙是否已有写权限。没有时用对方的 GitHub 用户名邀请，乙用自己的账号接受。公开仓库允许阅读，推送到同一仓库的分支需要写权限。
2. 乙把下面这段发给自己的 Codex。已克隆过就使用原目录。两人分别用 Codex 打开含有 `AGENTS.md` 和 `.git` 的仓库根目录。

> 请把 https://github.com/makabaka258-bit/rougelike.git 克隆到本机。如果已有这个仓库就复用它，不覆盖本地工作。在该仓库运行 git config --local rougelike.role B。阅读 AGENTS.md、team/甲.md、team/乙.md，然后按乙线同步进度，告诉我第一个可以独立做的任务。先不要初始化游戏工程。

3. 在各自电脑上只需设置一次角色。甲用 `git config --local rougelike.role A`，乙用 `git config --local rougelike.role B`。用 `git config --local --get rougelike.role` 核对。这个值是本项目给 Codex 的提示，只保存在当前克隆中，不影响 GitHub 权限。换电脑或重新克隆后再设置一次。

## 日常可以直接发给 Codex 的话

| 时机 | 可以直接复制的提示词 |
| --- | --- |
| 开工前 | 同步进度。检查远端主线、对方的任务分支和开放的 PR，读甲乙两份进度。告诉我哪些已合并、哪些不能依赖、我下一步能做什么。 |
| 开始任务 | 按本机角色开始下一项已确定的任务。若为新任务，从最新主线建立自己的任务分支。若已有未完成工作，先识别当前分支并接着做。 |
| 做到一半 | 更新我这条线的交接记录，写明做到哪里、怎么验证、卡在哪里。检查改动后提交并推送我的任务分支，创建或更新草稿 PR，暂不合并。 |
| 对方完成 | 检查对方的 PR，说明对我负责的模块有什么影响。先做代码审查和能运行的测试，给我一份本地结论。 |
| 合并之后 | 核实任务分支已合并且没有遗漏的本地修改，然后切回 main 并快进到最新版本。重新读取双方进度。 |

## 哪些进度对方看得见

| 状态 | 对方怎么知道 |
| --- | --- |
| 只在本机编辑或提交 | 另一台电脑还看不到。 |
| 已推送任务分支 | 对方可查看分支和草稿 PR。现在可以讨论，主线还未包含改动。 |
| 已合并到 main | 对方更新主线后就能使用。正在做任务时可以先看改动，保留自己的分支。 |

一项任务开一个短期分支。甲先用 `codex/a-movement`，乙先用 `codex/b-rooms`。完成后在 GitHub 的 PR 里写清改动和测试，另一人检查后再合并。甲更新[甲线进度](甲.md)，乙更新[乙线进度](乙.md)。同一个任务的后续提交推送到原分支即可。

## 首次联调

先选定引擎和版本，由一人创建空工程并合并。另一人更新主线，确认工程能在两台电脑上打开。之后甲做角色及战斗测试房，乙做房间入口与流程，避免同时改动主场景。

| 方向 | 暂定数据 | 可以怎样独立测试 |
| --- | --- | --- |
| 乙交给甲 | 房间编号、可走区域、出生点和敌人名单 | 甲用固定矩形房间验证角色出生、移动和碰撞。 |
| 甲交给乙 | 本局编号、房间编号、结算编号、是否清场、玩家是否阵亡、可选的首领编号 | 乙先用按钮模拟清场和阵亡，再用相同的结算编号重发，验证不会重复发奖。 |

第一次一起验收时，乙打开房间，甲的角色出现在给定位置。清场后乙负责开门，阵亡则回到第一关。后续再接入首领神力归还逻辑。消息名称和格式等引擎决定后再定。

## 遇到冲突

保留两个分支及未提交的工作，先让 Codex 列出冲突文件。角色和战斗由甲核对，关卡与存档由乙核对，共享数据格式一起确认。修改计划书时先改 [Markdown 版](../docs/README.md)，再由一人统一更新 Word 和 PDF。

参考 [Codex 项目说明](https://learn.chatgpt.com/docs/agent-configuration/agents-md)、[GitHub 分支协作流程](https://docs.github.com/zh/get-started/using-github/github-flow)和[邀请协作者](https://docs.github.com/zh/repositories/managing-your-repositorys-settings-and-features/repository-access-and-collaboration/inviting-collaborators-to-a-personal-repository)。
