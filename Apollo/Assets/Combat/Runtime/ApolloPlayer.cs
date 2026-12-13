using System;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ApolloPlayer : MonoBehaviour
    {
        public int Life { get; private set; }
        public Weapon Equipped { get; private set; }
        public bool Transformed { get; private set; }
        public int Notes { get; private set; }
        public float Charge => Mathf.Clamp01(charge / .85f);
        public float DashReady => Mathf.Clamp01(1 - dashCooldown / .68f);
        public bool Invulnerable => immunity > 0;
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public Transform body;
        public Transform[] forms;
        public float speed = 5.9f;
        CharacterController motor;
        CombatRoom room;
        float dashTime, dashCooldown, attackTime, immunity, switchTime, charge, swing, trail;
        Vector3 dashDirection;

        public void Initialize(CombatRoom owner, Weapon weapon, int health)
        {
            room = owner;
            motor = GetComponent<CharacterController>();
            Life = Mathf.Clamp(health, 1, 100);
            Equip(weapon);
        }

        public void Equip(Weapon weapon)
        {
            Equipped = weapon;
            Transformed = false;
            charge = Notes = 0;
            ShowForm();
        }

        void ShowForm()
        {
            for (int i = 0; i < forms.Length; i++)
                forms[i].gameObject.SetActive(i == (int)Equipped * 2 + (Transformed ? 1 : 0));
        }

        public bool TransformWeapon()
        {
            if (switchTime > 0 || dashTime > 0) return false;
            switchTime = .28f;
            charge = 0;
            Transformed = !Transformed;
            ShowForm();
            room.Ring(transform.position, .85f, Gold);
            if (!Transformed && Equipped == Weapon.Crescent)
                room.Sweep(Aim, 2.7f, 0, false, 1.25f);
            return true;
        }

        public void Hit(int damage)
        {
            if (Invulnerable || room.Finished) return;
            Life = Mathf.Max(0, Life - damage);
            immunity = .62f;
            room.Ring(transform.position, .72f, Rose);
        }

        public void Tick(float dt, Vector3 movement, Vector3 facing, bool dodge, bool change, bool held, bool release)
        {
            dashCooldown -= dt;
            immunity -= dt;
            attackTime -= dt;
            switchTime -= dt;
            if (facing.sqrMagnitude > .001f) Aim = Flat(facing).normalized;
            transform.rotation = Quaternion.LookRotation(Aim);
            if (dodge && dashCooldown <= 0)
            {
                dashDirection = movement.sqrMagnitude > .01f ? movement.normalized : Aim;
                dashTime = .155f;
                dashCooldown = .68f;
                immunity = Mathf.Max(immunity, .225f);
                charge = 0;
                trail = 0;
            }
            if (dashTime > 0)
            {
                motor.Move(dashDirection * (21 * Mathf.Min(dt, dashTime)));
                dashTime -= dt;
                trail -= dt;
                if (trail <= 0)
                {
                    room.Flash(transform.position + Vector3.up * .35f, Vector3.one * .53f, Ice, .13f);
                    trail = .03f;
                }
            }
            else
            {
                motor.Move(Vector3.ClampMagnitude(movement, 1) * (speed * dt * (charge > 0 ? .65f : 1)));
                if (change) TransformWeapon();
                if (attackTime <= 0) Attack(dt, held, release);
            }
            room.Constrain(transform, motor.radius);
            swing = Mathf.Max(0, swing - dt);
            body.localRotation = Quaternion.Euler(0, 0, dashTime > 0 ? 22 : 0);
            body.localPosition = Vector3.up * (movement.sqrMagnitude > 0 ? .06f * Mathf.Abs(Mathf.Sin(Time.time * 12)) : 0);
            foreach (var form in forms)
                if (form.gameObject.activeSelf)
                {
                    float angle = !Transformed && swing > 0 ? Mathf.Lerp(65, -70, swing / .18f) : 0;
                    form.localRotation = Quaternion.Euler(0, angle, 0);
                    form.localScale = Vector3.one * (1 + Charge * .18f + Mathf.Max(0, switchTime) * .5f);
                }
        }

        void Attack(float dt, bool held, bool release)
        {
            bool crescent = Equipped == Weapon.Crescent;
            if (!Transformed)
            {
                if (!held) return;
                swing = .18f;
                attackTime = crescent ? .41f : .21f;
                int hits = room.Sweep(Aim, crescent ? 2.65f : 1.95f, crescent ? 24 : 14, crescent, .18f);
                if (!crescent && hits > 0) Notes = Mathf.Min(5, Notes + 1);
            }
            else if (crescent)
            {
                if (held) charge += dt;
                if (release && charge > 0)
                {
                    room.Shoot(transform.position, Aim, Charge, false);
                    attackTime = .24f;
                    charge = 0;
                }
                else if (!held) charge = 0;
            }
            else if (held)
            {
                room.Pulse(2.5f + Notes * .7f, 15 + Notes * 8);
                Notes = 0;
                attackTime = .75f;
            }
        }
    }
}
