using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    [RequireComponent(typeof(TrainingHall))]
    public sealed class TrainingHud : MonoBehaviour
    {
        TrainingHall hall;
        GUIStyle text;
        Font font;
        readonly Color ink = Hex("0C1020"), muted = Hex("ADB8D4");
        static readonly string[] names = { "弦月镰", "长弓", "双刀", "里拉琴" };
        static readonly string[] modes = { "九庭遗迹", "潮汐守卫", "浅水试验" };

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
            if (!hall.Room || !hall.Room.Player || Event.current.type != EventType.Repaint) return;
            text ??= new GUIStyle(GUI.skin.label) { font = font, wordWrap = false, clipping = TextClipping.Clip };
            var room = hall.Room;
            var hero = room.Player;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = Screen.width / scale, h = Screen.height / scale;
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            int remaining = 0;
            foreach (var enemy in room.Enemies)
            {
                if (enemy.Life <= 0) continue;
                remaining++;
                var p = room.view.WorldToScreenPoint(enemy.transform.position + Vector3.up * (enemy.Boss ? 3.4f : 2.1f));
                float x = p.x / scale, y = h - p.y / scale - 15;
                float width = enemy.Boss ? 138 : 54;
                RectFill(x-width/2-2,y-2,width+4,9,ink);
                RectFill(x-width/2,y,width * enemy.Life / enemy.MaxLife,5, enemy.Marked ? Ice : Rose);
                if (enemy.WindingUp) Label(x-40,y-35,80,"!",Rose,26,TextAnchor.MiddleCenter);
            }

            if (hall.Mode == 0) DrawMap(w,h);
            RectFill(0,0,w,67,ink);
            RectFill(28,15,4,37,Gold);
            Label(45,6,195,"阿波罗   /   " + hero.Life + " HP", White,20);
            RectFill(46,41,190,7,Hex("332B44"));
            RectFill(46,41,1.9f * hero.Life,7,Gold);
            RectFill(46,53,190 * hero.DashReady,3,Ice);
            int form = (int)hero.Equipped * 2 + (hero.Transformed ? 1 : 0);
            Label(262,7,175,names[form],Gold,21);
            Label(262,34,210,form == 0 ? "扇扫 · 附加月痕" : form == 1 ?
                "蓄力 " + Mathf.RoundToInt(hero.Charge*100) + "% · 引爆月痕" :
                "音符  " + hero.Notes + " / 5",muted,15);
            Label(0,9,w,"A P O L L O     /     " + modes[hall.Mode],White,21,TextAnchor.MiddleCenter);
            Label(0,36,w,"敌方剩余   " + remaining + (hall.Mode == 0 ? "    /    地图 " + hall.Map.seed : ""),muted,14,TextAnchor.MiddleCenter);
            Label(w-429,9,396,"F1  遗迹      F2  首领      F3  神力",Gold,18,TextAnchor.MiddleRight);
            Label(w-459,35,426,hall.Mode == 1 ? (hall.Returned ? "已归还 · 无回声" : "未归还 · 有回声") + "   B 切换" :
                hall.Mode == 2 ? "指向水面   1 降疫   2 琴律   3 净化   T 断流" : "M  地图     N  换图     E  在中央庭南侧祭坛换装",muted,16,TextAnchor.MiddleRight);

            RectFill(0,h-51,w,51,ink);
            Label(0,h-41,w,"WASD  移动       鼠标  瞄准       左键  攻击 / 按住蓄弓       Q / 右键  变形       空格  闪避       Tab  换装       R  重试",
                  White,18,TextAnchor.MiddleCenter);
            if (hall.Waiting && !hall.Survey)
            {
                RectFill(w/2-161,h-104,322,38,ink);
                Label(0,h-100,w,"移动或攻击，开始试炼",Gold,18,TextAnchor.MiddleCenter);
            }
            if (room.Finished)
            {
                RectFill(w/2-210,h/2-61,420,122,ink);
                RectFill(w/2-210,h/2-61,420,3,Gold);
                Label(0,h/2-42,w,hall.Outcome,hero.Life > 0 ? Gold : Rose,32,TextAnchor.MiddleCenter);
                Label(0,h/2+8,w,"按 R 重试     /     F1 – F3 选择试炼",White,18,TextAnchor.MiddleCenter);
            }
            GUI.matrix = prev;
        }
    }
}
