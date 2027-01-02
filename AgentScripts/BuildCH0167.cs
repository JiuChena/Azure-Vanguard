using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using BehaviorEditor;
using Business.Effects;
using Business.Gameplay.Unit;
using Business.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

// 仅在编辑模式运行。按样板复制能力与标签，用目标模型重新生成动作、绑定和运行时轨道。
public static class BuildCH0167
{
    const string Id = "CH0167";
    const string Model = "Assets/Art/Unit/Character/玲纱/CH0167/CH0167.fbx";
    const string Base = "Assets/Prefabs/Unit/Character/";
    static string Lua => Directory.Exists("Assets/Scripts/LuaScripts/Combat")
        ? "Assets/Scripts/LuaScripts/Combat/" : "Assets/LuaScripts/Combat/";
    const string Vfx = "Assets/_Experiment/BAEffects/CH0167/Prefabs/FX_CH0167_";
    const string Muzzle = "bone_root/Bip001/Bip001_Weapon/fire_01";
    const string Hsm = "Assets/Configurations/Abilities/BetterHSMAbility_CH0167.asset";
    const string Config = "Assets/Configurations/Unit/Character/CH0167.asset";
    static Dictionary<string, AnimationClip> clips;
    static T Load<T>(string path) where T : Object
    {
        var result = AssetDatabase.LoadAssetAtPath<T>(path);
        return result ? result : throw new Exception(path);
    }

    static void Folder(string dir)
    {
        if (AssetDatabase.IsValidFolder(dir)) return;
        int i = dir.LastIndexOf('/');
        Folder(dir.Substring(0,i));
        AssetDatabase.CreateFolder(dir.Substring(0,i),dir.Substring(i+1));
    }

