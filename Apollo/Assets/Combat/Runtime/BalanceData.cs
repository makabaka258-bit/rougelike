using UnityEngine;

namespace Apollo.Combat
{
    // The CSVs own the values. This schema fixes names, types and safety limits.
    public sealed partial class BalanceData
    {
        [Sheet("Hero")] public readonly HeroSpec Hero = new();
        [Sheet("Hero")] public readonly InputSpec Input = new();
        [Sheet("Hero")] public readonly FeelSpec Feel = new();
        [Sheet("Hero")] public readonly ImpactSpec Impact = new();
        [Sheet("Hero")] public readonly ProjectilesSpec Projectiles = new();
        [Sheet("Hero")] public readonly AssistSpec Assist = new();
        [Sheet("Scythe")] public readonly ScytheSpec Scythe = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheFirst = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheSecond = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheThird = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheFourth = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheSpecial = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheMorph = new();
        [Sheet("Scythe")] public readonly HitSpec ScytheDash = new();
        [Sheet("Scythe")] public readonly MarkSpec Mark = new();
        [Sheet("SunBow")] public readonly SunBowSpec SunBow = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowFirst = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowSecond = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowThird = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowFourth = new();
        [Sheet("SunBow")] public readonly HitSpec SunBowSpecial = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowMorph = new();
        [Sheet("SunBow")] public readonly VolleySpec SunBowDash = new();
        [Sheet("TwinBlades")] public readonly TwinBladesSpec TwinBlades = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesFirst = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesSecond = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesThird = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesFourth = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesSpecial = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesMorph = new();
        [Sheet("TwinBlades")] public readonly HitSpec TwinBladesDash = new();
        [Sheet("Lyre")] public readonly LyreSpec Lyre = new();
        [Sheet("Lyre")] public readonly HitSpec LyreFirst = new();
        [Sheet("Lyre")] public readonly HitSpec LyreSecond = new();
        [Sheet("Lyre")] public readonly HitSpec LyreThird = new();
        [Sheet("Lyre")] public readonly HitSpec LyreFourth = new();
        [Sheet("Lyre")] public readonly ActionSpec LyreSpecial = new();
        [Sheet("Lyre")] public readonly HitSpec LyreMorph = new();
        [Sheet("Lyre")] public readonly HitSpec LyreDash = new();
        [Sheet("Enemies")] public readonly FoesSpec Foes = new();
        [Sheet("Enemies")] public readonly PursuerSpec Pursuer = new();
        [Sheet("Enemies")] public readonly OracleSpec Oracle = new();
        [Sheet("World")] public readonly WaterSpec Water = new();
        [Sheet("World")] public readonly MapSpec Map = new();
        [Sheet("World")] public readonly TrialSpec Trial = new();
        [Sheet("Tactics")] public readonly BossSpec Boss = new();
        [Sheet("Tactics")] public readonly BandSpec Phase1 = new();
        [Sheet("Tactics")] public readonly BandSpec Phase2 = new();
        [Sheet("Tactics")] public readonly BandSpec Phase3 = new();
        [Sheet("Tactics")] public readonly BandSpec Phase4 = new();
        [Sheet("Tactics")] public readonly WeightSpec Phase5 = new();
        [Sheet("Strong")] public readonly WallSpec Wall = new();
        [Sheet("Strong")] public readonly QuakeSpec Quake = new();
        [Sheet("Strong")] public readonly VortexSpec Vortex = new();
        [Sheet("Strong")] public readonly ColumnsSpec Columns = new();
        [Sheet("Strong")] public readonly BeastSpec Beast = new();
        [Sheet("Strong")] public readonly AtlantisSpec Atlantis = new();
        [Sheet("Normals")] public readonly RushSpec Rush = new();
        [Sheet("Normals")] public readonly ComboSpec Combo = new();
        [Sheet("Normals")] public readonly SpinSpec Spin = new();
        [Sheet("Normals")] public readonly BladesSpec Blades = new();
        [Sheet("Normals")] public readonly SurfSpec Surf = new();
        [Sheet("Normals")] public readonly UndertowSpec Undertow = new();
        [Sheet("Normals")] public readonly CoralSpec Coral = new();
        [Sheet("Normals")] public readonly DiveSpec Dive = new();
        [Sheet("Normals")] public readonly BubblesSpec Bubbles = new();
        [Sheet("Harmony")] public readonly StringsSpec Strings = new();
        [Sheet("Harmony")] public readonly SymphonySpec Symphony = new();
    }

