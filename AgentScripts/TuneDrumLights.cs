using System;
using UnityEditor;
using UnityEngine;

// 只调战斗预制体内的鼓面光，保留原始素材、击打节拍与地面的治疗圈。
public static class TuneDrumLights
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请先退出 Play");
        const string path="Assets/Prefabs/Unit/Character/Combat/CH0221/CH0221.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fx=root.transform.Find("EX_Root/FX_Local_DM/FX_CH0221_EX01_Motion_Buff_Start");
            void Adjust(string child,float size,float life,Color tint)
            {
                var ps=fx.Find(child).GetComponent<ParticleSystem>();
                var main=ps.main;
                main.startSizeMultiplier=size;
                main.startLifetimeMultiplier=life;
                main.startColor=tint;
                PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
            }
            // 两面鼓的旧溶解环叠在一起会形成持续的白色圆盘。
            Adjust("CH_Drum/dissolve_ring_1",.16f,.22f,new Color(.46f,.29f,.045f,.42f));
            Adjust("CH_Drum/dissolve_ring_2",.16f,.22f,new Color(.22f,.34f,.49f,.42f));
            Adjust("CH_Drum/dissolve_ring",.27f,.34f,new Color(.64f,.19f,.38f,.52f));
            Adjust("CH_Drum/dissolve_ring_pattern_1",.31f,.28f,new Color(.52f,.41f,.16f,.45f));
            Adjust("drop_flare",.65f,.5f,new Color(.84f,.68f,.23f,.48f));
            foreach(var p in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=p.main;
                if(p.name.StartsWith("spot_light_")) main.startColor=new Color(.5f,.43f,.28f,.36f);
                else if(p.name.StartsWith("drum_cymbal_highlight_")) main.startColor=new Color(.34f,.27f,.14f,0);
                else continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(p);
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);
            return "CH0221 鼓面与舞台灯";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
