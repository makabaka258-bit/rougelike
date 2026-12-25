using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Apollo.Combat;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class BalanceEditor : EditorWindow
{
    sealed class Row
    {
        public string file, key, group, title, value, original;
        public RangeAttribute limits;
        public bool integer;
        public bool Changed => value!=original;
        public string Line => string.Join(",",key,value.Trim(),group,title);
    }

    readonly Dictionary<string,string> sources=new();
    readonly List<Row> rows=new();
    readonly Dictionary<string,string> names=new()
    {
        {"Hero","角色与手感"},
        {"Arsenal","六把变形武器"},
        {"Scythe","弦月镰"},
        {"SunBow","长弓"},
        {"TwinBlades","双刀"},
        {"Lyre","里拉琴"},
        {"Enemies","普通敌人"},
        {"World","场景与神力"},
        {"Tactics","波塞冬 · 选招"},
        {"Strong","波塞冬 · 强力"},
        {"Normals","波塞冬 · 普通"},
        {"Harmony","波塞冬 · 琴律"},
    };
    string selected="Hero", search="", message;
    bool error, onlyChanged;
    Vector2 scroll, menu;
    string PathOf(string file) => Balance.Folder+"/"+file+".csv";
    [MenuItem("Apollo/游戏数值")]
    public static void Open()
    {
        var window=GetWindow<BalanceEditor>("阿波罗 · 游戏数值");
        window.minSize=new Vector2(740,440);
        window.Show();
    }

    void OnEnable()
    {
        saveChangesMessage="有未保存的数值改动。保存前会校验整套数据。";
        Load();
    }
    void Load()
    {
        try
        {
            var temp=new List<Row>();
            var raw=Balance.Files().ToDictionary(file=>file,file=>File.ReadAllText(PathOf(file)));
            Balance.Read(file=>raw[file],(file,c,limits,integer)=>temp.Add(new Row {
                file=file, key=c[0].Trim(), value=c[1], original=c[1], group=c[2], title=c[3],
                limits=limits, integer=integer
            }));
            rows.Clear();
            rows.AddRange(temp);
            sources.Clear();
            foreach(var entry in raw) sources.Add(entry.Key,entry.Value);
            error=false;
            message=$"已校验 {raw.Count} 张表，共 {rows.Count} 项。保存后，播放中按 F8 重开并应用。";
            hasUnsavedChanges=false;
        }
        catch(Exception ex) { Fail(ex); }
    }
    void Fail(Exception ex) { error=true; message=ex.Message; }

    public override void SaveChanges()
    {
        try
        {
            var edits=rows.Where(r=>r.Changed).Select(r=>r.file).Distinct().ToArray();
            var pending=new Dictionary<string,string>(sources);
            foreach(var entry in sources)
                if(File.ReadAllText(PathOf(entry.Key))!=entry.Value)
                    throw new IOException(entry.Key+".csv 已在外部改变，请先对照改动，重新读取后再保存。");
            foreach(var file in edits)
            {
                if(rows.Any(r=>r.file==file && r.value.IndexOfAny(new[]{',','\r','\n'})>=0))
                    throw new InvalidDataException(file+" 请使用小数点，不能包含逗号或换行。");
                pending[file]=Balance.Header+"\n"+string.Join("\n",rows.Where(r=>r.file==file).Select(r=>r.Line))+"\n";
            }
            Balance.Read(file=>pending[file]);
            foreach(var file in edits)
            {
                string path=PathOf(file);
                string temp=path+".tmp";
                File.WriteAllText(temp,pending[file],new UTF8Encoding(true));
                File.Replace(temp,path,null);
                sources[file]=pending[file];
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            foreach(var r in rows) r.original=r.value;
            error=false;
            message="已校验并保存。训练庭按 F8 重开应用，普通版需重新构建。";
            base.SaveChanges();
        }
        catch(Exception ex) { Fail(ex); }
    }

    void OnGUI()
    {
        EditorGUILayout.Space(6);
        using(new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("  阿波罗  /  游戏数值",EditorStyles.boldLabel,GUILayout.Width(160));
            string q=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField,GUILayout.MinWidth(115));
            if(q!=search) { search=q; scroll=Vector2.zero; }
            onlyChanged=GUILayout.Toggle(onlyChanged,"仅改动",GUILayout.Width(66));
            if(GUILayout.Button("打开表目录",GUILayout.Width(90))) EditorUtility.RevealInFinder(Path.GetFullPath(Balance.Folder+"/"+selected+".csv"));
            if(GUILayout.Button("重新读取",GUILayout.Width(80)) && (!hasUnsavedChanges ||
                EditorUtility.DisplayDialog("重新读取","放弃面板中尚未保存的数值？","读取","取消"))) Load();
            using(new EditorGUI.DisabledScope(!hasUnsavedChanges))
                if(GUILayout.Button("校验并保存",GUILayout.Width(98))) { GUI.FocusControl(null); SaveChanges(); }
        }
        EditorGUILayout.HelpBox(message??"",error?MessageType.Error:MessageType.Info);
        using(new EditorGUILayout.HorizontalScope())
        {
            using(var sidebar=new EditorGUILayout.ScrollViewScope(menu,GUILayout.Width(157)))
            {
                menu=sidebar.scrollPosition;
                foreach(var item in names)
                {
                    GUI.backgroundColor=selected==item.Key && search=="" ? new Color(.45f,.84f,1) : Color.white;
                    if(GUILayout.Button(item.Value,GUILayout.Height(29)))
                    {
                        selected=item.Key;
                        search="";
                        onlyChanged=false;
                        GUI.FocusControl(null);
                        scroll=Vector2.zero;
                    }
                }
                GUI.backgroundColor=Color.white;
                GUILayout.Space(12);
                GUILayout.Label("  中文名或编号搜索",EditorStyles.miniLabel);
                GUILayout.Label("  例如  巨浪 / 冷却",EditorStyles.miniLabel);
                GUILayout.Label("  时间为秒，距离为米",EditorStyles.miniLabel);
            }
            using(var body=new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll=body.scrollPosition;
                string group=null;
                foreach(var row in rows)
                {
                    if(onlyChanged && !row.Changed) continue;
                    if(string.IsNullOrWhiteSpace(search))
                    {
                        if(!onlyChanged && row.file!=selected) continue;
                    }
                    else if((names[row.file]+row.group+row.title+row.key).IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)<0) continue;
                    if(row.group!=group)
                    {
                        group=row.group;
                        GUILayout.Space(5);
                        EditorGUILayout.LabelField(group+"    /    "+row.file+".csv",EditorStyles.boldLabel);
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(new GUIContent(row.title,row.key),GUILayout.Width(198));
                        var input=EditorGUILayout.TextField(row.value,GUILayout.Width(77));
                        if(input!=row.value) { row.value=input; hasUnsavedChanges=true; }
                        GUILayout.Label((row.integer?"整数  ":"")+"["+row.limits.min+" – "+row.limits.max+"]",EditorStyles.miniLabel,GUILayout.Width(116));
                        GUILayout.Label(row.key,EditorStyles.miniLabel);
                        using(new EditorGUI.DisabledScope(!row.Changed))
                            if(GUILayout.Button("撤回",GUILayout.Width(45))) { row.value=row.original; GUI.FocusControl(null); }
                    }
                }
                if(group==null) GUILayout.Label("没有匹配的参数");
            }
        }
    }
}

// Bundle the same validated sheets in all builds. Give Windows developers editable copies.
public sealed class BalanceBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder=>0;
    public void OnPreprocessBuild(BuildReport report)
    {
        try { Balance.Read(Balance.Bundled); }
        catch(Exception ex) { throw new BuildFailedException("数值配置无效  "+ex.Message); }
    }
    public void OnPostprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.StandaloneWindows64 ||
           (report.summary.options & BuildOptions.Development)==0) return;
        string dir=Path.Combine(Path.GetDirectoryName(report.summary.outputPath),"Balance");
        Directory.CreateDirectory(dir);
        foreach(string file in Balance.Files())
        {
            string dest=Path.Combine(dir,file+".csv");
            if(!File.Exists(dest)) File.Copy(Balance.Folder+"/"+file+".csv",dest);
            else if(File.ReadAllText(dest)!=File.ReadAllText(Balance.Folder+"/"+file+".csv"))
                Debug.LogWarning("已保留开发版外部数值表，可能与新版本不同  "+dest);
        }
    }
}