    public class HeroSpec
    {
        [Range(1f, 99999f)] public int maxHealth;
        [Range(0.1f, 30f)] public float baseSpeed;
        [Range(.1f, .9f)] public float walkFactor;
        [Range(30f, 240f)] public float walkSteps;
        [Range(30f, 240f)] public float runSteps;
        [Range(0.03f, 1f)] public float dashTime;
        [Range(0f, 5f)] public float hitGrace;
        [Range(0f, 2f)] public float hurtStun;
        [Range(0f, 8f)] public float knockback;
        [Range(0f, 5f)] public float switchLock;
        [Range(1f, 200f)] public float accelerate;
        [Range(1f, 200f)] public float brake;
        [Range(0f, 50f)] public float turnRate;
        [Range(1f, 8f)] public int charges;
    }

    public class InputSpec
    {
        [Range(0f, 1f)] public float morph;
        [Range(0f, 1f)] public float dodge;
        [Range(0f, 1f)] public float special;
        [Range(0f, 1f)] public float basic;
        [Range(0f, 1f)] public float cancel;
        [Range(0f, 1f)] public float dashFollow;
    }

    public class FeelSpec
    {
        [Range(0.6f, 1.6f)] public float movement;
        [Range(0.65f, 1.6f)] public float attackRate;
        [Range(0.5f, 1.5f)] public float startup;
        [Range(0.5f, 1.5f)] public float recovery;
        [Range(0.01f, 3f)] public float comboWindow;
        [Range(1.5f, 5f)] public float dashLength;
        [Range(0.22f, 0.85f)] public float recharge;
        [Range(0.12f, 0.27f)] public float immunity;
        [Range(0f, 1.7f)] public float impact;
        [Range(0f, 1.5f)] public float shake;
        [Range(0f, 1f)] public float volume;
        [Range(0f, 2f)] public float aimAssist;
        [Range(0f, 2f)] public float stickAssist;
    }

    public class ImpactSpec
    {
        [Range(0f, 1f)] public float Blade;
        [Range(0f, 1f)] public float Reap;
        [Range(0f, 1f)] public float Finisher;
        [Range(0f, 1f)] public float Arrow;
        [Range(0f, 1f)] public float Piercer;
        [Range(0f, 1f)] public float Music;
        [Range(0f, 1f)] public float Player;
        [Range(1f, 999f)] public int heavy;
        [Range(0.01f, 2f)] public float duration;
        [Range(0f, 2f)] public float strength;
        [Range(0f, 2f)] public float light;
        [Range(0f, 2f)] public float normal;
        [Range(0f, 1f)] public float defaultStop;
    }

    public class ProjectilesSpec
    {
        [Range(0.1f, 30f)] public float lifetime;
        [Range(0f, 8f)] public float push;
        [Range(0.1f, 3f)] public float hero;
        [Range(0.1f, 3f)] public float boss;
        [Range(0.1f, 3f)] public float enemy;
        [Range(1.1f, 15f)] public float waveWidth;
        [Range(1f, 100f)] public float waveSpeed;
        [Range(0f, 9999f)] public int waveDamage;
        [Range(0f, 9999f)] public int shot;
        [Range(0f, 9999f)] public int power;
        [Range(1f, 100f)] public float speed;
        [Range(0f, 60f)] public float speedBonus;
    }

    public class AssistSpec
    {
        [Range(1f, 90f)] public float maxAngle;
        [Range(0f, 90f)] public float angle;
        [Range(0f, 3f)] public float step;
        [Range(0f, 1f)] public float weight;
        [Range(0f, 2f)] public float bossMargin;
        [Range(0f, 2f)] public float margin;
    }

