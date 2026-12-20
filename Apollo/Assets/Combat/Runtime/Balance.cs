using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Apollo.Combat
{
    [AttributeUsage(AttributeTargets.Field)]
    sealed class SheetAttribute : Attribute
    {
        public readonly string file;
        public SheetAttribute(string file) => this.file=file;
    }

    // Read and validate an entire set before switching. Gameplay only reads typed fields.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Balance
    {
        public const string Folder="Assets/Combat/Resources/Balance";
        public const string Header="id,value,分组,参数";
        static BalanceData current;
        public static BalanceData GameData => current ??= Read(Bundled);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => current=null;

        public static string Bundled(string file)
        {
            var asset=Resources.Load<TextAsset>("Balance/"+file);
            if(!asset) throw new InvalidDataException("缺少数值表 "+file+".csv");
            return asset.text;
        }

        public static IEnumerable<string> Files()
        {
            var seen=new HashSet<string>();
            foreach(var section in typeof(BalanceData).GetFields())
            {
                var file=section.GetCustomAttribute<SheetAttribute>().file;
                if(seen.Add(file)) yield return file;
            }
        }

        public static BalanceData Read(Func<string,string> source,Action<string,string[],RangeAttribute,bool> visit=null)
        {
            var data=new BalanceData();
            var tables=new Dictionary<string,Dictionary<string,(object owner, FieldInfo field)>>();
            foreach(var section in typeof(BalanceData).GetFields())
            {
                string file=section.GetCustomAttribute<SheetAttribute>().file;
                if(!tables.TryGetValue(file,out var table)) tables.Add(file,table=new());
                object owner=section.GetValue(data);
                foreach(var field in section.FieldType.GetFields())
                    table.Add(section.Name+"."+field.Name,(owner,field));
            }
            foreach(var item in tables)
            {
                var file=item.Key;
                var remaining=item.Value;
                using var reader=new StringReader(source(file).TrimStart('\uFEFF'));
                if(reader.ReadLine()!=Header) throw new InvalidDataException(file+".csv 表头应为 "+Header);
                int line=1;
                while(reader.ReadLine() is string row)
                {
                    line++;
                    if(string.IsNullOrWhiteSpace(row)) continue;
                    var cols=row.Split(',');
                    string key=cols[0].Trim();
                    string at=$"{file}.csv 第 {line} 行 {key} ";
                    if(cols.Length!=4 || string.IsNullOrWhiteSpace(cols[2]) || string.IsNullOrWhiteSpace(cols[3]))
                        throw new InvalidDataException(at+"需要四列，说明中请使用中文逗号");
                    if(!remaining.Remove(key,out var target))
                        throw new InvalidDataException(at+"编号未知、重复或放错表");
                    var limits=target.field.GetCustomAttribute<RangeAttribute>();
                    bool integer=target.field.FieldType==typeof(int);
                    if(!decimal.TryParse(cols[1],NumberStyles.Float,CultureInfo.InvariantCulture,out decimal number)
                        || number<(decimal)limits.min || number>(decimal)limits.max
                        || (integer && number!=Math.Truncate(number)))
                        throw new InvalidDataException(at+cols[3]+" 范围 "+limits.min+" – "+limits.max+(integer?"，仅整数":""));
                    if(integer) target.field.SetValue(target.owner,(int)number);
                    else target.field.SetValue(target.owner,(float)number);
                    visit?.Invoke(file,cols,limits,integer);
                }
                foreach(var key in remaining.Keys) throw new InvalidDataException(file+".csv 缺少 "+key);
            }
            Check(data);
            return data;
        }

        static void Check(BalanceData d)
        {
            void Require(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
            foreach(var field in typeof(BalanceData).GetFields())
                if(field.GetValue(d) is MoveSpec move)
                    Require(move.min<=move.max,field.Name+" 最近距离不能大于最远距离");
            Require(d.Phase1.above>d.Phase2.above && d.Phase2.above>d.Phase3.above &&
                d.Phase3.above>d.Phase4.above,"选招血量档必须从高到低排列");
            Require(d.Map.bridgeMin<=d.Map.bridgeMax,"最窄桥面不能宽于最宽桥面");
            Require(d.Coral.spacing>=2*d.Coral.collision,"珊瑚间距不能小于阻挡直径");
            Require(d.Spin.radius>=d.Spin.inner,"回旋终点半径不能小于起点半径");
            Require(d.Quake.startup<d.Quake.duration,"海神震怒前摇不能晚于下次选招");
            Require(d.Combo.third+d.Combo.warn3<=d.Combo.duration,"三连击时间需覆盖最后一击");
            Require(d.Blades.startup+d.Blades.interval*2<=d.Blades.duration,"飞刃时间需覆盖最后一枚发射");
            Require(d.Surf.startup+d.Surf.travel+d.Surf.windup<=d.Surf.duration,"踏浪时间需覆盖冲刺和横扫");
            Require(d.Undertow.startup+d.Undertow.pullTime<=d.Undertow.follow,"牵引完成后才能开始横扫");
            Require(d.Strings.startup+(d.Strings.count-1)*d.Strings.interval<=d.Strings.duration,"金弦时间需覆盖最后一根弦");
            Require(d.Columns.warning+(d.Columns.count-1)*d.Columns.interval<=d.Columns.duration,"深海审判时间需覆盖最后一道水柱");
            Require(d.Beast.first+(d.Beast.count-1)*d.Beast.interval+d.Beast.warn<=d.Beast.life,"海兽存续时间需覆盖最后一次攻击");
            Require(d.Symphony.start+(d.Boss.memory-1)*d.Symphony.gap<d.Symphony.rest,"交响回放起点必须在收势之前");
            Require(d.Atlantis.land+d.Atlantis.windup<=d.Atlantis.duration,"亚特兰蒂斯之怒时间需覆盖落地");
            Require(d.Wall.gapMin<=d.Wall.gapMax,"巨浪缺口偏移下限不能大于上限");
            Require(d.Wall.echoRest>=d.Wall.echoDelay,"巨浪首战收招时间不能短于回响延迟");
            Require(d.Surf.near<=d.Surf.far,"踏浪最短位移不能超过最长位移");
            Require(d.Vortex.core<=d.Vortex.radius,"漩涡核心不能超出牵引范围");
            Require(d.Quake.second<d.Quake.third,"震怒第三圈必须晚于第二圈");
            Require(d.Combo.approach<d.Combo.second && d.Combo.second<d.Combo.third,"三连击出招时间顺序错误");
            Require(d.Dive.track+d.Dive.lockTime<=d.Dive.duration,"潜行招式时间需要覆盖追踪与锁定");
            Require(d.Atlantis.rest<=d.Atlantis.duration && d.Symphony.rest<=d.Symphony.duration,"收势起点不能晚于招式结束");
        }

#if UNITY_EDITOR || DEBUG
        public static string DirectoryPath =>
            Application.isEditor ? Path.Combine(Application.dataPath,"Combat","Resources","Balance") :
            Path.GetFullPath(Path.Combine(Application.dataPath,"..","Balance"));

        public static bool TryReload(out string message,Func<string,string> source=null)
        {
            try
            {
                string folder=DirectoryPath;
                string ReadFile(string file)
                {
                    var path=Path.Combine(folder,file+".csv");
                    if(!Application.isEditor && !File.Exists(path)) return Bundled(file);
                    return File.ReadAllText(path);
                }
                var next=Read(source ?? ReadFile);
                current=next;
                message="全部数值已重载，已重开试炼并重置 F4 战斗参数";
                return true;
            }
            catch(Exception e) { message="未应用  "+e.Message; return false; }
        }
#endif
    }
}