    static void Address(string path, string group, string address)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var g = settings.FindGroup(group) ?? throw new Exception(group);
        var sample = g.entries.Single(x=>x.address == address.Replace(Id,"CH0209"));
        var e = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path),g);
        e.address = address;
        foreach (var label in sample.labels) e.SetLabel(label,true);
        EditorUtility.SetDirty(g);
    }

    static void Sprite(string file, string group, string key)
    {
        string source = "Assets/Art/Sprites/角色相关图标/CH0167/"+file+".png";
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var sample = settings.FindGroup("Sprite-Character-"+group).entries.Single(e=>e.address==key+"CH0209");
        string path = sample.AssetPath.Replace("CH0209",Id);
        if (!AssetDatabase.LoadMainAssetAtPath(path) && !AssetDatabase.CopyAsset(source,path))
            throw new Exception(path);
        var old = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(source));
        if (old!=null && old.address==key+Id) settings.RemoveAssetEntry(old.guid);
        var tex = (TextureImporter)AssetImporter.GetAtPath(path);
        if (tex.textureType != TextureImporterType.Sprite || tex.spriteImportMode != SpriteImportMode.Single)
        {
            tex.textureType = TextureImporterType.Sprite;
            tex.spriteImportMode = SpriteImportMode.Single;
            tex.mipmapEnabled = false;
            tex.alphaIsTransparency = true;
            tex.SaveAndReimport();
        }
        Load<Sprite>(path);
        Address(path,"Sprite-Character-"+group,key+Id);
    }

    static void Set(Object obj, string field, Object value)
    {
        var so = new SerializedObject(obj);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Register()
    {
        Address("Assets/Module/Unit/Character/ConfigTables/Growth/CH0167_BaseStatsTable.bytes",
                "ConfigTables","ConfigTables/CH0167_BaseStatsTable");
        Address(Config,"Configuration-UnitConfig",Id);
        Sprite("Student_Portrait_CH0167_Small","Avatar-Small","CHAvatar_Small_");
        Sprite("Student_Portrait_CH0167_Collection","Avatar-Collection","CHAvatar_Collection_");
        Sprite("Student_Portrait_CH0167","Avatar-SpecialPopup","CHAvatar_SpecialPopup_");
        Sprite("Lobbyillust_Icon_CH0167_01_Small","Avatar-PlayerAvatar","CHAvatar_PlayerAvatar_");
        Sprite("Weapon_Icon_CH0167","Weapon-Icon","CHWeapon_");
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        const string group = "LuaScripts-Combat-Effects-CH0167";
        var g = settings.FindGroup(group) ?? settings.CreateGroup(group,false,false,true,
            settings.FindGroup(group.Replace(Id,"CH0209")).Schemas.ToList());
        foreach (string file in Directory.GetFiles(Lua+"Effects/"+Id,"*.lua.txt"))
        {
            string p = file.Replace('\\','/');
            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(p),g);
            entry.address = p.Substring(Lua.Length,p.Length-Lua.Length-8);
        }
        EditorUtility.SetDirty(g);
        EditorUtility.SetDirty(settings);
    }

    static void FaceWindow(TimelineAsset tl, PlayableDirector dir, AnimationClip anim)
    {
        // 与录屏的伸展笑脸和 EX 收枪对齐，普通眨眼、星星眼仍由带眼球的常态网格承接。
        int first, end;
        if (anim.name==Id+"_Formation_Pickup") { first=96; end=363; }
        else if (anim.name==Id+"_Exs") { first=0; end=85; }
        else return;
        for (int i=0;i<2;i++)
        {
            bool normal=i==0;
            var face=dir.transform.Find(Id+(normal?"_Body_Face_Outline":"_Body_Face01_Outline"));
            var track=tl.CreateTrack<ActivationTrack>(null,face.name);
            dir.SetGenericBinding(track,face.gameObject);
            track.postPlaybackState=normal?ActivationTrack.PostPlaybackState.Active:ActivationTrack.PostPlaybackState.Inactive;
            void Window(double from,double to)
            {
                if (to<=from) return;
                var clip=track.CreateDefaultClip();
                clip.start=from;
                clip.duration=to-from;
            }
            if (normal)
            {
                Window(0,first/30d);
                Window(end/30d,anim.length);
            }
            else Window(first/30d,end/30d);
        }
    }

    static TimelineAsset Timeline(string path, PlayableDirector dir, AnimationClip anim)
    {
        Folder(path.Substring(0,path.LastIndexOf('/')));
        var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
        if (!tl)
        {
            tl = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(tl,path);
        }
        foreach (var track in tl.GetRootTracks().ToArray()) tl.DeleteTrack(track);
        var tr = tl.CreateTrack<AnimationTrack>(null,"Animation");
        tr.CreateClip(anim).duration = anim.length;
        dir.SetGenericBinding(tr,dir.GetComponent<Animator>());
        FaceWindow(tl,dir,anim);
        EditorUtility.SetDirty(tl);
        return tl;
    }

    static void Export(TimelineAsset tl, PlayableDirector dir, string path, UnitConfig unit)
    {
        // 与行为编辑器共用编译器目录和提交过程。任何警告均中止接线。
        var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetType("BehaviorEditor.BehaviorExportContext")!=null);
        var type = assembly.GetType("BehaviorEditor.BehaviorExportContext");
        foreach (var audio in tl.GetOutputTracks().OfType<AudioTrack>())
        {
            if (!dir.TryGetComponent<AudioSource>(out var source))
            {
                source = dir.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
            }
            dir.SetGenericBinding(audio,source);
        }
        var context = Activator.CreateInstance(type,tl,dir,dir.transform,new BehaviorPlaybackSettings());
        var export = assembly.GetType("BehaviorEditor.BehaviorTrackCompilerCatalog").GetMethod("TryExport");
        foreach (var track in tl.GetOutputTracks())
            if (!(bool)export.Invoke(null,new object[]{track,context})) throw new Exception(track.name);
        var clip = AssetDatabase.LoadAssetAtPath<BehaviorClip>(path);
        if (!clip)
        {
            clip = ScriptableObject.CreateInstance<BehaviorClip>();
            AssetDatabase.CreateAsset(clip,path);
        }
        type.GetMethod("CommitTo").Invoke(context,new object[]{clip});
        var errors = (IEnumerable<string>)type.GetProperty("Warnings").GetValue(context);
        if (errors.Any()) throw new Exception(path+string.Join(",",errors));
        if (clip.trackData.Count < 1) throw new Exception(path);
        EditorUtility.SetDirty(clip);
        if (!unit.BehaviorClips.Contains(clip)) unit.BehaviorClips.Add(clip);
    }

    static void Event(TimelineAsset tl, TextAsset lua, string entry, string bone, params double[] times)
    {
        var tr = tl.CreateTrack<BehaviorTimelineEventTrack>(null,entry);
        foreach (double time in times)
        {
            var c = tr.CreateDefaultClip();
            c.start = time;
            c.duration = .04;
            var e = ((BehaviorTimelineEventClipAsset)c.asset).eventData;
            e.luaScript = lua;
            e.luaEntry = entry;
            e.referenceBone = bone;
            EditorUtility.SetDirty(c.asset);
        }
    }

    static void Hits(TimelineAsset tl, TextAsset lua, string entry, float radius, params double[] times)
    {
        var tr = tl.CreateTrack<BehaviorTimelineHitboxTrack>(null,entry);
        foreach (double time in times)
        {
            var c = tr.CreateDefaultClip();
            c.start = time;
            c.duration = .15;
            var h = ((BehaviorTimelineHitboxClipAsset)c.asset).hitboxData;
            h.shape = HitboxShape.Sphere;
            h.size = Vector3.one*radius;
            h.luaScript = lua;
            h.luaEntry = entry;
            h.name = entry;
            EditorUtility.SetDirty(c.asset);
        }
    }

    static GameObject Fx(Transform parent, string path)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path+".prefab"),parent);
        obj.transform.localPosition = Vector3.zero;
        obj.SetActive(false);
        return obj;
    }

    static void Flash(TimelineAsset tl, PlayableDirector dir, GameObject fx, double duration, params double[] times)
    {
        var tr = tl.CreateTrack<ActivationTrack>(null,fx.name);
        tr.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
        dir.SetGenericBinding(tr,fx);
        foreach (var time in times)
        {
            var c = tr.CreateDefaultClip();
            c.start = time;
            c.duration = duration;
        }
    }

    static void Sound(TimelineAsset tl, string name, float volume, params double[] times)
    {
        var sound = Load<AudioClip>(AssetDatabase.FindAssets(name+" t:AudioClip")
            .Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name)
            .OrderBy(p=>p.StartsWith("Assets/Art/")?0:1).First());
        var tr = tl.CreateTrack<AudioTrack>(null,name);
        var props = new SerializedObject(tr);
        props.FindProperty("m_TrackProperties.volume").floatValue = volume;
        props.ApplyModifiedPropertiesWithoutUndo();
        foreach (double time in times)
        {
            var c = tr.CreateClip(sound);
            c.start = time;
            c.duration = Math.Min(sound.length,tl.GetOutputTracks().OfType<AnimationTrack>().First().end-time);
        }
    }

    // 每轮三枪。前八帧提供首枪，随后从头播放本人的双后坐，尾部在第 36 帧接拉栓。
    static readonly double[] AttackShots = {5/30d,13/30d,21/30d};

    static void SetAttackCycle(TimelineAsset tl, AnimationClip delay)
    {
        var track = tl.GetOutputTracks().OfType<AnimationTrack>().Single();
        var firing = track.GetClips().Where(c=>c.animationClip.name==Id+"_Normal_Attack_Ing")
            .OrderBy(c=>c.start).ToArray();
        var ing = firing.First();
        var follow = firing.Length==1 ? track.CreateClip(ing.animationClip) : firing[1];
        ing.duration = 11/30d;
        follow.start = 8/30d;
        follow.duration = 28/30d;
        ing.blendOutDuration = follow.blendInDuration = 3/30d;
        var recovery = track.GetClips().SingleOrDefault(c=>c.animationClip==delay) ?? track.CreateClip(delay);
        recovery.start = follow.end;
        recovery.duration = delay.length;
        var meta = tl.GetOutputTracks().OfType<BehaviorTimelineMetaTrack>().Single().GetClips().Single();
        meta.duration = recovery.end;
        var events = tl.GetOutputTracks().OfType<BehaviorTimelineEventTrack>().Single(t=>t.name=="fire");
        var flash = tl.GetOutputTracks().OfType<ActivationTrack>().Single(t=>t.name=="Generic_Shoot_Muzzle");
        // 只取原声第二响前的低谷至尾音。一次性声音播至自然结束，不依赖窗口截断。
        const string burstSound = "SFX_Common_SG_Auto_CH0167_01";
        if (!tl.GetOutputTracks().OfType<AudioTrack>().Any(t=>t.name==burstSound))
            Sound(tl,burstSound,.72f,AttackShots);
        var burst = tl.GetOutputTracks().OfType<AudioTrack>().Single(t=>t.name==burstSound);
        var fires = events.GetClips().OrderBy(c=>c.start).ToArray();
        var flashes = flash.GetClips().OrderBy(c=>c.start).ToArray();
        var sounds = burst.GetClips().OrderBy(c=>c.start).ToArray();
        for (int i=0;i<AttackShots.Length;i++)
        {
            var shot = i<fires.Length ? fires[i] : events.CreateDefaultClip();
            if (i>=fires.Length)
            {
                EditorUtility.CopySerialized(fires[0].asset,shot.asset);
                EditorUtility.SetDirty(shot.asset);
            }
            var muzzle = i<flashes.Length ? flashes[i] : flash.CreateDefaultClip();
            var auto = i<sounds.Length ? sounds[i] : burst.CreateClip(((AudioPlayableAsset)sounds[0].asset).clip);
            shot.start = muzzle.start = AttackShots[i];
            shot.duration = .04;
            muzzle.duration = .18;
            auto.start = AttackShots[i] - .025;
            auto.clipIn = .315;
            auto.duration = .24;
        }
        const string pumpSound = "SFX_Common_SG_Delay_CH0167_01";
        if (!tl.GetOutputTracks().OfType<AudioTrack>().Any(t=>t.name==pumpSound))
            Sound(tl,pumpSound,.4f,recovery.start);
        var sound = tl.GetOutputTracks().OfType<AudioTrack>().Single(t=>t.name==pumpSound);
        var pump = sound.GetClips().Single();
        pump.start = recovery.start;
        pump.duration = Math.Min(((AudioPlayableAsset)pump.asset).clip.length,recovery.duration);
        foreach (var t in new TrackAsset[]{track,meta.GetParentTrack(),events,flash,burst,sound}) EditorUtility.SetDirty(t);
        EditorUtility.SetDirty(tl);
    }

    // 已接入的角色只重导普攻，移除旧的重复双响轨及其绑定。
    public static string UpdateAttack()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请先退出 Play");
        const string folder = Base+"Combat/"+Id+"/";
        var tl = Load<TimelineAsset>(folder+"Timelines/NormalAttacking.playable");
        var unit = Load<CharacterUnitConfig>(Config);
        var dir = Load<GameObject>(folder+Id+".prefab").GetComponent<PlayableDirector>();
        var delay = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .Single(a=>a.name==Id+"_Normal_Attack_Delay");
        const string path = folder+"BehaviorClips/NormalAttacking.asset";
        var clip = Load<BehaviorClip>(path);
        if (!unit.BehaviorClips.Contains(clip)) throw new InvalidOperationException(path);
        var duplicate = tl.GetOutputTracks().OfType<AudioTrack>()
            .SingleOrDefault(t=>t.name=="SFX_Common_SG_Auto_CH0167_02");
        if (duplicate)
        {
            dir.ClearGenericBinding(duplicate);
            if (!tl.DeleteTrack(duplicate)) throw new InvalidOperationException("重复音轨删除失败");
            PrefabUtility.SavePrefabAsset(dir.gameObject);
        }
        SetAttackCycle(tl,delay);
        Export(tl,dir,path,unit);
        var segments = clip.trackData.OfType<AnimationTrackData>().Single().segments;
        if (segments.Length!=3 || segments[2].clip!=delay || clip.playbackSettings.wrapMode!=WrapMode.Loop
            || !Mathf.Approximately(segments[1].startTime,8/30f)
            || !Mathf.Approximately(segments[2].startTime,36/30f)
            || clip.trackData.OfType<EventTrackData>().Single().events.Length!=AttackShots.Length
            || !Mathf.Approximately(clip.playbackSettings.duration,segments[2].startTime+delay.length))
            throw new InvalidOperationException("普攻循环与动画片段不符");
        AssetDatabase.SaveAssets();
        return string.Join(", ",segments.Select(s=>s.clip.name+"@"+s.startTime))+" / "+clip.playbackSettings.duration;
    }

    static void Combat(GameObject obj, GameObject sample, PlayableDirector dir, string folder)
    {
        var config = Load<CharacterUnitConfig>(Config);
        var so = new SerializedObject(config);
        so.FindProperty("unitId").stringValue = Id;
        so.FindProperty("unitName").stringValue = "Reisa";
        so.FindProperty("normalAttackHitEffectId").intValue = 1670101;
        var hitSounds = so.FindProperty("normalAttackHitSounds");
        hitSounds.arraySize = 3;
        for (int i=0;i<hitSounds.arraySize;i++)
            hitSounds.GetArrayElementAtIndex(i).objectReferenceValue =
                Load<AudioClip>("Assets/Art/AudioClips/武器/Hit/AudioClip/SFX_Common_Hit_Mech_Short_0"+(i+1)+".wav");
        so.FindProperty("normalAttackHitVolume").floatValue = .38f;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(config,"skillPolicy",Load<TextAsset>(Lua+Id+"_SkillPolicy.lua.txt"));
        Set(Load<Object>(Hsm),"_unitConfig",config);
        var lua = Load<TextAsset>(Lua+Id+"_Skills.lua.txt");
        var muzzle = obj.transform.Find(Muzzle);
        var anchor = EditorUtility.CreateGameObjectWithHideFlags("GroundFX", HideFlags.None).transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(anchor.gameObject,obj.scene);
        anchor.SetParent(obj.transform,false);
        var zone = Fx(anchor,Vfx+"Ex01_Hit_Debuff");
        zone.name = "Marked";
        zone.transform.localPosition = Vector3.up*.03f;
        foreach (var source in sample.GetComponents<Component>().Where(x=>x is AnimatorSegmentPlayer ||
            x is UnityEngine.AI.NavMeshAgent || x.GetType().Name=="GameplayAbilitySystem"))
        {
            var dst = obj.AddComponent(source.GetType());
            EditorUtility.CopySerialized(source,dst);
            if (source.GetType().Name != "GameplayAbilitySystem") continue;
            var gas = new SerializedObject(dst);
            var defs = gas.FindProperty("_abilityDefinitions");
            for (int i=0;i<defs.arraySize;i++)
            {
                var d = defs.GetArrayElementAtIndex(i);
                if (d.objectReferenceValue.name=="BetterHSMAbility_CH0209") d.objectReferenceValue = Load<Object>(Hsm);
            }
            gas.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.CopySerialized(sample.GetComponentInChildren<CapsuleCollider>(),
            obj.transform.Find("bone_root/Bip001/Bip001 Pelvis").gameObject.AddComponent<CapsuleCollider>());
        Folder(folder+"/BehaviorClips");
        config.BehaviorClips.Clear();
        foreach (var pair in new Dictionary<string,string>{
            {"NormalIdle","Normal_Idle"},{"Move","Move_Ing"},{"MoveEndToNormal","Move_End_Normal"},
            {"NormalAttackStart","Normal_Attack_Start"},{"NormalAttacking","Normal_Attack_Ing"},
            {"NormalAttackEnd","Normal_Attack_End"},{"NormalReload","Normal_Reload"},{"Death","Vital_Death"},
            {"Talent","Normal_Callsign"},{"Skill","Public01"},{"EX","Exs"}})
        {
            string key = pair.Key;
            var anim = clips[Id+"_"+pair.Value];
            var tl = Timeline(folder+"/Timelines/"+key+".playable",dir,anim);
            var meta = tl.CreateTrack<BehaviorTimelineMetaTrack>(null,"Playback").CreateDefaultClip();
            meta.duration = anim.length;
            if (key=="NormalIdle"||key=="NormalAttacking"||key=="Move")
                ((BehaviorTimelineMetaClipAsset)meta.asset).wrapMode = WrapMode.Loop;
            EditorUtility.SetDirty(meta.asset);
            if (key=="NormalAttacking")
            {
                Event(tl,lua,"fire",Id+"/"+Muzzle,AttackShots);
                Flash(tl,dir,Fx(muzzle,"Assets/Art/VFX/General/Gun/Generic_Shoot_Muzzle"),.2,AttackShots);
                SetAttackCycle(tl,clips[Id+"_Normal_Attack_Delay"]);
            }
            if (key=="Talent")
            {
                Event(tl,lua,"talent","",.2);
                Sound(tl,"SFX_CH0167_Add",.45f,.2);
            }
            if (key=="Skill")
            {
                Flash(tl,dir,Fx(obj.transform,Vfx+"Public_Buff_Start"),2.1,22/30d);
                Event(tl,lua,"pool","",22/30d);
                Hits(tl,lua,"skillHit",10,23/30d);
                Sound(tl,"SFX_CH0167_Public",.85f,1/30d);
            }
            if (key=="EX")
            {
                Event(tl,lua,"aim","",.01);
                // 特效的 Pos 已含三枪的左右偏转。按出膛帧采样枪口，避免后坐和收枪再次带动粒子。
                double[] fire = {14/30d,33/30d,68/30d};
                var positions = new[]{new Vector3(.22f,.60f,.38f),new Vector3(-.12f,.60f,.40f),new Vector3(.05f,.58f,.42f)};
                for (int i=0;i<3;i++)
                {
                    var fx = Fx(obj.transform,Vfx+"Ex01_Muzzle_0"+(i+1));
                    var origin = fx.transform.Find("Pos");
                    // 收窄左右两枪，保持锁定目标在弹幕内，降低高亮烟团对目标的遮挡。
                    fx.transform.localRotation = Quaternion.Euler(0,(1-i)*7f,0)*Quaternion.Inverse(origin.localRotation);
                    fx.transform.localPosition = positions[i]-fx.transform.localRotation*origin.localPosition;
                    foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        // 两片深色冲击烟在俯视镜头下会盖住敌人。只在这套角色实例上关闭。
                        if (ps.name.StartsWith("smoke_"))
                        {
                            ps.gameObject.SetActive(false);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(ps.gameObject);
                            continue;
                        }
                        bool line = ps.name.StartsWith("Hit_");
                        if (!line && !ps.name.StartsWith("fire ") && ps.name!="Smoke") continue;
                        var main = ps.main;
                        main.startColor = line ? new Color(1,.78f,.43f,.8f) : new Color(.76f,.45f,.22f,.15f);
                        main.startSizeMultiplier *= line ? .84f : .49f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
                    }
                    Flash(tl,dir,fx,new[]{2.16,1.9,1.77}[i],fire[i]);
                }
                Hits(tl,lua,"exHit",8.5f,fire.SelectMany(t=>new[]{t,t+.16}).ToArray());
                Flash(tl,dir,Fx(obj.transform,Vfx+"Ex01_Shot_Particle"),4.03,0);
                var finish = Fx(obj.transform,Vfx+"Ex01_Buff_Start");
                foreach (var audio in finish.GetComponentsInChildren<AudioSource>(true)) audio.playOnAwake = false;
                Flash(tl,dir,finish,1.6,100/30d);
                for (int i=0;i<3;i++)
                {
                    Sound(tl,"SFX_Common_SG_0"+(1+i),.55f,fire[i]-1/30d);
                    Sound(tl,"SFX_CH0167_Shot_EFX_Add",.35f,fire[i]);
                }
                Sound(tl,"SFX_CH0167_Shot_Add",.7f,13/30d,32/30d);
                Sound(tl,"SFX_CH0167_Shot_Add_Last",.75f,67/30d);
                Sound(tl,"SFX_Common_SG_Delay_CH0167_02",.45f,44/30d);
                Sound(tl,"SFX_CH0167_Ex_Buff",.75f,3.3);
                Sound(tl,"SFX_CH0167_Add",.45f,3.3);
            }
            Export(tl,dir,folder+"/BehaviorClips/"+key+".asset",config);
        }
        EditorUtility.SetDirty(config);
    }

    static void Make(string panel)
    {
        bool battle = panel=="Combat";
        string folder = Base+(battle?"Combat/"+Id:"Non-Combat/"+Id+"/"+panel);
        string path = folder+"/"+Id+".prefab";
        var sample = Load<GameObject>(path.Replace(Id,"CH0209"));
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Model),scene);
            PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            obj.transform.Find(Id+"_Body_Face01_Outline").gameObject.SetActive(false);
            foreach (var t in obj.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = sample.layer;
            if (!obj.TryGetComponent<Animator>(out var anim)) anim = obj.AddComponent<Animator>();
            anim.runtimeAnimatorController = sample.GetComponent<Animator>().runtimeAnimatorController;
            anim.applyRootMotion = false;
            var dir = obj.AddComponent<PlayableDirector>();
            dir.playOnAwake = false;
            dir.extrapolationMode = DirectorWrapMode.Loop;
            var halo = obj.transform.Find("HaloRoot").gameObject.AddComponent<HaloHelper>();
            Set(halo,"followTarget",obj.GetComponentsInChildren<Transform>().Single(t=>t.name=="Bip001 Head"));
            Set(halo,"offsetSpace",obj.transform.Find("bone_root/Bip001"));
            halo.BindOffsetFromCurrentPose();
            if (battle) Combat(obj,sample,dir,folder);
            else if (panel=="CultivatePanel")
            {
                var display = obj.AddComponent<CultivateModelDisplay>();
                var so = new SerializedObject(display);
                so.FindProperty("director").objectReferenceValue = dir;
                var pages = so.FindProperty("pages");
                var names = new[]{"Stat","Gun","Trinket","Ability","Ascend"};
                var acts = new[]{"Formation_Idle","Normal_Idle","Cafe_Idle","Victory_End","Formation_Pickup"};
                pages.arraySize = names.Length;
                for (int i=0;i<names.Length;i++)
                {
                    var page = pages.GetArrayElementAtIndex(i);
                    page.FindPropertyRelative("timeline").objectReferenceValue =
                        Timeline(folder+"/TimelineClips/"+names[i]+".playable",dir,clips[Id+"_"+acts[i]]);
                    page.FindPropertyRelative("lookAt").enumValueIndex = i==1?2:0;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (panel=="FormationPanel")
            {
                obj.AddComponent<FormationModelDisplay>();
                dir.playableAsset = Timeline(folder+"/Timelines/Idle.playable",dir,clips[Id+"_Formation_Idle"]);
            }
            else
            {
                var agent = obj.AddComponent<CombatSelectCharacterAgent>();
                Set(agent,"director",dir);
                Set(agent,"animator",anim);
                foreach (string key in new[]{"Idle","Walk","Reaction"})
                    Set(agent,key.ToLowerInvariant()+"Timeline",Timeline(folder+"/Timelines/"+key+".playable",dir,clips[Id+"_Cafe_"+key]));
            }
            if (!PrefabUtility.SaveAsPrefabAsset(obj,path)) throw new Exception(path);
            Address(path,"Prefab-Unit-Character-"+panel.Replace("Panel","").Replace("CombatSelect","CombateSelect"),Id);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    // 从同一 FBX 配套的本地素材目录导入 PNG，不覆盖已导入贴图。
    public static string Materials(string source)
    {
        string folder = Path.GetDirectoryName(Model).Replace('\\','/')+"/Textures";
        Folder(folder);
        foreach (var file in Directory.GetFiles(source,"CH0167_*.png"))
        {
            string path = folder+"/"+Path.GetFileName(file);
            if (!File.Exists(path)) FileUtil.CopyFileOrDirectory(file,path);
        }
        AssetDatabase.Refresh();
        foreach (string part in new[]{"Body","Eyebrow","EyeMouth","Face","Hair","Halo","Letter","Weapon"})
        {
            string sample = part=="Halo"?"Hanako_Original_Halo":"CH0209_"+(part=="Letter"?"Haniwa":part);
            var template = Load<Material>("Assets/Art/Unit/Character/水花子/CH0209/Materials/CH0209-"+sample+".mat");
            string id = Id+"_"+part;
            var dst = Load<Material>(folder.Replace("/Textures","/Materials/")+id+".mat");
            EditorUtility.CopySerialized(template,dst);
            dst.name = id;
            string tex = folder+"/"+(part=="Eyebrow"?Id+"_Face":id);
            var main = Load<Texture2D>(tex+".png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(tex+"_Mask.png");
            var spec = AssetDatabase.LoadAssetAtPath<Texture2D>(tex+"_Spec.png");
            foreach (string slot in new[]{"_MainTex","_Albedo","_BaseMap","_EyeTexture","_EmissionMap"})
                if (dst.HasProperty(slot)) dst.SetTexture(slot,main);
            foreach (string slot in new[]{"_MaskTex","_OcclusionMap"})
                if (dst.HasProperty(slot)) dst.SetTexture(slot,mask);
            foreach (string slot in new[]{"_SpecularMap","_SpecGlossMap"})
                if (dst.HasProperty(slot)) dst.SetTexture(slot,spec);
            EditorUtility.SetDirty(dst);
        }
        AssetDatabase.SaveAssets();
        return Id;
    }

    const string SoldierFolder = "Assets/Prefabs/Unit/Enemy/Solider_AR/";
    const string SoldierId = "EN_Solider_AR_0001";
    const string SoldierFirePoint = "bone_root/Bip001/Bip001_Weapon/bone_magazine/FirePoint";

    static void AlignSoldierMuzzle(GameObject soldier)
    {
        // 弹匣骨的 +Y 指向枪口、+X 指向枪顶。统一为特效和发射事件使用的 +Z 朝前。
        var point = soldier.transform.Find(SoldierFirePoint);
        if (!point || !point.Find("Generic_Shoot_Muzzle")) throw new InvalidOperationException(SoldierFirePoint);
        point.localRotation = Quaternion.LookRotation(Vector3.up,Vector3.right);
    }

    public static void UpdateSoldierMuzzle()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请先退出播放");
        using (var prefab = new PrefabUtility.EditPrefabContentsScope(SoldierFolder+SoldierId+".prefab"))
            AlignSoldierMuzzle(prefab.prefabContentsRoot);
    }

    // 独立入口。复用本文件的 Timeline、BE 编译和音轨接线，不重建角色。
    public static string BuildARSoldier()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请先退出播放");
        const string enemy = SoldierId;
        const string dir = SoldierFolder;
        const string guns = "Assets/Art/VFX/General/Gun/";
        const string point = SoldierFirePoint;
        const string path = dir+enemy+".prefab";
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        const string prefix = "LuaScripts-Combat-Effects-";
        var group = settings.FindGroup(prefix+enemy) ?? settings.CreateGroup(prefix+enemy,false,false,true,
            settings.FindGroup(prefix+"CH0209").Schemas.ToList());
        foreach (var file in Directory.GetFiles(Lua+"Effects/"+enemy,"*.lua.txt"))
        {
            string p = file.Replace('\\','/');
            settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(p),group).address =
                p.Substring(Lua.Length,p.Length-Lua.Length-8);
        }
        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(settings);
        const string bullet = guns+"Soldier_AR_Projectile.prefab";
        if (!AssetDatabase.LoadMainAssetAtPath(bullet) && !AssetDatabase.CopyAsset(guns+"Generic_Shoot_Projectile.prefab",bullet))
            throw new Exception(bullet);
        using (var scope = new PrefabUtility.EditPrefabContentsScope(bullet))
        {
            var shot = new SerializedObject(scope.prefabContentsRoot.GetComponent<Business.Gameplay.Battle.SimpleBullet>());
            shot.FindProperty("hitMask").intValue = 1<<6;
            shot.ApplyModifiedPropertiesWithoutUndo();
        }
        var unit = Load<EnemyUnitConfig>("Assets/Configurations/Unit/Enemy/"+enemy+".asset");
        var data = new SerializedObject(unit);
        data.FindProperty("normalAttackBulletPrefab").objectReferenceValue =
            Load<GameObject>(bullet).GetComponent<Business.Gameplay.Battle.SimpleBullet>();
        data.FindProperty("normalAttackHitEffectId").intValue = 9010101;
        data.FindProperty("skillHitEffectId").intValue = 9010201;
        data.FindProperty("burstHitEffectId").intValue = 9010301;
        data.FindProperty("skillPolicy").objectReferenceValue = Load<TextAsset>(Lua+enemy+"_SkillPolicy.lua.txt");
        var sounds = data.FindProperty("normalAttackHitSounds");
        sounds.arraySize = 3;
        for (int i=0;i<3;i++)
            sounds.GetArrayElementAtIndex(i).objectReferenceValue =
                Load<AudioClip>("Assets/Art/AudioClips/武器/Hit/AudioClip/SFX_Common_Hit_Mech_Short_0"+(i+1)+".wav");
        data.FindProperty("normalAttackHitVolume").floatValue = .22f;
        data.ApplyModifiedPropertiesWithoutUndo();
        var script = Load<TextAsset>(Lua+enemy+"_Skills.lua.txt");
        var anims = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("2df7ea83321914a419f4812b7a83e0bd"))
            .OfType<AnimationClip>().Where(a=>a.name.StartsWith("Soldier_RedWinterYoheki_AR_"))
            .ToDictionary(a=>a.name.Substring("Soldier_RedWinterYoheki_AR_".Length));
        var obj = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!obj.TryGetComponent<PlayableDirector>(out var director)) director = obj.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            AlignSoldierMuzzle(obj);
            var muzzle = obj.transform.Find(point+"/Generic_Shoot_Muzzle").gameObject;
            muzzle.SetActive(false);
            foreach (string key in new[]{"NormalAttacking","Skill","EX","Talent"})
            {
                bool normal = key=="NormalAttacking", talent = key=="Talent";
                string pose = key=="Skill" ? "Kneel_" : "Stand_";
                var start = anims[pose+(talent?"Reload":normal?"Attack_Ing":"Attack_Start")];
                var tl = Timeline(dir+"Timelines/"+key+".playable",director,start);
                var track = tl.GetOutputTracks().OfType<AnimationTrack>().Single();
                void Append(string suffix)
                {
                    var a = anims[pose+suffix];
                    double at = track.end;
                    var c = track.CreateClip(a);
                    c.start = at;
                    c.duration = a.length;
                }
                if (talent)
                {
                    Event(tl,script,"talent","",.55);
                    Sound(tl,"SFX_Common_AR_CH0220_Reload_01",.30f,.1);
                }
                else
                {
                    if (!normal) Append("Attack_Ing");
                    if (key=="EX") Append("Attack_Ing");
                    Append(normal?"Attack_Delay":"Attack_End");
                    // 每条 AR 音频是完整三连发。按动作帧安排三次枪焰与子弹，音频每轮只播一次。
                    double t = normal ? .01 : 25/30d;
                    var bursts = key=="EX"?new[]{t,t+20/30d}:new[]{t};
                    var shots = bursts.SelectMany(x=>new[]{x,x+4/30d,x+7/30d}).ToArray();
                    Event(tl,script,"fire",point,shots);
                    Flash(tl,director,muzzle,.072,shots);
                    Sound(tl,normal?"SFX_Common_AR_01":key=="Skill"?"SFX_Common_AR_02":"SFX_Common_AR_03",.37f,bursts);
                }
                var meta = tl.CreateTrack<BehaviorTimelineMetaTrack>(null,"Playback").CreateDefaultClip();
                meta.duration = track.end;
                if (normal) ((BehaviorTimelineMetaClipAsset)meta.asset).wrapMode = WrapMode.Loop;
                EditorUtility.SetDirty(meta.asset);
                unit.BehaviorClips.RemoveAll(c=>c && c.name==key);
                Export(tl,director,dir+"BehaviorClips/"+key+".asset",unit);
            }
            PrefabUtility.SaveAsPrefabAsset(obj,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(obj); }
        EditorUtility.SetDirty(unit);
        AssetDatabase.SaveAssets();
        return string.Join(",",unit.BehaviorClips.Select(c=>c.name));
    }

    public static string Run()
    {
        if (Application.isPlaying) throw new Exception("请退出播放模式");
        AssetDatabase.Refresh();
        clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().ToDictionary(x=>x.name);
        foreach (var path in new[]{Config,Hsm})
            if (!AssetDatabase.LoadMainAssetAtPath(path) && !AssetDatabase.CopyAsset(path.Replace(Id,"CH0209"),path))
                throw new Exception(path);
        foreach (string panel in new[]{"Combat","FormationPanel","CombatSelectPanel","CultivatePanel"}) Make(panel);
        Register();
        AssetDatabase.SaveAssets();
        return Load<CharacterUnitConfig>(Config).BehaviorClips.Count+" behaviors";
    }
}