    public class ScytheSpec
    {
        [Range(0f, 2f)] public float move;
        [Range(0.1f, 15f)] public float reach;
        [Range(0.1f, 6f)] public float pullScale;
        [Range(0f, 8f)] public float heavyPush;
        [Range(0f, 8f)] public float push;
        [Range(0.4f, 8f)] public float pullBoss;
        [Range(0.4f, 8f)] public float pullOther;
    }

    public class ActionSpec
    {
        [Range(0.005f, 5f)] public float windup;
        [Range(0.005f, 5f)] public float active;
        [Range(0.005f, 5f)] public float recovery;
        [Range(-360f, 360f)] public float arc;
        [Range(-8f, 8f)] public float step;
        public Motion Motion => new(windup,active,recovery,arc,step);
    }

    public class HitSpec : ActionSpec
    {
        [Range(0f, 99999f)] public int damage;
    }

    public class MarkSpec
    {
        [Range(0f, 9999f)] public int bonus;
        [Range(0f, 60f)] public float time;
    }

    public class SunBowSpec
    {
        [Range(0f, 2f)] public float move;
        [Range(0f, 9999f)] public int bonus;
        [Range(0f, 90f)] public float morphAngle;
        [Range(0f, 90f)] public float spread;
        [Range(0.05f, 30f)] public float chargeTime;
        [Range(0f, 2f)] public float chargingSpeed;
        [Range(0.01f, 1f)] public float width;
        [Range(0.05f, 6f)] public float giantWidth;
        [Range(1f, 120f)] public float speed;
        [Range(1f, 120f)] public float giantSpeed;
        [Range(0f, 8f)] public float piercePush;
    }

    public class VolleySpec : HitSpec
    {
        [Range(1f, 30f)] public int count;
    }

    public class TwinBladesSpec
    {
        [Range(0f, 2f)] public float move;
        [Range(0.1f, 12f)] public float reach;
        [Range(0f, 6f)] public float push;
        [Range(0.1f, 20f)] public float rushDistance;
        [Range(0.01f, 25f)] public float rushRadiusSq;
        [Range(0f, 8f)] public float rushPush;
    }

    public class LyreSpec
    {
        [Range(0f, 2f)] public float move;
        [Range(0f, 999f)] public int noteBonus;
        [Range(0.1f, 30f)] public float radius;
        [Range(0f, 6f)] public float bonusRadius;
        [Range(0f, 999f)] public int morphBonus;
        [Range(1f, 60f)] public float range;
        [Range(0f, 100f)] public float unlockSq;
        [Range(1f, 120f)] public float speed;
        [Range(0.01f, 3f)] public float width;
        [Range(0f, 6f)] public float push;
        [Range(1f, 99f)] public int notes;
        [Range(0.1f, 300f)] public float duration;
        [Range(0f, 300f)] public float cooldown;
        [Range(0f, 1f)] public float guard;
        [Range(1f, 10f)] public float might;
        [Range(1f, 6f)] public float tempo;
    }

    public class FoesSpec
    {
        [Range(1f, 9999f)] public float poise;
        [Range(0f, 999f)] public float poisePerSec;
        [Range(0f, 30f)] public float poiseDelay;
        [Range(0f, 15f)] public float spawnDelay;
        [Range(1f, 9999f)] public int interrupt;
        [Range(0f, 20f)] public float guard;
        [Range(0f, 10f)] public float brokenStun;
        [Range(0f, 5f)] public float interruptStun;
        [Range(0f, 5f)] public float stun;
        [Range(0f, 5f)] public float guardLight;
        [Range(1f, 100f)] public float alert;
        [Range(0f, 10f)] public float separation;
        [Range(0f, 10f)] public float interruptRecovery;
        [Range(1f, 30f)] public int maxAttackers;
        [Range(0f, 5f)] public float spacing;
    }

    public class PursuerSpec
    {
        [Range(0.1f, 15f)] public float walkSpeed;
        [Range(0.05f, 10f)] public float windup;
        [Range(0f, 99999f)] public int hit;
        [Range(1f, 999999f)] public int hp;
        [Range(0.3f, 12f)] public float reach;
        [Range(0f, 30f)] public float recovery;
        [Range(0.1f, 1f)] public float approach;
        [Range(-1f, 1f)] public float minDot;
    }

