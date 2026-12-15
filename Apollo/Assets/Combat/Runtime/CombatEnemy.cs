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
        public float Warning => WindingUp ? 1 - windup / (Boss ? .83f : .48f) : 0;
        public bool HasEcho { get; private set; }
        public int Echoes { get; private set; }
        public bool Boss => Kind == EnemyKind.TideKeeper;
        CombatRoom room;
        CharacterController motor;
        Transform core, symbol;
        Color color;
        Vector3 aim, lastWave, waveOrigin, shove;
        float recovery, windup, mark, flash, echo, stagger;
        public void PullTo(Vector3 destination)
        {
            shove = Flat(destination - transform.position);
        }
        int step;
        bool wave, alerted;

        public void Initialize(CombatRoom owner, EnemyKind kind, bool returned)
        {
            room = owner;
            Kind = kind;
            motor = GetComponent<CharacterController>();
            HasEcho = Boss && !returned;
            MaxLife = Life = Boss ? 380 : Kind == EnemyKind.Oracle ? 48 : 64;
            recovery = .56f;
            float k = Boss ? 1.65f : 1;
            motor.radius = .4f * k;
            motor.height = 1.6f * k;
            motor.center = Vector3.up * (.81f * k);
            motor.stepOffset = 0;
            transform.rotation = Quaternion.Euler(0,180,0);
            color = Boss ? Hex("2685B6") : Kind == EnemyKind.Oracle ? Hex("A34EA7") : Hex("B32D54");
            var root = Group(transform, "Shell", Vector3.zero);
            root.localScale = Vector3.one * k;
            Box(root, room.stone, Hex("101326"), Vector3.up * .04f, new Vector3(1,.05f,1), 45);
            core = Box(root, room.stone, color, Vector3.up * .65f, new Vector3(.87f,1.15f,.83f));
            Box(root, room.stone, Hex("351C3A"), Vector3.up * 1.23f, new Vector3(1,.46f,.9f));
            Box(root, room.stone, Boss ? Ice : Rose, new Vector3(0,1.22f,.47f), new Vector3(.79f,.13f,.08f));
            for (int i = -1; i <= 1; i += 2)
                Box(root, room.stone, color, new Vector3(.51f*i,1,.04f), new Vector3(.2f,.53f,.65f));
            if (Boss)
                for (int i = -1; i <= 1; i++)
                    Box(root, room.stone, Gold, new Vector3(.35f*i,1.53f,0), new Vector3(.16f,.39f,.45f));
            symbol = Box(root, room.stone, Ice, Vector3.up * 1.94f, Vector3.one * .23f, 45);
            symbol.gameObject.SetActive(false);
        }

        public void Damage(int damage, Vector3 push, bool applyMark = false, bool arrow = false)
        {
            if (Life <= 0) return;
            alerted = true;
            if (arrow && Marked)
            {
                mark = 0;
                damage += room.Player.ScaleDamage(36);
                room.Ring(transform.position, 1.3f, Ice);
            }
            if (applyMark) mark = 4;
            shove += push * (Boss ? .2f : 1);
            Life = Mathf.Max(0, Life - damage);
            flash = .1f;
            if (damage > 0)
            {
                room.Impact(transform.position, damage);
                if (!Boss)
                {
                    stagger = damage >= 26 ? .22f : .095f;
                    if (WindingUp && damage >= 26)
                    {
                        windup = 0;
                        recovery = .35f;
                        ClearWarning();
                    }
                }
            }
            if (Life == 0)
            {
                ClearWarning();
                room.Ring(transform.position, 1, Gold);
                gameObject.SetActive(false);
            }
        }

        public void Tick(float dt)
        {
            if (Life == 0) return;
            flash -= dt;
            mark -= dt;
            symbol.gameObject.SetActive(Marked);
            Paint(core, flash > 0 ? White : WindingUp ? Rose : color);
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
            if (echo > 0 && (echo -= dt) <= 0)
            {
                Echoes++;
                room.Wave(waveOrigin, lastWave, true);
            }
            if (Staggered) { stagger -= dt; return; }
            recovery -= dt;
            if (WindingUp)
            {
                windup -= dt;
                if (warning)
                {
                    float progress = Mathf.Clamp01(1 - windup / (Boss ? .83f : .48f));
                    fill.localScale = new Vector3(progress,1,progress);
                }
                if (windup <= 0)
                {
                    ClearWarning();
                    if (Kind == EnemyKind.Oracle) room.Shoot(transform.position, aim, 0, true);
                    else if (wave)
                    {
                        lastWave = aim;
                        waveOrigin = transform.position;
                        room.Wave(waveOrigin, aim, false);
                        if (HasEcho) echo = .78f;
                    }
                    else if (dist <= Reach && (Boss || Vector3.Dot(delta.normalized, aim) > .12f)
                             && !room.Blocked(transform.position, delta))
                        room.Player.Hit(Boss ? 24 : 13,delta.normalized);
                    recovery = Boss ? 1.45f : Kind == EnemyKind.Oracle ? 1.66f : .85f;
                }
                return;
            }
            if (dist < .01f) return;
            transform.rotation = Quaternion.LookRotation(delta);
            bool ranged = Kind == EnemyKind.Oracle || (Boss && step % 2 == 0);
            var direction = delta.normalized;
            bool blocked = room.Blocked(transform.position, delta);
            if (dist > (ranged ? 8 : Reach * .76f) || blocked)
            {
                if ((blocked && room.Navigation != null) || Physics.SphereCast(transform.position + Vector3.up * .75f, motor.radius * .87f,
                        direction, out _, .78f, CombatRoom.Walls))
                    direction = room.Navigation != null ? room.Navigation.Guide(transform.position, direction)
                        : Turn(direction, 80);
                motor.Move(direction * (dt * (Boss ? 3.25f : 2.3f)));
                room.Constrain(transform, motor.radius);
            }
            else if (recovery <= 0)
            {
                aim = direction;
                wave = Boss && ranged;
                step++;
                windup = Boss ? .83f : .48f;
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
                float width = Boss ? 3.6f : .32f;
                for (int i=-1;i<=1;i+=2)
                    Box(warning,room.stone,Rose,new Vector3(i*width*.5f,0,5),new Vector3(.055f,.04f,10));
                Box(fill,room.stone,Gold,Vector3.forward*5,new Vector3(.09f,.05f,10));
                return;
            }
            int arc = Boss ? 360 : 166;
            for(int i=0; i<=arc; i+=10)
            {
                float a = i - arc*.5f;
                Vector3 point = Turn(Vector3.forward,a)*Reach;
                Box(warning,room.stone,Rose,point,new Vector3(Reach*.15f,.045f,.09f),a);
                Box(fill,room.stone,Gold,point,new Vector3(Reach*.12f,.055f,.06f),a);
            }
        }
        float Reach => Boss ? 3.45f : 1.78f;
    }
}
