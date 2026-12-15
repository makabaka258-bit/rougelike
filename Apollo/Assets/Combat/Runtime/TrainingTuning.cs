using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    public sealed partial class TrainingHall
    {
        public bool TuningOpen {get;private set;}
        public void ToggleTuning()
        {
            TuningOpen=!TuningOpen;
            Room.Paused=Survey || TuningOpen;
        }
    }

    public sealed partial class TrainingHud
    {
        int drag=-1;

        void DrawPanel(float width,float height)
        {
            var settings=hall.Room.Tuning;
            float x=(width-824)*.5f, y=(height-544)*.5f;
            var ev=Event.current;
            var p=ev.mousePosition;
            if(ev.rawType==EventType.MouseUp) drag=-1;
            bool down=ev.type==EventType.MouseDown && ev.button==0;
            RectFill(0,0,width,height,new Color(.016f,.024f,.063f,.8f));
            RectFill(x,y,824,544,ink);
            RectFill(x,y,824,3,Gold);
            Label(x+30,y+20,470,"训练庭    /    战斗手感",White,25);
            Label(x+488,y+24,305,"模拟暂停     ·     F4  返回",Gold,17,TextAnchor.MiddleRight);
            RectFill(x+30,y+76,764,1,Hex("283149"));
            Label(x+30,y+91,330,"01     操作与移动",Ice,19);
            Label(x+432,y+91,330,"02     连招与反馈",Ice,19);
            float Slider(int id,string name,float value,float min,float max,string unit="")
            {
                float left=x+(id<6?30:432), top=y+138+(id%6)*49;
                var area=new Rect(left+132,top+1,163,31);
                bool hover=area.Contains(p);
                if(down && hover) drag=id;
                if(drag==id && (down || ev.type==EventType.MouseDrag))
                    value=Mathf.Lerp(min,max,Mathf.Clamp01((p.x-area.x)/area.width));
                float progress=area.width*Mathf.InverseLerp(min,max,value);
                var color=hover || drag==id ? Gold : Ice;
                Label(left,top,131,name,White,17);
                RectFill(area.x,top+13,area.width,4,Hex("344060"));
                RectFill(area.x,top+13,progress,4,color);
                RectFill(area.x+progress-3,top+7,6,16,color);
                Label(left+297,top,67,value.ToString("0.00")+unit,color,16,TextAnchor.MiddleRight);
                return value;
            }
            settings.movement=Slider(0,"移动速度",settings.movement,.6f,1.6f,"×");
            settings.dashLength=Slider(1,"闪避距离",settings.dashLength,1.5f,5);
            settings.recharge=Slider(2,"每次充能",settings.recharge,.22f,.85f,"s");
            settings.immunity=Slider(3,"闪避无敌",settings.immunity,.12f,.27f,"s");
            settings.aimAssist=Slider(4,"鼠标辅助",settings.aimAssist,0,2,"×");
            settings.stickAssist=Slider(5,"摇杆辅助",settings.stickAssist,0,2,"×");
            settings.attackRate=Slider(6,"攻击速度",settings.attackRate,.65f,1.6f,"×");
            settings.startup=Slider(7,"起手时间",settings.startup,.5f,1.5f,"×");
            settings.recovery=Slider(8,"收招时间",settings.recovery,.5f,1.5f,"×");
            settings.impact=Slider(9,"命中顿帧",settings.impact,0,1.7f,"×");
            settings.shake=Slider(10,"镜头震动",settings.shake,0,1.5f,"×");
            settings.volume=Slider(11,"战斗音量",settings.volume,0,1);
            RectFill(x+30,y+449,764,1,Hex("283149"));
            Label(x+30,y+479,520,"仅本次运行有效    /    摇杆参数预留，当前使用键鼠",muted,16);
            bool Button(float left,string title)
            {
                var area=new Rect(left,y+473,109,41);
                bool hover=area.Contains(p);
                RectFill(left,area.y,109,41,hover?Gold:Hex("303C57"));
                Label(left,area.y+6,109,title,hover?ink:White,17,TextAnchor.MiddleCenter);
                return down && hover;
            }
            if(Button(x+561,"恢复默认"))
            {
                var defaults=new CombatTuning();
                hall.Room.Tuning=defaults;
                hall.Room.Sound.Setup(hall.Room.view,defaults);
            }
            if(Button(x+685,"继续试炼")) { hall.ToggleTuning(); hall.Room.WaitForRelease=true; }
        }

        void EdgeAlert(Vector3 screen,float width,float height,float scale)
        {
            Vector2 p=new(screen.x/scale,height-screen.y/scale);
            if(p.x>=25 && p.x<=width-25 && p.y>90 && p.y<height-76) return;
            var center=new Vector2(width/2,height/2);
            Vector2 offset=p-center;
            float ratio=Mathf.Min((width/2-24)/Mathf.Max(.01f,Mathf.Abs(offset.x)),
                (height/2-95)/Mathf.Max(.01f,Mathf.Abs(offset.y)));
            p=center+offset*ratio;
            RectFill(p.x-14,p.y-15,28,30,Rose);
            Label(p.x-14,p.y-16,28,"!",ink,22,TextAnchor.MiddleCenter);
        }
    }
}
