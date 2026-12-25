using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    [RequireComponent(typeof(TrainingHall))]
    public sealed partial class TrainingHud : MonoBehaviour
    {
        TrainingHall hall;
        GUIStyle text;
        Font font;
        readonly Color ink = Hex("0C1020"), muted = Hex("ADB8D4");
        static readonly string[] modes = { "九庭遗迹", "波塞冬", "浅水试验" };

        void Awake()
        {
            hall = GetComponent<TrainingHall>();
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"}, 24);
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
        }

        void RectFill(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(float x, float y, float w, string value, Color color, int size = 19,
                   TextAnchor align = TextAnchor.MiddleLeft)
        {
            text.fontSize = size;
            text.normal.textColor = color;
            text.alignment = align;
            GUI.Label(new Rect(x,y,w,size + 10), value, text);
        }

        void DrawMap(float w, float h)
        {
            bool full = hall.Survey;
            float unit = full ? 19 : 5;
            float width = unit * TrainingMap.W, height = unit * TrainingMap.H;
            float left = full ? (w-width)/2 : w-width-20;
            float top = full ? (h-height)/2 : 83;
            RectFill(left-5,top-5,width+10,height+10,ink);
            GUI.DrawTexture(new Rect(left,top,width,height),hall.Map.chart);
            void Dot(Vector3 pos, float size, Color color)
            {
                float x=left+width/2+pos.x*unit*.5f;
                float y=top+height/2-pos.z*unit*.5f;
                RectFill(x-size/2,y-size/2,size,size,color);
            }
            Dot(new Vector3(0,0,-5.8f),full ? 13 : 5,Ice);
            foreach (var e in hall.Room.Enemies)
                if (e.Life>0) Dot(e.transform.position,full ? 11 : 5,Rose);
            Dot(hall.Room.Player.transform.position,full ? 16 : 8,Gold);
            if (full)
            {
                RectFill(left-5,top+height,width+10,38,ink);
                Label(left,top+height+4,width,"金色  阿波罗      红色  敌人      蓝色  祭坛      M  返回",Gold,18,TextAnchor.MiddleCenter);
            }
        }

        void OnGUI()
        {
            if (!hall.Room || !hall.Room.Player) return;
            bool debugOpen=false;
#if UNITY_EDITOR || DEBUG
            debugOpen=hall.Room.Tools?.Open==true;
#endif
            if(!hall.TuningOpen && !debugOpen && Event.current.type!=EventType.Repaint) return;
            text ??= new GUIStyle(GUI.skin.label) { font = font, wordWrap = false, clipping = TextClipping.Clip };
            var room = hall.Room;
            var hero = room.Player;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = Screen.width / scale, h = Screen.height / scale;
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
#if UNITY_EDITOR || DEBUG
            if(debugOpen)
            {
                DrawTools(w,h,room.Tools);
                GUI.matrix=prev;
                return;
            }
#endif
            if (hall.TuningOpen && Event.current.type!=EventType.Repaint)
            {
                DrawPanel(w,h);
                GUI.matrix=prev;
                return;
            }
            if(hero.Form.Tracking && !hall.Survey)
            {
                var center=hero.transform.position;
                for(int i=0;i<128;i++)
                {
                    var edge=center+Turn(Vector3.forward,i*360f/128)*TargetSelector.Range;
                    var point=room.view.WorldToScreenPoint(edge);
                    float x=point.x/scale,y=h-point.y/scale;
                    if(x>0 && x<w && y>67 && y<h-51) RectFill(x-2,y-2,4,4,Ice);
                }
            }
            int remaining = 0;
            foreach (var enemy in room.Enemies)
            {
                if (!enemy.Targetable || enemy.Kind==EnemyKind.Bubble) continue;
                remaining++;
                var p = room.view.WorldToScreenPoint(enemy.transform.position + Vector3.up * (enemy.Boss ? 3.4f : 2.1f));
                float x = p.x / scale, y = h - p.y / scale - 15;
                float width = enemy.Boss ? 138 : 54;
                RectFill(x-width/2-2,y-2,width+4,9,ink);
                RectFill(x-width/2,y,width * enemy.Life / enemy.MaxLife,5, enemy.Marked ? Ice : Rose);
                if(enemy.Poise>0) RectFill(x-width/2,y-6,width*enemy.Poise,2,Purple);
                if(enemy.Broken) Label(x-45,y-35,90,"破韧",Gold,16,TextAnchor.MiddleCenter);
                if (enemy.WindingUp)
                {
                    RectFill(x-width/2,y+8,width*enemy.Warning,3,Gold);
                    Label(x-40,y-35,80,"!",Rose,26,TextAnchor.MiddleCenter);
                }
                if (enemy==hero.Target)
                {
                    Label(x-48,y-30,96,"锁定",Ice,16,TextAnchor.MiddleCenter);
                    RectFill(x-width/2-7,y-5,3,15,Ice);
                    RectFill(x+width/2+4,y-5,3,15,Ice);
                }
            }

            if (hall.Mode == 0) DrawMap(w,h);
            if(!hall.Survey)
                foreach(var e in room.Enemies)
                    if(e.Life>0 && e.WindingUp)
                        EdgeAlert(room.view.WorldToScreenPoint(e.transform.position),w,h,scale);
            RectFill(0,0,w,67,ink);
            RectFill(28,15,4,37,Gold);
            Label(45,6,195,"阿波罗   /   " + hero.Life + " HP", White,20);
            RectFill(46,41,190,7,Hex("332B44"));
            RectFill(46,41,190f * hero.Life / GameData.Hero.maxHealth,7,Gold);
            float bar=194f/GameData.Hero.charges;
            for(int i=0;i<GameData.Hero.charges;i++)
            {
                float fill=i<hero.Charges ? 1 : i==hero.Charges ? hero.DashReady : 0;
                RectFill(46+i*bar,53,(bar-4),5,Hex("22324B"));
                RectFill(46+i*bar,53,(bar-4)*fill,5,Ice);
            }
            string state = hero.Phase switch
            {
                AttackPhase.Charging=>"蓄力 "+Mathf.RoundToInt(hero.Charge*100)+"%",
                AttackPhase.Windup=>"起手", AttackPhase.Active=>"出招",
                AttackPhase.Recovery=>"收招 · 可闪避", _=>"就绪"
            };
            if(hero.Guarding) state="举盾中";
            string action = hero.Phase!=AttackPhase.Ready && hero.Action==Strike.Dash ? "闪避击" :
                hero.Phase!=AttackPhase.Ready && hero.Action==Strike.Morph ? "变形斩" :
                hero.Stage>0 ? hero.Stage+" / 4" : "";
            Label(262,7,214,hero.Form.Name+"   "+action,Gold,21);
            Label(262,34,213,state+hero.Resource,muted,15);
            if (hall.Mode == 1 && room.Duel != null)
            {
                var duel=room.Duel;
                var boss=duel.Boss;
                int hp=Mathf.CeilToInt(100f*boss.Life/boss.MaxLife);
                Label(0,3,w,"波塞冬 "+hp+"%    /    "+duel.Caption,White,21,TextAnchor.MiddleCenter);
                RectFill(w/2-157,37,314,9,Hex("332B44"));
                RectFill(w/2-157,37,314f*boss.Life/boss.MaxLife,9,Ice);
                RectFill(w/2-157,50,314f*boss.Poise,3,Purple);
                if(!room.Finished)
                {
                    RectFill(w/2-182,67,364,33,ink);
                    string hint=duel.QuakeCharge>0?"震波蓄力 · 圆环收拢后向外爆发":duel.Hint;
                    if(duel.Recovering) hint="大招收势 · 趁机反击";
                    if(duel.Slowed)
                    {
                        RectFill(14,128,152,32,ink);
                        Label(22,129,140,$"泡沫减速 {1-GameData.Bubbles.factor:0%}",Ice,16);
                    }
                    Label(0,68,w,duel.Rooted?"束缚中 · 空格挣脱":hint,Gold,17,TextAnchor.MiddleCenter);
                    if(duel.QuakeCharge>0)
                    {
                        RectFill(w/2-182,100,364,5,ink);
                        RectFill(w/2-182,100,364*duel.QuakeCharge,5,duel.QuakeCharge>.82f?White:Ice);
                    }
                    if(hall.Returned && hall.HarmonyEquipped)
                    {
                        string counter=duel.Cooldown>0?"冷却 "+duel.Cooldown.ToString("0.0")+" 秒":
                            duel.Answer!=""?duel.Answer:"等待海潮";
                        RectFill(w-270,h-98,256,34,ink);
                        Label(w-270,h-96,256,"1    琴律  /  "+counter,Purple,18,TextAnchor.MiddleCenter);
                    }
                }
            }
            else
            {
                Label(0,9,w,"A P O L L O     /     " + modes[hall.Mode],White,21,TextAnchor.MiddleCenter);
                Label(0,36,w,"敌方剩余   " + remaining + (hall.Mode == 0 ? "    /    地图 " + hall.Map.seed : ""),muted,14,TextAnchor.MiddleCenter);
            }
#if UNITY_EDITOR || DEBUG
            if(room.Tools!=null)
            {
                Label(w-465,9,432,"F1 遗迹   F2 首领   F3 神力   F4 调参   F5 调试",Gold,17,TextAnchor.MiddleRight);
                if(!hall.Survey && !hall.TuningOpen) DrawMetrics(room.Tools,h,scale);
            }
            else
#endif
            Label(w-429,9,396,"F1 遗迹    F2 首领    F3 神力    F4 调参",Gold,18,TextAnchor.MiddleRight);
            Label(w-459,35,426,hall.Mode == 1 ? (hall.Returned ? "已归还    H "+(hall.HarmonyEquipped?"卸下":"装备")+"琴律" : "琴律被夺 · 警惕金色回响") + "    B 模拟归还" :
                hall.Mode == 2 ? "指向水面   1 降疫   2 琴律   3 净化   T 断流" : "M  地图     N  换图     E  在中央庭南侧祭坛换装",muted,16,TextAnchor.MiddleRight);

            if (!hall.Survey)
            {
                string special=hero.Form.Model switch
                {
                    0=>$"引月 · {GameData.Scythe.pullScale:0.##} 倍范围拉拽",1=>"贯日 · 按住蓄力，松开贯穿",
                    2=>"疾影 · 沿途穿斩",3=>$"颂歌 · 半径 {GameData.Lyre.range:0.##} · 滚轮切换",_=>hero.Form is ArsenalForm f?f.Skill:"特殊攻击"
                };
                RectFill(14,h-98,284,34,ink);
                Label(23,h-95,270,"右键   "+special,Gold,16);
                if(hero.BuffCooldown>0 || hero.BuffTime>0)
                {
                    string bonus=hero.Buff switch {Blessing.Guard=>$"减伤 {1-GameData.Lyre.guard:0%}",Blessing.Might=>$"攻击 +{GameData.Lyre.might-1:0%}",
                        Blessing.Tempo=>$"攻速 +{GameData.Lyre.tempo-1:0%}",_=>""};
                    RectFill(14,80,285,40,ink);
                    Label(24,84,270,(hero.BuffTime>0?bonus+"  "+hero.BuffTime.ToString("0.0")+"s   ":"")+
                        "颂歌冷却 "+hero.BuffCooldown.ToString("0.0")+"s",Ice,16);
                    RectFill(14,117,285*hero.BuffTime/GameData.Lyre.duration,3,Ice);
                }
            }
            if(!hall.Survey && hero.Phase==AttackPhase.Charging)
            {
                var hand=room.view.WorldToScreenPoint(hero.transform.position);
                float left=hand.x/scale-55,top=h-hand.y/scale+19;
                RectFill(left-2,top-2,114,10,ink);
                RectFill(left,top,110*hero.Charge,6,hero.Charge>=1?Gold:Ice);
            }
            RectFill(0,h-51,w,51,ink);
            Label(0,h-41,w,"WASD  跑动    Shift  慢走    鼠标  瞄准    左键  四段连击    Q  变形 / 接普攻变形斩    空格  闪避后接左键    Tab  轮换武器    R  重试",
                  White,18,TextAnchor.MiddleCenter);
            if (hall.Waiting && !hall.Survey)
            {
                RectFill(w/2-161,h-104,322,38,ink);
                Label(0,h-100,w,hall.Mode==1?"移动或攻击，挑战波塞冬":"移动或攻击，开始试炼",Gold,18,TextAnchor.MiddleCenter);
            }
            if (room.Finished)
            {
                RectFill(w/2-210,h/2-61,420,122,ink);
                RectFill(w/2-210,h/2-61,420,3,Gold);
                Label(0,h/2-42,w,hall.Outcome,hero.Life > 0 ? Gold : Rose,32,TextAnchor.MiddleCenter);
                Label(0,h/2+8,w,"按 R 重试     /     F1 – F3 选择试炼",White,18,TextAnchor.MiddleCenter);
            }
            if(hall.TuningOpen) DrawPanel(w,h);
            GUI.matrix = prev;
        }
    }
}