    public class OracleSpec
    {
        [Range(1f, 999999f)] public int hp;
        [Range(1f, 40f)] public float range;
        [Range(0f, 30f)] public float recovery;
        [Range(1f, 100f)] public float speed;
        [Range(0f, 9999f)] public int hit;
        [Range(0.05f, 10f)] public float windup;
        [Range(0.1f, 15f)] public float walkSpeed;
        [Range(0.02f, 0.99f)] public float width;
        [Range(1f, 50f)] public float guide;
    }

    public class WaterSpec
    {
        [Range(0.1f, 90f)] public float fogTime;
        [Range(0.1f, 90f)] public float cleanTime;
        [Range(0f, 99999f)] public int damage;
        [Range(0.05f, 10f)] public float interval;
        [Range(0f, 100f)] public float plagueCd;
        [Range(0f, 100f)] public float harmonyCd;
        [Range(0f, 100f)] public float purifyCd;
    }

    public class MapSpec
    {
        [Range(2f, 3f)] public int bridgeMin;
        [Range(2f, 3f)] public int bridgeMax;
        [Range(1f, 2f)] public int cover;
        [Range(1f, 100f)] public int postChance;
        [Range(1f, 100f)] public int detail;
        [Range(0f, 1f)] public int cornerGuard;
    }

    public class TrialSpec
    {
        [Range(0.1f, 10f)] public float altarRange;
        [Range(5f, 30f)] public float ruinsZoom;
        [Range(5f, 30f)] public float arenaZoom;
        [Range(0.1f, 50f)] public float chase;
        [Range(0f, 4f)] public float lead;
        [Range(0f, 4f)] public float aim;
        [Range(15f, 100f)] public int cap;
        [Range(1f, 4.5f)] public float meleeX;
        [Range(0f, 4f)] public float meleeZ;
        [Range(4.5f, 5.5f)] public float rangedZ;
        [Range(-5f, -1f)] public float heroZ;
        [Range(1f, 5f)] public float bossZ;
    }

    public class BossSpec
    {
        [Range(1f, 999999f)] public int hp;
        [Range(1f, 99999f)] public float poise;
        [Range(0f, 60f)] public float guard;
        [Range(0f, 2f)] public float push;
        [Range(0f, 60f)] public float strainDelay;
        [Range(0f, 10f)] public float strainStun;
        [Range(0f, 90f)] public float reply;
        [Range(0f, 99999f)] public float sever;
        [Range(0f, 10f)] public float breakRest;
        [Range(1f, 10f)] public int maxRepeat;
        [Range(1f, 5f)] public int memory;
        [Range(0.02f, 3f)] public float retry;
    }

    public class WeightSpec
    {
        [Range(1f, 1000f)] public int normal;
        [Range(0f, 1000f)] public int strong;
        [Range(0f, 1000f)] public int harmony;
    }

    public class BandSpec : WeightSpec
    {
        [Range(1f, 99f)] public int above;
    }

    public class MoveSpec
    {
        [Range(1f, 100f)] public int threshold;
        [Range(0f, 300f)] public float cooldown;
        [Range(0f, 100f)] public float min;
        [Range(0.1f, 1000f)] public float max;
    }

    public class WallSpec : MoveSpec
    {
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int echoDamage;
        [Range(0f, 99999f)] public int damage;
        [Range(0.01f, 100f)] public float backSpeed;
        [Range(0f, 99999f)] public int replyDamage;
        [Range(0.01f, 100f)] public float warning;
        [Range(0.01f, 100f)] public float speed;
        [Range(0.01f, 100f)] public float echoDelay;
        [Range(0.01f, 100f)] public float rest;
        [Range(0.01f, 100f)] public float echoRest;
        [Range(0f, 0.4f)] public float gapMin;
        [Range(0f, 0.4f)] public float gapMax;
        [Range(0.2f, 5f)] public float halfGap;
    }

