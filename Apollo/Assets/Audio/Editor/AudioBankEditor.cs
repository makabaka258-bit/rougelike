using System;
using Apollo.Audio;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AudioBank))]
public sealed class AudioBankEditor : Editor
{
    const string Path="Assets/Audio/Resources/ApolloAudio.asset";
    static readonly string[] tabs={"通用","弦月镰","长弓","双刀","里拉琴","波塞冬","音乐","环境","配音","界面",
        "日蚀之牙","破晓神盾","赫利俄斯之轮","天穹之柱","泰坦之怒","缪斯之翼"};
    int tab;
    string search="";
    bool emptyOnly;

    [MenuItem("Apollo/音频管理")]
    public static void Open()
    {
        var bank=AssetDatabase.LoadAssetAtPath<AudioBank>(Path);
        if(!bank)
        {
            bank=CreateInstance<AudioBank>();
            AssetDatabase.CreateAsset(bank,Path);
        }
        if(bank.Populate()) { EditorUtility.SetDirty(bank); AssetDatabase.SaveAssetIfDirty(bank); }
        Selection.activeObject=bank;
        EditorGUIUtility.PingObject(bank);
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var bank=(AudioBank)target;
        var entries=serializedObject.FindProperty("entries");
        int count=0;
        for(int i=0;i<entries.arraySize;i++)
        {
            var prop=entries.GetArrayElementAtIndex(i).FindPropertyRelative("id");
            if(bank.Get((SoundId)prop.intValue)?.Assigned==true) count++;
        }
        EditorGUILayout.LabelField("阿波罗   /   音频事件",$"已配置 {count} / {entries.arraySize}",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("拖入 Project 中的音频文件。展开左侧小箭头可设置音量、变体与触发间隔。武器单招留空时沿用通用音效。",MessageType.Info);
        using(new EditorGUILayout.HorizontalScope())
        {
            search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
            emptyOnly=GUILayout.Toggle(emptyOnly,"仅看空位",GUILayout.Width(85));
        }
        bool searching=!string.IsNullOrWhiteSpace(search);
        if(!searching) tab=GUILayout.SelectionGrid(tab,tabs,5);
        else EditorGUILayout.LabelField("跨分类查找 · 中文名称或事件 ID",EditorStyles.miniLabel);
        EditorGUILayout.Space();
        int shown=0;
        string[] names=null;
        for(int i=0;i<entries.arraySize;i++)
        {
            var item=entries.GetArrayElementAtIndex(i);
            var key=item.FindPropertyRelative("id");
            if(key.enumValueIndex<0) continue;
            var id=(SoundId)key.intValue;
            names??=key.enumDisplayNames;
            var title=names[key.enumValueIndex];
            if(emptyOnly && bank.Get(id)?.Assigned==true) continue;
            if(searching)
            {
                if((title+" "+id).IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)<0) continue;
            }
            else if(!title.StartsWith(tabs[tab]+" · ",StringComparison.Ordinal)) continue;

            shown++;
            var label=searching?title:title.Substring(tabs[tab].Length+3);
            var row=EditorGUILayout.GetControlRect(false,EditorGUIUtility.singleLineHeight+3);
            float width=Mathf.Clamp(row.width*.48f,95,230);
            item.isExpanded=EditorGUI.Foldout(new Rect(row.x+12,row.y,width-12,row.height),item.isExpanded,
                new GUIContent(label,id.ToString()),true);
            EditorGUI.PropertyField(new Rect(row.x+width,row.y,row.width-width,row.height),
                item.FindPropertyRelative("clip"),GUIContent.none);
            if(!item.isExpanded) continue;
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(id.ToString(),EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(item.FindPropertyRelative("volume"),new GUIContent("音量"));
                if(AudioBank.Bus(id) is not (AudioBus.Music or AudioBus.Ambience))
                {
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("cooldown"),new GUIContent("间隔（秒）"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("pitchVariation"),new GUIContent("音高浮动"));
                }
                EditorGUILayout.PropertyField(item.FindPropertyRelative("variants"),new GUIContent("额外变体"),true);
                if(Application.isPlaying && GUILayout.Button("在游戏中触发"))
                {
                    var audio=FindAnyObjectByType<GameAudio>();
                    if(!audio || !audio.Play(id)) Debug.Log("未触发。请检查事件音频、暂停与触发间隔。");
                }
            }
        }
        if(shown==0) EditorGUILayout.HelpBox("没有匹配的音频事件。",MessageType.None);
        serializedObject.ApplyModifiedProperties();
    }
}
