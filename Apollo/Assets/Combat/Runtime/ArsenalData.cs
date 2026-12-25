using UnityEngine;
namespace Apollo.Combat
{
    public sealed class ArsenalMove : HitSpec
    {
        [Range(.1f,20)] public float reach;
    }

    public sealed class ArmsSpec
    {
        [Range(.01f,10)] public float parry;
        [Range(.01f,1)] public float guard;
        [Range(.01f,10)] public float counter;
        [Range(.01f,10)] public float charge;
        [Range(.01f,10)] public float axeCharge;
        [Range(.01f,10)] public float bind;
        [Range(.01f,10)] public float tip;
        [Range(.01f,10)] public float tipBonus;
        [Range(.01f,10)] public float spinDecay;
        [Range(.01f,10)] public float spinPeriod;
        [Range(.01f,10)] public float quakeDelay;
        [Range(.01f,10)] public float rainDelay;
        [Range(.01f,10)] public float rainRadius;
        [Range(.01f,10)] public float focus;
        [Range(0,.25f)] public float zoom;
        [Range(0,10)] public float shove;
        [Range(.01f,10)] public float breakPower;
        [Range(.01f,10)] public float flight;
        [Range(.01f,10)] public float recall;
    }

    public sealed partial class BalanceData
    {
        [Sheet("Arsenal")] public readonly ArmsSpec Arms=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove GreatswordMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WhipBladeMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove ShieldSwordMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SunAxeMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove RingsMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove WheelMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove SpearMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove StaffMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FistsMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove HammerMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove FansMorph=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowOne=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowTwo=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowThree=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowFour=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowSpecial=new();
        [Sheet("Arsenal")] public readonly ArsenalMove CrossbowMorph=new();

        internal ArsenalMove[] Moves(int model) => model switch
        {
            4 => new[]{GreatswordOne,GreatswordTwo,GreatswordThree,GreatswordFour,GreatswordSpecial,GreatswordMorph},
            5 => new[]{WhipBladeOne,WhipBladeTwo,WhipBladeThree,WhipBladeFour,WhipBladeSpecial,WhipBladeMorph},
            6 => new[]{ShieldSwordOne,ShieldSwordTwo,ShieldSwordThree,ShieldSwordFour,ShieldSwordSpecial,ShieldSwordMorph},
            7 => new[]{SunAxeOne,SunAxeTwo,SunAxeThree,SunAxeFour,SunAxeSpecial,SunAxeMorph},
            8 => new[]{RingsOne,RingsTwo,RingsThree,RingsFour,RingsSpecial,RingsMorph},
            9 => new[]{WheelOne,WheelTwo,WheelThree,WheelFour,WheelSpecial,WheelMorph},
            10 => new[]{SpearOne,SpearTwo,SpearThree,SpearFour,SpearSpecial,SpearMorph},
            11 => new[]{StaffOne,StaffTwo,StaffThree,StaffFour,StaffSpecial,StaffMorph},
            12 => new[]{FistsOne,FistsTwo,FistsThree,FistsFour,FistsSpecial,FistsMorph},
            13 => new[]{HammerOne,HammerTwo,HammerThree,HammerFour,HammerSpecial,HammerMorph},
            14 => new[]{FansOne,FansTwo,FansThree,FansFour,FansSpecial,FansMorph},
            15 => new[]{CrossbowOne,CrossbowTwo,CrossbowThree,CrossbowFour,CrossbowSpecial,CrossbowMorph},
            _=>throw new System.ArgumentOutOfRangeException(nameof(model))
        };
    }
}
