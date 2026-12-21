using UnityEngine;
using static Apollo.Combat.Blocks;
using static Apollo.Rooms.TwoRoomRun.Phase;

namespace Apollo.Rooms
{
    public sealed class RunHud : MonoBehaviour
    {
        TwoRoomRun run;
        Font font;
        GUIStyle label;
        readonly Color panel = Hex("0C1429"), muted = Hex("B3C5DF");

        void Start()
        {
            run = GetComponent<TwoRoomRun>();
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},24);
        }

        void OnDestroy() { if (font) Destroy(font); }

        static void Fill(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(float x, float y, float width, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            label.fontSize = size;
            label.normal.textColor = color;
            label.alignment = align;
            GUI.Label(new Rect(x,y,width,size+10),value,label);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !run || !run.Combat || !run.Combat.Player) return;
            label ??= new GUIStyle { font = font, wordWrap = false };
            var room = run.Combat;
            var player = room.Player;
            var old = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w = Screen.width/scale, h = Screen.height/scale, mid = w/2;
            Fill(0,0,w,66,panel);
            Fill(24,18,4,32,Gold);
            Text(42,9,270,run.BossRoom ? "02    潮汐神殿" : "01    日轮庭院",20,White,TextAnchor.MiddleLeft);
            Text(42,35,270,$"第 {run.Attempt} 局     /     金币  {run.Coins}",15,Gold,TextAnchor.MiddleLeft);
            if (run.BossRoom)
            {
                var duel = room.Duel;
                var boss = duel.Boss;
                Text(mid-320,2,640,"波塞冬    /    " + duel.Caption,18,White);
                Fill(mid-201,33,402,5,Hex("39415E"));
                Fill(mid-201,33,402f*boss.Life/boss.MaxLife,5,Rose);
                Text(mid-340,39,680,duel.Rooted ? "按空格挣脱" : duel.Hint,15,Ice);
            }
            else
            {
                int count = 0;
                foreach(var enemy in room.Enemies) if (enemy.Life>0) count++;
                Text(mid-300,7,600,run.State==GateOpen ? "北门已开启     +20 金币" : $"击败守卫     {3-count} / 3",21,Gold);
                Text(mid-300,35,600,run.State==GateOpen ? "前往潮汐神殿" : "清场后开启北门",15,muted);
            }
            Text(w-284,7,255,$"{(player.Transformed ? "弓" : "镰刀")}      闪避  {player.Charges}/2      生命  {player.Life}",17,White,TextAnchor.MiddleRight);
            Fill(w-264,41,235,7,Hex("39415E"));
            Fill(w-264,41,235*player.Life/100f,7,Ice);
            Fill(0,h-48,w,48,panel);
            string tip = run.State switch
            {
                GateOpen => run.AtGate ? "按 E 穿过北门" : "前往右上方的青色箭头，靠近北门按 E 进入下一间",
                Fallen => "本局金币清零，正在返回日轮庭院",
                Complete => "按 R 再来一局",
                _ => "WASD  移动      鼠标左键  普攻      右键  特殊攻击      Q  变形      空格  闪避      R  重开"
            };
            Text(0,h-39,w,tip,18,run.State==GateOpen ? Ice : muted);
            if (run.State is Fallen or Complete || room.Waiting)
            {
                bool won = run.State==Complete;
                string title = won ? $"试炼完成   ·   +60 金币   /   本局 {run.Coins}" :
                    run.State==Fallen ? "阵亡   ·   即将重生" : "移动或攻击，开始战斗";
                Fill(mid-204,h*.81f-22,408,44,panel);
                Fill(mid-204,h*.81f-22,4,44,run.State==Fallen ? Rose : Gold);
                Text(mid-200,h*.81f-16,400,title,21,White);
            }
            GUI.matrix=old;
        }
    }
}
