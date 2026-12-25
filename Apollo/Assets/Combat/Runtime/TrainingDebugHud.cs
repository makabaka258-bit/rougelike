#if UNITY_EDITOR || DEBUG
using System;
using Apollo.Audio;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class TrainingHud
    {
        readonly string[] tabs={"角色与战斗","敌人与地图","波塞冬招式","神力试验","音频试听","战斗复盘"};
        readonly string[] formNames=ArsenalForm.Names;
        int armPage;
        readonly string[] powerNames={"降疫","琴律","净化"};
        readonly string[] soundNames={"镰刀挥击","双刀挥击","弓箭发射","琴弦拨奏","轻击命中","重击命中",
            "玩家受击","击败敌人","开始蓄力","蓄力完成","武器变形","闪避","敌人预警"};
        int tab, soundPage;
        static readonly string[] weaponSounds={
            "大剑 · 普攻","大剑 · 日陨","大剑 · 落闸","蛇腹剑 · 普攻","蛇腹剑 · 蛇缚","蛇腹剑 · 延昼",
            "剑盾 · 普攻","剑盾 · 日轮守护","剑盾 · 合壁","巨斧 · 普攻","巨斧 · 断岳","巨斧 · 开门",
            "双环刃 · 普攻","双环刃 · 双日回归","双环刃 · 分昼","轮刃 · 普攻","轮刃 · 烈日碾压","轮刃 · 合日",
            "长枪 · 普攻","长枪 · 贯星","长枪 · 一线","三节棍 · 普攻","三节棍 · 风暴领域","三节棍 · 折天",
            "拳套 · 普攻","拳套 · 百烈","拳套 · 裂铁","战锤 · 普攻","战锤 · 大地崩裂","战锤 · 铸山",
            "战扇 · 普攻","战扇 · 逆风","战扇 · 穿花","机械弩 · 普攻","机械弩 · 流星骤雨","机械弩 · 退羽",
        };
        bool confirmClear;
        float left, top;

        void DrawMetrics(TrainingTools t,float height,float scale)
        {
            if(t==null) return;
            string flags=(t.Hold?"暂停  F6 继续   F7 单步    ":"")+(t.Speed!=1?$"{t.Speed:0.##}×   ":"")+
                (t.Immortal?"无敌   ":"")+(t.Endless?"无限闪避   ":"")+(t.NoCooldown?"免冷却   ":"")+
                (t.Freeze?"敌方冻结   ":"")+(t.DamageScale!=1?$"伤害 ×{t.DamageScale:0.##}":"");
            if(flags!="")
            {
                RectFill(14,height-144,540,31,ink);
                Label(23,height-143,526,flags,Gold,15);
            }
            if(t.Stats)
            {
                RectFill(14,height-178,540,31,ink);
                Label(23,height-177,526,$"{t.Fps:0} FPS     {t.Seconds:0.0} 秒     DPS {t.Dps:0.0}     伤害 {t.Dealt}     承伤 {t.Taken}",Ice,16);
            }
            if(t.Drill>=0)
            {
                float x=Screen.width/scale/2-285;
                RectFill(x,80,570,43,ink);
                string goal=formNames[t.Drill]+" → "+formNames[t.Drill^1];
                var hero=hall.Room.Player;
                string tip=t.Passed ? "连段成功    R 再练" : hall.Room.Finished ? "未完成    R 重试" :
                    hero.Form.Model!=t.Drill ? "变形斩尚未命中    R 重试" :
                    hero.LinkWindow>0 && t.PromptLink ? $"按 Q 接变形斩    {hero.LinkWindow:0.00} 秒" :
                    "左键命中后按 Q，打中同一目标";
                Label(x,87,570,goal+"     /     "+tip,t.Passed?Ice:Gold,18,TextAnchor.MiddleCenter);
            }
            if(!t.Colliders) return;
            void Footprint(Transform actor,Color color)
            {
                var motor=actor.GetComponent<CharacterController>();
                if(!motor || !motor.enabled) return;
                for(int i=0;i<28;i++)
                {
                    var p=actor.position+Turn(Vector3.forward,i*360f/28)*motor.radius;
                    var point=hall.Room.view.WorldToScreenPoint(p);
                    if(point.z>0) RectFill(point.x/scale-1,height-point.y/scale-1,3,3,color);
                }
            }
            Footprint(hall.Room.Player.transform,Ice);
            foreach(var e in hall.Room.Enemies) if(e.Targetable) Footprint(e.transform,Rose);
        }

        void Caption(float x,float y,float width,string value,bool emphasis=false)
        {
            Label(left+x,top+y,width,value,emphasis?Ice:muted,emphasis?19:16);
        }

        bool Key(float x,float y,float width,string name,bool active=false,bool enabled=true)
        {
            var r=new Rect(left+x,top+y,width,39);
            var ev=Event.current;
            bool hot=enabled && r.Contains(ev.mousePosition);
            RectFill(r.x,r.y,width,39,!enabled?Hex("151E30"):hot?Gold:active?Hex("224656"):Hex("242F47"));
            if(active && enabled) RectFill(r.x,r.y,3,39,Ice);
            Label(r.x+3,r.y+6,width-6,name,!enabled?Hex("6E7B98"):hot?ink:active?Ice:White,16,TextAnchor.MiddleCenter);
            if(!hot || ev.type!=EventType.MouseDown || ev.button!=0) return false;
            GUI.FocusControl(null);
            ev.Use();
            return true;
        }

        void DrawTools(float w,float h,TrainingTools t)
        {
            var room=hall.Room;
            left=(w-1056)/2;
            top=(h-620)/2;
            RectFill(0,0,w,h,new Color(.012f,.022f,.052f,.84f));
            RectFill(left,top,1056,620,ink);
            RectFill(left,top,1056,3,Gold);
            RectFill(left+207,top+84,1,448,Hex("303C57"));
            Label(left+26,top+21,400,"训练庭   /   开发者调试",White,25);
            Label(left+384,top+25,464,modes[hall.Mode]+"    ·    "+(room.Finished?"已结束":hall.Survey?"地图暂停":t.Hold?"单步暂停":"面板暂停")+
                "    ·    F5 / Esc 关闭",Gold,17,TextAnchor.MiddleRight);
            if(Key(868,20,161,"关闭面板"))
            {
                confirmClear=false;
                t.Toggle();
                return;
            }
            RectFill(left+26,top+77,1003,1,Hex("303C57"));
            for(int i=0;i<tabs.Length;i++)
                if(Key(24,94+i*43,162,"0"+(i+1)+"    "+tabs[i],tab==i))
                {
                    tab=i;
                    confirmClear=false;
                    t.StopPreview();
                    t.Note="";
                }
            if(Key(24,358,162,"F8  重载并重开")) t.ReloadBalance();
            Caption(27,398,163,$"敌方存活    {t.Alive}");
            Caption(27,428,163,$"战斗    {t.Seconds:0.00} 秒");
            Caption(27,458,163,$"均伤 / 秒    {t.Dps:0.0}");
            if(Key(24,491,162,"重开当前试炼")) t.Retry();
            switch(tab)
            {
                case 0: DrawHeroTools(t); break;
                case 1: DrawMapTools(t); break;
                case 2: DrawBossTools(t); break;
                case 3: DrawPowerTools(t); break;
                case 4: DrawSoundTools(t); break;
                case 5: DrawReview(t); break;
            }
            RectFill(left+26,top+545,1003,1,Hex("303C57"));
            Caption(28,569,820,t.Note!=""?t.Note:"仅本次训练有效    ·    F6 暂停 / 继续    ·    F7 单步    ·    F8 重载数据并重开");
            if(Key(867,564,162,"恢复调试默认")) t.ResetOptions();
        }

        void DrawReview(TrainingTools t)
        {
            Caption(236,92,580,$"{t.Scenario}    /    输出 {t.Dealt}    承伤 {t.Taken}    击破 {t.Kills}    闪避 {t.Dodges}",true);
            if(Key(865,90,164,"固定当前对照")) t.Pin();
            Caption(236,130,790,$"神力施放 {t.Casts}    疫雾伤害 {t.WaterDamage}    琴律反制 {t.Counters}    反制伤害 {t.CounterDamage}");
            RectFill(left+236,top+166,793,32,Hex("20324A"));
            void Row(int y,string name,string attacks,string hits,string damage,string morphs,string links,string bonus)
            {
                Caption(248,y,125,name);
                Caption(383,y,96,attacks);
                Caption(486,y,96,hits);
                Caption(589,y,100,damage);
                Caption(692,y,97,morphs);
                Caption(795,y,96,links);
                Caption(898,y,130,bonus);
            }
            Row(167,"出手形态","出招","命中","总伤害","变形斩","连段","变形斩伤害");
            for(int i=armPage*4;i<armPage*4+4;i++)
            {
                var f=t.Totals(i);
                Row(200+(i%4)*29,formNames[i],f.attacks.ToString(),f.hits.ToString(),f.damage.ToString(),
                    f.morphs.ToString(),f.links.ToString(),f.morphDamage.ToString());
            }
            if(Key(236,315,170,$"换页 {armPage+1}/4  →")) armPage=(armPage+1)%4;
            Caption(420,320,605,"单靶练习    /    普攻命中，再用变形斩命中同一目标。");
            for(int i=armPage*4;i<armPage*4+4;i++)
                if(Key(236+(i%4)*201,360,190,formNames[i]+" → "+formNames[i^1],t.Drill==i))
                    t.PracticeLink(i);
            if(Key(236,410,256,"波塞冬  /  首战")) t.CompareBoss(false,false);
            if(Key(504,410,256,"复战  /  未带琴律")) t.CompareBoss(true,false);
            if(Key(772,410,256,"复战  /  携带琴律")) t.CompareBoss(true,true);
            Caption(236,462,795,"固定对照     /     "+(t.Baseline??"点击右上角保存当前统计，重开后可对比"));
            Caption(236,497,795,"命中按实际扣血次数计，连段每次变形斩至多计一次。变形斩伤害已计入总伤害。");
        }

        void DrawHeroTools(TrainingTools t)
        {
            var room=hall.Room;
            var hero=room.Player;
            bool live=!room.Finished;
            Caption(236,95,790,$"阿波罗     {hero.Life} / {GameData.Hero.maxHealth} HP      ·      {hero.Form.Name}      ·      闪避 {hero.Charges} / {GameData.Hero.charges}",true);
            if(Key(236,136,145,"无敌",t.Immortal)) t.Immortal=!t.Immortal;
            if(Key(393,136,145,"无限闪避",t.Endless))
            {
                t.Endless=!t.Endless;
                if(t.Endless) hero.RefillDash();
            }
            if(Key(550,136,153,"颂歌 / 神力免冷却",t.NoCooldown))
            {
                t.NoCooldown=!t.NoCooldown;
                if(t.NoCooldown) t.RefreshSkills();
            }
            if(Key(715,136,150,"冻结敌方行动",t.Freeze)) t.Freeze=!t.Freeze;
            if(Key(877,136,152,"补满生命",false,live)) t.SetHealth(GameData.Hero.maxHealth);
            Caption(236,196,118,"生命预设");
            int[] hp={1,25,50,75};
            for(int i=0;i<4;i++) if(Key(352+i*109,188,99,hp[i]+" HP",hero.Life==hp[i],live)) t.SetHealth(hp[i]);
            if(Key(788,188,118,"− 10",false,live)) t.SetHealth(hero.Life-10);
            if(Key(916,188,113,"+ 10",false,live)) t.SetHealth(hero.Life+10);
            if(Key(236,240,109,$"换页 {armPage+1}/4")) armPage=(armPage+1)%4;
            for(int i=armPage*4;i<armPage*4+4;i++) if(Key(352+172*(i%4),240,161,formNames[i],hero.Form.Model==i,live)) t.Equip(i);
            Caption(236,300,118,"输出倍率");
            float[] damage={.25f,.5f,1,2,5};
            for(int i=0;i<damage.Length;i++)
                if(Key(352+i*137,292,126,damage[i]+" ×",damage[i]==t.DamageScale)) t.DamageScale=damage[i];
            Caption(236,362,790,$"模拟时间     /     {t.Fps:0} FPS      ·      有效伤害 {t.Dealt}      ·      承伤 {t.Taken}",true);
            float[] rates={.1f,.25f,.5f,1};
            for(int i=0;i<4;i++) if(Key(236+i*117,403,106,rates[i]+" ×",rates[i]==t.Speed)) t.Speed=rates[i];
            if(Key(704,403,152,t.Hold?"F6  恢复运行":"F6  暂停模拟",t.Hold,!hall.Survey)) t.SetHold(!t.Hold);
            if(Key(868,403,161,"F7  单步 1/60 秒",false,live&&!hall.Survey)) t.Step();
            if(Key(236,459,185,"显示战斗统计",t.Stats)) t.Stats=!t.Stats;
            if(Key(433,459,185,"角色碰撞轮廓",t.Colliders)) t.Colliders=!t.Colliders;
            if(Key(630,459,185,"重置统计")) t.ResetStats();
            if(Key(827,459,202,"刷新技能与闪避",false,live)) { t.RefreshSkills(); hero.RefillDash(); }
            Caption(236,507,800,"冻结只停止敌人和首领行动，已发出的飞行物和地面效果仍会结算。");
        }

        void DrawMapTools(TrainingTools t)
        {
            var room=hall.Room;
            bool can=room.Duel==null && !room.Finished;
            Caption(236,95,790,$"普通敌人    /    最多同时存活 {GameData.Trial.cap} 名",true);
            if(Key(236,137,188,"＋ 近战追击者",false,can)) { t.AddEnemy(EnemyKind.Pursuer); confirmClear=false; }
            if(Key(437,137,188,"＋ 远程敌人",false,can)) { t.AddEnemy(EnemyKind.Oracle); confirmClear=false; }
            if(Key(638,137,188,"冻结敌方行动",t.Freeze)) t.Freeze=!t.Freeze;
            if(Key(839,137,190,confirmClear?"确认清空？":"清空普通敌人",false,can))
            {
                if(confirmClear) t.ClearEnemies();
                confirmClear=!confirmClear;
            }
            Caption(236,199,404,"九庭遗迹    /    种子 "+hall.Map.seed,true);
            Caption(236,246,410,"种子范围 1000 – 9999，载入会重开遗迹");
            GUI.SetNextControlName("ApolloSeed");
            var style=new GUIStyle(GUI.skin.textField) {font=font,fontSize=19,alignment=TextAnchor.MiddleCenter};
            t.Seed=GUI.TextField(new Rect(left+236,top+286,166,39),t.Seed,4,style);
            if(Key(414,286,200,"载入指定地图")) t.MapSeed(t.Seed);
            if(Key(236,341,166,"下一张地图")) t.MapSeed((hall.Map.seed==9999?1000:hall.Map.seed+1).ToString());
            if(Key(414,341,200,"返回出生点",false,hall.Mode==0 && can)) t.Teleport(room.Current.spawn);
            Caption(236,405,411,"点击右侧地图的可走地块传送。");
            Caption(236,440,411,"金色为玩家，红色为敌人。");
            Caption(236,475,411,hall.Mode==0?"清空后可先刷怪再关闭，避免立即清场。":"先载入地图进入遗迹，再使用传送。");
            const float unit=10;
            var area=new Rect(left+668,top+219,TrainingMap.W*unit,TrainingMap.H*unit);
            GUI.DrawTexture(area,hall.Map.chart);
            if(hall.Mode!=0) return;
            void Dot(Vector3 p,Color c) => RectFill(area.center.x+p.x*5-3,area.center.y-p.z*5-3,6,6,c);
            foreach(var e in room.Enemies) if(e.Life>0) Dot(e.transform.position,Rose);
            var ev=Event.current;
            if(ev.type==EventType.MouseDown && ev.button==0 && area.Contains(ev.mousePosition))
            {
                var offset=(ev.mousePosition-area.center)/unit;
                t.Teleport(new Vector3(Mathf.Round(offset.x)*2,0,-Mathf.Round(offset.y)*2));
                ev.Use();
            }
            Dot(room.Player.transform.position,Gold);
        }

        void DrawBossTools(TrainingTools t)
        {
            var room=hall.Room;
            var boss=room.Duel?.Boss;
            Caption(236,95,790,boss?$"波塞冬     {boss.Life} / {boss.MaxLife} HP    ·    {room.Duel.Caption}":"波塞冬    /    选择模式进入首领试炼",true);
            if(Key(236,138,180,"重开首战",!hall.Returned)) hall.TestBoss(false);
            if(Key(428,138,180,"重开复战",hall.Returned)) hall.TestBoss(true);
            if(Key(620,138,190,"无敌",t.Immortal)) t.Immortal=!t.Immortal;
            if(Key(822,138,207,"冻结敌方行动",t.Freeze)) t.Freeze=!t.Freeze;
            Caption(236,198,115,"首领生命");
            int[] choices={100,90,75,65,50,40,10};
            for(int i=0;i<choices.Length;i++)
                if(Key(345+99*i,191,89,choices[i]+"%",false,boss && !room.Finished)) t.BossHealth(choices[i]);
            Caption(236,250,800,"指定起手将重开本场，保留首领血量并解除敌方冻结。复战禁用琴律招式。");
            for(int i=0;i<17;i++)
            {
                var move=(PoseidonDuel.Move)i;
                bool allowed=!hall.Returned || move is not (PoseidonDuel.Move.Strings or PoseidonDuel.Move.Symphony);
                if(Key(236+i%4*201,290+i/4*49,190,PoseidonDuel.MoveLabel(move),false,allowed))
                {
                    t.PreviewMove(move);
                    return;
                }
            }
            Caption(445,493,583,"交响预览使用预置的水柱、震波和横扫。");
        }

        void DrawPowerTools(TrainingTools t)
        {
            var room=hall.Room;
            bool live=hall.Mode==2 && !room.Finished;
            Caption(236,95,790,"浅水试验    /    神力槽与水道反应",true);
            if(Key(236,138,239,"重开浅水试验")) hall.StartPractice(2);
            if(Key(488,138,250,"神力 / 颂歌免冷却",t.NoCooldown))
            {
                t.NoCooldown=!t.NoCooldown;
                if(t.NoCooldown) t.RefreshSkills();
            }
            if(Key(751,138,278,room.Split?"接通水道":"断开水道",room.Split,live)) room.ToggleChannel();
            Caption(236,204,790,"依次点击装入或卸下，数字键按加入顺序分配。只修改本次浅水试验。");
            for(int i=0;i<3;i++)
            {
                int n=Array.IndexOf(room.Current.powers,(Power)i);
                if(Key(236+i*269,247,255,(n>=0&&live?(n+1)+"    ":"＋  ")+powerNames[i],n>=0&&live,live)) t.TogglePower((Power)i);
            }
            Caption(236,314,790,"水道左侧    /    当前疫雾覆盖 "+room.FogCount+" 格",true);
            for(int i=0;i<3;i++)
            {
                int n=Array.IndexOf(room.Current.powers,(Power)i);
                if(Key(236+i*269,362,255,"施放"+powerNames[i],false,live && n>=0))
                {
                    t.Note=room.Cast(n,Vector3.left*4)?"施放成功":"施放失败，请检查冷却、净化区或疫雾前置";
                }
            }
            Caption(236,430,795,"先降疫，再用琴律传播，最后用净化清除一格。断流水道会隔断传播。");
            Caption(236,470,795,"重开后恢复默认三槽。波塞冬的归还状态与浅水试验相互独立。");
        }

        void DrawSoundTools(TrainingTools t)
        {
            var manager=hall.Room.Sound.Manager;
            Caption(236,95,790,"独立试听    /    沿用 F4 分组音量",true);
            if(Key(236,137,185,"停止试听")) t.StopPreview();
            Caption(443,144,580,"显示基础提示与已分配的素材，试听不会替换当前音乐。");
            int total=0;
            foreach(SoundId id in Enum.GetValues(typeof(SoundId)))
                if((int)id<soundNames.Length || manager.Has(id)) total++;
            int pages=Mathf.Max(1,(total+14)/15);
            soundPage=Mathf.Clamp(soundPage,0,pages-1);
            int index=0;
            foreach(SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                if((int)id>=soundNames.Length && !manager.Has(id)) continue;
                int i=index++-soundPage*15;
                if(i<0 || i>=15) continue;
                int weaponIndex=(int)id-(int)SoundId.GreatswordAttack;
                string title=(int)id<soundNames.Length?soundNames[(int)id]:
                    (uint)weaponIndex<weaponSounds.Length ? weaponSounds[weaponIndex] : id.ToString();
                if(Key(236+i%3*269,200+i/3*51,255,title,manager.Has(id))) t.Listen(id);
            }
            if(Key(236,474,153,"上一页",false,soundPage>0)) soundPage--;
            if(Key(401,474,153,"下一页",false,soundPage+1<pages)) soundPage++;
            Caption(586,481,441,$"第 {soundPage+1} / {pages} 页     ·     蓝色为已配置素材");
        }
    }
}
#endif
