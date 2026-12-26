# 余火天街 2.1 · 五渡引航

波塞冬章乙线的独立试玩。主线「最后一船」沿用 2.0 的两枚半印、密窖麦种和听铜阁。灯市油坊起步，沿琥珀色路标进盐饼坊，依次在烘炉和账房按 E，也可以先查账房。回到烘炉后取麦种，登梯越过屋脊，在听铜阁击退守钟人后按 E。结局按回车可继续探索 13 间内室、14 处旧记和未点亮的渡口。R 立即重开。局内奖励不写入正式存档。

## 这次去哪里

| 渡口 | 石台上的线索 | 点灯后的去向 |
| --- | --- | --- |
| 网匠渡 | 渔网与软木浮子 | 网匠拖出搁浅的船 |
| 盐牢暗渠 | 断开的镣铐和钥匙 | 囚船从暗闸驶出 |
| 东堤船坞 | 一对修好的桨 | 船匠完成出航准备 |
| 回流井 | 绳圈与水桶 | 井下的孩子收到信号 |
| 退水空坛 | 红帆与绑带 | 旧驳船借风离岸 |

- 按 M 打开城郭图，左键点紫色菱形，跟随紫色路标到灯台。击退当地守卫，走近后按 E。每处首次点亮可得一次祈愿。按 F 使用，持续 15 秒。敲钟时已点亮的灯数决定结局文字。选做支线不消耗主线物品。
- G 切换引路。选回「最后一船」可从支路返回当前目标。地图中 Tab 切换全城、街巷、屋脊，滚轮缩放，左键拖动，Home 复位，M 或 Esc 返回。
- WASD 移动，鼠标瞄准和攻击，空格闪避，Q 变形，Tab 换武器。C 暂停并打开人物近景，左键拖动或 A / D 转身，Tab 或 Q 预览不同武器。H 查看按键。V 远眺，减号与等号调整视距。Esc 暂停，暂停时回车退出。
- 建筑正面保持低墙剖面，楼梯按高度展开上层。石沿贴合临水断面和固定障碍，台阶与门洞留出道路。没有添加地面碰撞体。31 个哨位含 9 个新哨位，同时接战上限仍为 3。

## 导入乙线副本

使用 Unity 6000.7.0f1 和有原素材 GUID 的 A05 独立工程副本。依次导入[静态场景](../Poseidon-Study.unitypackage)和 [1.8 试玩场景](../Poseidon-Trial.unitypackage)。关闭编辑器，将本目录 Assets 连同 .meta 合入工程 Assets，覆盖 KiteWalk.cs。保留 KiteCombat、Combat 和 PoseidonKite。只使用这一版 Ember，无需叠加旧版本。以 Assets/KiteTrial.unity 为唯一启动场景，构建 Windows x64。

- EmberInteriors 和 EmberSight 在载入时确定街巷剖面。跨层切换有高度回差，建筑和阴影共用裁切平面。守卫接战和追击不再逐帧隐藏房屋。
- EmberEdges 用与角色相同的可行走地面和墙体布置石沿。EmberWharves 在已有石台上摆放物件。EmberHavens 读取五位守卫的击败状态，处理点灯和奖励。
- EmberWayfinding 用街巷节点、地面采样和高度连续性检测连接道路。目标变更或偏航时重算线路，城郭图和地面引导共用路径。战斗移动、命中和伤害仍由原 A05 模块处理。

## 复测

在可写的 Windows 试玩目录依次运行，等上一项自行退出后再运行下一项。图像检查需要显卡，结果输出到 Stills。稳定性检查另写入本地 TSV。以下参数只用于开发检查。

```powershell
foreach ($mode in 'teststreets','checkdemo','audittown','previewstreets','hudstreets','tourstreets') {
    $log = Join-Path $PWD "$mode.log"
    $p = Start-Process .\ApolloTrial.exe -ArgumentList "-batchmode -$mode -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile `"$log`"" -PassThru -Wait -WindowStyle Hidden
    if ($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern '^PASS B21' -Quiet)) { throw "$mode failed" }
}
```

路线检查区分分段步行、独立守灯战和从出生点连续操作的试玩。视野检查用相机前的深度测试矩形代替人物躯干，在指定路线上统计可见像素。稳定性检查统计视锥附近渲染组件显隐变化。两项都不覆盖任意站位、所有缩放档和显卡组合。二进制试玩包、存档、测试日志及截图留在本机。
