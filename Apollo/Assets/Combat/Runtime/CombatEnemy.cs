using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CombatEnemy : MonoBehaviour
    {
        public EnemyKind Kind { get; private set; }
        public int Life { get; private set; }
        public int MaxLife { get; private set; }
        public bool Marked => mark > 0;
        public bool WindingUp => windup > 0;
        public bool Staggered => stagger > 0;
        public float Warning => WindingUp ? 1 - windup / .48f : 0;
        public bool HasEcho { get; private set; }
        public int Echoes { get; internal set; }
        public bool Tentacle => Kind == EnemyKind.Tentacle;
        public bool Targetable => Life>0 && !Submerged && gameObject.activeSelf;
        public bool Submerged { get; private set; }
        bool Fixed => Tentacle || Kind is EnemyKind.Coral or EnemyKind.Bubble;
        public bool Boss => Kind == EnemyKind.TideKeeper;
        CombatRoom room;
        CharacterController motor;
        Transform core, symbol, trident;
        Color color;
        Vector3 aim, shove;
        float recovery, windup, mark, flash, stagger;
        public void PullTo(Vector3 destination)
        {
            if (Fixed || Submerged) return;
            shove = Flat(destination - transform.position);
        }
        bool alerted;
        float stop,poise,guard,poiseDelay,lift;
        Transform shell;
        public float Poise => poise/(Boss?110f:38f);
        public bool Broken => lift>0;
        public float LocalStop => stop;

        public void Initialize(CombatRoom owner, EnemyKind kind, bool returned)
        {
            room = owner;
            Kind = kind;
            motor = GetComponent<CharacterController>();
            HasEcho = Boss && !returned;
            MaxLife = Life = Boss ? 2400 : Kind==EnemyKind.Coral ? 32 : Kind==EnemyKind.Bubble ? 1 : Tentacle ? 45 : Kind == EnemyKind.Oracle ? 48 : 64;
            recovery = .56f;
            float k = Boss ? 1.65f : 1;
            motor.radius = .4f * k;
            motor.height = 1.6f * k;
            motor.center = Vector3.up * (.81f * k);
            motor.stepOffset = 0;
            transform.rotation = Quaternion.Euler(0,180,0);
            color = Boss ? Hex("2685B6") : Kind == EnemyKind.Oracle ? Hex("A34EA7") : Hex("B32D54");
            var root = Group(transform, "Shell", Vector3.zero);
            shell=root;
            root.localScale = Vector3.one * k;
            Box(root, room.stone, Hex("101326"), Vector3.up * .04f, new Vector3(1,.05f,1), 45);
            if (Kind==EnemyKind.Coral)
            {
                motor.radius=.56f;
                color=Hex("DE5C79");
                core=Box(root,room.stone,color,Vector3.up*.74f,new Vector3(.37f,1.5f,.4f),45);
                for(int i=-1;i<=1;i+=2)
                {
                    Box(root,room.stone,color,new Vector3(.31f*i,.64f,0),new Vector3(.54f,.24f,.27f));
                    Box(root,room.stone,Hex("FF9A7A"),new Vector3(.49f*i,.89f,0),new Vector3(.22f,.6f,.25f),45);
                }
                Box(root,room.stone,White,Vector3.up*1.55f,Vector3.one*.21f,45);
            }
            else if (Kind==EnemyKind.Bubble)
            {
                motor.enabled=false;
                color=Hex("328BC1");
                core=Box(root,room.stone,color,Vector3.up*.68f,Vector3.one*.6f,45);
                core.localRotation=Quaternion.Euler(35,45,0);
                Box(root,room.stone,White,new Vector3(-.11f,.97f,.12f),Vector3.one*.16f);
                for(int i=0;i<12;i++)
                    Box(root,room.stone,Ice,Vector3.up*.66f+Turn(Vector3.forward,i*30)*.52f,new Vector3(.24f,.05f,.06f),i*30);
            }
            else if (Tentacle)
            {
                color = Hex("146981");
                core = Box(root,room.stone,color,Vector3.up*.66f,new Vector3(.76f,1.2f,.76f));
                for(int j=0;j<4;j++)
                {
                    Box(root,room.stone,j==3?Ice:color,new Vector3(.08f*j,1.22f+.23f*j,0),Vector3.one*(.63f-.095f*j));
                    Box(root,room.stone,Ice,new Vector3(0,.34f+.27f*j,.39f),Vector3.one*.16f);
                }
            }
            else
            {
                core = Box(root, room.stone, color, Vector3.up * .65f, new Vector3(.87f,1.15f,.83f));
                Box(root, room.stone, Hex("351C3A"), Vector3.up * 1.23f, new Vector3(1,.46f,.9f));
                Box(root, room.stone, Boss ? Ice : Rose, new Vector3(0,1.22f,.47f), new Vector3(.79f,.13f,.08f));
                for (int i = -1; i <= 1; i += 2)
                    Box(root, room.stone, color, new Vector3(.51f*i,1,.04f), new Vector3(.2f,.53f,.65f));
                if (Boss)
                    for (int i = -1; i <= 1; i++)
                        Box(root, room.stone, Gold, new Vector3(.35f*i,1.53f,0), new Vector3(.16f,.39f,.45f));
                if (Boss)
                {
                    Box(root,room.stone,Ice,new Vector3(0,.95f,.49f),new Vector3(.49f,.34f,.18f));
                    trident=Group(root,"Trident",Vector3.zero);
                    Box(trident,room.stone,Gold,new Vector3(.82f,1.04f,.28f),new Vector3(.08f,1.85f,.08f));
                    Box(trident,room.stone,Ice,new Vector3(.82f,1.75f,.28f),new Vector3(.59f,.09f,.11f));
                    for(int i=-1;i<=1;i++)
                        Box(trident,room.stone,Ice,new Vector3(.82f+.25f*i,1.94f,.28f),new Vector3(.08f,i==0?.63f:.46f,.08f));
                    if(HasEcho)
                        for(int i=0;i<4;i++)
                            Box(root,room.stone,Gold,new Vector3(-.63f-.12f*i,1.4f,.4f),new Vector3(.05f,.43f+.09f*i,.05f));
                }
            }
            symbol = Box(root, room.stone, Ice, Vector3.up * 1.94f, Vector3.one * .23f, 45);
            symbol.gameObject.SetActive(false);
        }

        internal void Submerge(bool hidden)
        {
            if(Submerged==hidden) return;
            Submerged=hidden;
            shove=Vector3.zero;
            shell.gameObject.SetActive(!hidden);
            motor.enabled=!hidden;
        }

        internal void RaiseTrident(float amount)
        {
            trident.localPosition=Vector3.up*(amount*.94f);
            trident.localRotation=Quaternion.Euler(-amount*18,0,0);
        }

        internal void Stun(float duration)
        {
            stagger=Mathf.Max(stagger,duration);
        }
        internal void Strain(float amount)
        {
            poise+=amount;
            poiseDelay=1.85f;
            if(Poise<1) return;
            poise=0;
            guard=1.5f;
            lift=.28f;
            Stun(.7f);
            room.Duel?.Break();
            room.Ring(transform.position,1.4f,Gold);
        }

        public void Damage(int damage, Vector3 push, bool applyMark = false, bool arrow = false, Contact contact=Contact.Light)
        {
            if (!Targetable) return;
            alerted = true;
            if (arrow && Marked)
            {
                mark = 0;
                damage += room.Player.ScaleDamage(36);
                room.Ring(transform.position, 1.3f, Ice);
            }
            if (applyMark) mark = 4;
            if (!Fixed) shove += push * (Boss ? .2f : 1);
            Life = Mathf.Max(0, Life - damage);
            flash = .1f;
            if (damage > 0)
            {
                stop=Mathf.Max(stop,room.Impact(transform.position,damage,false,contact,push,Life==0));
                if(contact!=Contact.Hazard && guard<=0)
                {
                    poise+=damage;
                    poiseDelay=.82f;
                    bool broken=Poise>=1;
                    bool interrupt=broken || (!Boss && damage>=26);
                    if(broken)
                    {
                        poise=0;
                        guard=Boss?1.5f:.65f;
                        lift=.28f;
                        if(Boss) room.Duel?.Break();
                        room.Ring(transform.position,Boss?1.4f:.76f,Gold);
                    }
                    if(!Boss || broken)
                    {
                        Stun(broken?.28f:interrupt?.19f:.065f);
                        if(!broken && !interrupt) guard=.16f;
                    }
                    if(WindingUp && interrupt)
                    {
                        windup=0;
                        recovery=.35f;
                        ClearWarning();
                    }
                }
            }
            if (Life == 0)
            {
                if(Tentacle) room.Duel?.Sever();
                ClearWarning();
                room.Ring(transform.position, 1, Gold);
                gameObject.SetActive(false);
            }
        }

        public void Tick(float dt)
        {
            if (!Targetable) return;
            float frozen=Mathf.Min(stop,dt);
            stop-=frozen;
            dt-=frozen;
            guard-=dt;
            if((poiseDelay-=dt)<0) poise=Mathf.Max(0,poise-dt*42);
            lift=Mathf.Max(0,lift-dt);
            shell.localPosition=Vector3.up*(Mathf.Sin(Mathf.PI*lift/.28f)*(Boss?.12f:.46f)
                + (Boss ? room.Duel.Leap : 0));
            Vector3 tilt=transform.InverseTransformDirection(Flat(shove).normalized);
            float kick=Mathf.Clamp01(flash*10)*17;
            shell.localRotation=Quaternion.Euler(tilt.z*kick,0,-tilt.x*kick);
            flash -= dt;
            mark -= dt;
            symbol.gameObject.SetActive(Marked);
            Paint(core, flash > 0 ? White : WindingUp ? Rose : color);
            if(dt<=0) return;
            Vector3 delta = Flat(room.Player.transform.position - transform.position);
            float dist = delta.magnitude;
            if (room.Navigation != null && !alerted && dist > 10.5f) return;
            alerted = true;
            if (shove.sqrMagnitude > .0001f)
            {
                var offset = shove * Mathf.Min(1, 11 * dt);
                motor.Move(offset);
                room.Constrain(transform,motor.radius);
                shove -= offset;
                delta = Flat(room.Player.transform.position - transform.position);
                dist = delta.magnitude;
            }
            if (Staggered) { stagger -= dt; return; }
            if (Boss || Fixed) return;
            recovery -= dt;
            if (WindingUp)
            {
                windup -= dt;
                if (warning)
                {
                    float progress = Mathf.Clamp01(1 - windup / .48f);
                    fill.localScale = new Vector3(progress,1,progress);
                }
                if (windup <= 0)
                {
                    ClearWarning();
                    if (Kind == EnemyKind.Oracle) room.Shoot(transform.position, aim, 0, true);
                    else if (dist <= Reach && Vector3.Dot(delta.normalized, aim) > .12f
                             && !room.Blocked(transform.position, delta))
                        room.Player.Hit(13,delta.normalized);
                    recovery = Kind == EnemyKind.Oracle ? 1.66f : .85f;
                }
                return;
            }
            if (dist < .01f) return;
            transform.rotation = Quaternion.LookRotation(delta);
            bool ranged = Kind == EnemyKind.Oracle;
            var direction = delta.normalized;
            bool blocked = room.Blocked(transform.position, delta);
            if (dist > (ranged ? 8 : Reach * .76f) || blocked)
            {
                if ((blocked && room.Navigation != null) || Physics.SphereCast(transform.position + Vector3.up * .75f, motor.radius * .87f,
                        direction, out _, .78f, CombatRoom.Walls))
                    direction = room.Navigation != null ? room.Navigation.Guide(transform.position, direction)
                        : Turn(direction, 80);
                Vector3 separation=Vector3.zero;
                foreach(var other in room.Enemies)
                {
                    if(other==this || other.Life<=0) continue;
                    var apart=Flat(transform.position-other.transform.position);
                    float gap=apart.magnitude;
                    if(gap>0 && gap<1.48f) separation+=apart/gap*(1.48f-gap);
                }
                direction=(direction+Vector3.ClampMagnitude(separation,.65f)).normalized;
                motor.Move(direction * (dt * 2.3f));
                room.Constrain(transform, motor.radius);
            }
            else if (recovery <= 0 && room.CanStartAttack(this))
            {
                aim = direction;
                windup = .48f;
                room.Sound.Play(Cue.Warn);
                Telegraph(ranged);
            }
        }
        Transform warning, fill;
        void ClearWarning()
        {
            if (warning) Destroy(warning.gameObject);
            warning = null;
        }

        void Telegraph(bool ranged)
        {
            warning = Group(transform,"Warning",Vector3.up * .12f);
            fill = Group(warning,"Countdown",Vector3.zero);
            fill.localScale = Vector3.zero;
            if (ranged)
            {
                float width = .32f;
                for (int i=-1;i<=1;i+=2)
                    Box(warning,room.stone,Rose,new Vector3(i*width*.5f,0,5),new Vector3(.055f,.04f,10));
                Box(fill,room.stone,Gold,Vector3.forward*5,new Vector3(.09f,.05f,10));
                return;
            }
            int arc = 166;
            for(int i=0; i<=arc; i+=10)
            {
                float a = i - arc*.5f;
                Vector3 point = Turn(Vector3.forward,a)*Reach;
                Box(warning,room.stone,Rose,point,new Vector3(Reach*.15f,.045f,.09f),a);
                Box(fill,room.stone,Gold,point,new Vector3(Reach*.12f,.055f,.06f),a);
            }
        }
        float Reach => 1.78f;
    }
}