    public class QuakeSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float range;
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int replyDamage;
        [Range(0f, 99999f)] public int damage;
        [Range(0.45f, 10f)] public float startup;
        [Range(0.01f, 100f)] public float second;
        [Range(0.01f, 100f)] public float third;
        [Range(0.01f, 100f)] public float speed1;
        [Range(0.01f, 100f)] public float speed2;
        [Range(0.01f, 100f)] public float speed3;
        [Range(0.01f, 100f)] public float reply;
        [Range(0.01f, 100f)] public float replySpeed;
    }

    public class VortexSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 60f)] public float followUp;
        [Range(0.01f, 100f)] public float spacing;
        [Range(0.01f, 100f)] public float reply;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float life;
        [Range(0.01f, 100f)] public float radius;
        [Range(0.01f, 100f)] public float core;
        [Range(0.01f, 100f)] public float strength;
        [Range(0f, 99999f)] public int damage;
        [Range(0.01f, 100f)] public float interval;
        [Range(0.01f, 100f)] public float replyRadius;
        [Range(0f, 99999f)] public int replyDamage;
        [Range(0.01f, 100f)] public float replyInterval;
        [Range(0f, 99999f)] public int replyFinal;
        [Range(0f, 99999f)] public int final;
    }

    public class ColumnsSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0f, 99999f)] public int replyDamage;
        [Range(0f, 99999f)] public int heavy;
        [Range(0f, 99999f)] public int hit;
        [Range(0.01f, 100f)] public float interval;
        [Range(0.01f, 100f)] public float large;
        [Range(0.01f, 100f)] public float small;
        [Range(0.01f, 100f)] public float warning;
        [Range(0.01f, 100f)] public float reply;
        [Range(0.01f, 100f)] public float replyWarn;
        [Range(1f, 20f)] public int count;
    }

    public class BeastSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float life;
        [Range(1f, 12f)] public int count;
        [Range(0.01f, 100f)] public float first;
        [Range(0.01f, 100f)] public float interval;
        [Range(1f, 360f)] public float arc;
        [Range(0.01f, 100f)] public float swing;
        [Range(0.01f, 100f)] public float warn;
        [Range(0.01f, 100f)] public float rootRange;
        [Range(0.01f, 100f)] public float rootTime;
        [Range(0.01f, 100f)] public float thrust;
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int damage;
        [Range(0f, 9999f)] public int swingDamage;
        [Range(1f, 99999f)] public int hp;
        [Range(0.5f, 5f)] public float offset;
    }

    public class AtlantisSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0f, 60f)] public float rest;
        [Range(0.05f, 0.4f)] public float offset;
        [Range(0.01f, 100f)] public float radius;
        [Range(0.01f, 100f)] public float surface;
        [Range(0.01f, 100f)] public float interval;
        [Range(0.01f, 100f)] public float warn;
        [Range(0.01f, 100f)] public float speed;
        [Range(0.01f, 100f)] public float land;
        [Range(0.01f, 100f)] public float slam;
        [Range(0.01f, 100f)] public float windup;
        [Range(0f, 9999f)] public int slamDamage;
        [Range(0f, 9999f)] public int waveDamage;
    }

    public class RushSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float lockTime;
        [Range(0.01f, 100f)] public float maxPath;
        [Range(0.01f, 100f)] public float windup;
        [Range(0.01f, 100f)] public float echoWarn;
        [Range(0.01f, 100f)] public float speed;
        [Range(0.01f, 100f)] public float radius;
        [Range(0f, 99999f)] public int damage;
        [Range(0.01f, 100f)] public float sideDelay;
        [Range(0.01f, 100f)] public float sideTime;
        [Range(0.01f, 100f)] public float sideRange;
        [Range(0.01f, 100f)] public float sideWidth;
        [Range(0f, 99999f)] public int sideDamage;
        [Range(0f, 100f)] public float stun;
    }

    public class ComboSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float approach;
        [Range(0.01f, 100f)] public float speed;
        [Range(1f, 360f)] public float arc1;
        [Range(0.01f, 100f)] public float radius1;
        [Range(0.01f, 100f)] public float warn1;
        [Range(0.01f, 100f)] public float echoWarn;
        [Range(0.01f, 100f)] public float second;
        [Range(1f, 360f)] public float arc2;
        [Range(0.01f, 100f)] public float radius2;
        [Range(0.01f, 100f)] public float warn2;
        [Range(0.01f, 100f)] public float chase;
        [Range(0.01f, 100f)] public float burst;
        [Range(0.01f, 100f)] public float burstSpeed;
        [Range(0.01f, 100f)] public float third;
        [Range(0.01f, 100f)] public float reach;
        [Range(0.01f, 100f)] public float radius3;
        [Range(0.01f, 100f)] public float warn3;
        [Range(0.01f, 100f)] public float echo2;
        [Range(0.01f, 100f)] public float echo3;
        [Range(0f, 9999f)] public int swingDamage;
        [Range(0f, 9999f)] public int slamDamage;
        [Range(0f, 9999f)] public int secondDamage;
        [Range(0.2f, 10f)] public float stopRange;
    }

    public class SpinSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0f, 10f)] public float closeTime;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float sweep;
        [Range(0.01f, 100f)] public float radius;
        [Range(0.01f, 100f)] public float inner;
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int damage;
    }

    public class BladesSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float angle;
        [Range(0.01f, 100f)] public float range;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float interval;
        [Range(0.01f, 100f)] public float speed;
        [Range(0.01f, 100f)] public float depth;
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int damage;
    }

    public class SurfSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float travel;
        [Range(0.01f, 100f)] public float near;
        [Range(0.01f, 100f)] public float far;
        [Range(1f, 360f)] public float arc;
        [Range(0.01f, 100f)] public float radius;
        [Range(0.01f, 100f)] public float windup;
        [Range(0f, 99999f)] public int damage;
        [Range(0f, 5f)] public float aimCost;
        [Range(0.1f, 15f)] public float preferred;
    }

    public class UndertowSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float range;
        [Range(1f, 180f)] public float angle;
        [Range(0f, 99999f)] public int damage;
        [Range(0.01f, 100f)] public float stop;
        [Range(0.01f, 100f)] public float pull;
        [Range(0.01f, 100f)] public float pullTime;
        [Range(0.01f, 100f)] public float follow;
        [Range(1f, 360f)] public float arc;
        [Range(0.01f, 100f)] public float reach;
        [Range(0.01f, 100f)] public float windup;
        [Range(0f, 9999f)] public int swingDamage;
    }

    public class CoralSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float predict;
        [Range(1.2f, 4f)] public float spacing;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float radius;
        [Range(0f, 99999f)] public int damage;
        [Range(0.01f, 100f)] public float life;
        [Range(1f, 99999f)] public int hp;
        [Range(0.25f, 0.75f)] public float collision;
    }

    public class DiveSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0.01f, 100f)] public float track;
        [Range(0.01f, 100f)] public float lockTime;
        [Range(0.01f, 100f)] public float radius;
        [Range(0f, 99999f)] public int damage;
    }

    public class BubblesSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0f, 10f)] public int pairs;
        [Range(1f, 90f)] public float angle;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float life;
        [Range(0.01f, 100f)] public float range;
        [Range(0.01f, 100f)] public float radius;
        [Range(0f, 99999f)] public int damage;
        [Range(0f, 100f)] public float slow;
        [Range(0f, 1f)] public float factor;
        [Range(1f, 99999f)] public int hp;
    }

    public class StringsSpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(1f, 16f)] public int count;
        [Range(0.01f, 100f)] public float interval;
        [Range(0f, 180f)] public float angle;
        [Range(0.01f, 100f)] public float startup;
        [Range(0.01f, 100f)] public float length;
        [Range(0.01f, 100f)] public float width;
        [Range(0f, 99999f)] public int damage;
    }

    public class SymphonySpec : MoveSpec
    {
        [Range(0.1f, 120f)] public float duration;
        [Range(0f, 60f)] public float rest;
        [Range(0f, 10f)] public float start;
        [Range(0.1f, 10f)] public float gap;
    }
}
