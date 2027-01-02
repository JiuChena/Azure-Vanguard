using System;
using UnityEngine;
using UnityEditor;

// 在原预制体内保留挂点和 GUID。自绘四角闪光、柔边火团和细长火星。
public static class BuildGunEffects
{
    const string Root="Assets/Art/VFX/General/Gun/";
    static Material Paint(string name, int shape, bool impact=false)
    {
        string path=Root+name+".png";
        if (!impact)
        {
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
            {
                float u=(x-63.5f)/64,v=(y-63.5f)/64;
                float r=Mathf.Sqrt(u*u+v*v);
                float edge=shape==0 ? Mathf.Sqrt(Mathf.Abs(u))+Mathf.Sqrt(Mathf.Abs(v)) :
                    shape==1 ? r+.055f*Mathf.Sin(7*Mathf.Atan2(v,u)+.8f)*r : Mathf.Sqrt(u*u+5*v*v);
                float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(shape==1?.46f:.71f,1,edge));
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"ShotFlash.shader");
        if (impact) name+="Hit";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+name+".mat");
        if(!mat)
        {
            mat=new Material(shader);
            AssetDatabase.CreateAsset(mat,Root+name+".mat");
        }
        mat.shader=shader;
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        mat.SetFloat("_DepthBias",impact?.58f:.08f);
        mat.renderQueue=3000+shape;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Layer(ParticleSystem ps,Material mat,float size,float life,int count,float speed,
        Color hot,Color cool,int order,bool sparks,bool impact)
    {
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.duration=.4f;
        main.loop=false;
        main.playOnAwake=true;
        main.startDelay=0;
        main.simulationSpace=ParticleSystemSimulationSpace.Local;
        main.scalingMode=ParticleSystemScalingMode.Hierarchy;
        main.startSize3D=false;
        main.startSize=size;
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.6f,speed);
        main.startLifetime=life;
        main.startRotation3D=false;
        main.startRotation=0;
        main.startColor=Color.white;
        main.gravityModifier=0;
        main.maxParticles=16;
        var emission=ps.emission;
        emission.enabled=true;
        emission.rateOverTime=0;
        emission.rateOverDistance=0;
        emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
        var shape=ps.shape;
        shape.enabled=sparks;
        shape.shapeType=ParticleSystemShapeType.Cone;
        shape.radius=.05f;
        shape.angle=impact?73:25;
        shape.rotation=impact?new Vector3(-90,0,0):Vector3.zero;
        var sizeModule=ps.sizeOverLifetime;
        sizeModule.enabled=true;
        sizeModule.separateAxes=false;
        sizeModule.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
            new Keyframe(0,.75f),new Keyframe(.15f,1),new Keyframe(1,0)));
        var col=ps.colorOverLifetime;
        col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(hot,0),new GradientColorKey(cool,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.95f,.43f),new GradientAlphaKey(0,1)});
        col.color=grad;
        var rot=ps.rotationOverLifetime; rot.enabled=false;
        var limit=ps.limitVelocityOverLifetime; limit.enabled=false;
        var custom=ps.customData; custom.enabled=false;
        var vel=ps.velocityOverLifetime; vel.enabled=false;
        var anim=ps.textureSheetAnimation; anim.enabled=false;
        var rend=ps.GetComponent<ParticleSystemRenderer>();
        rend.mesh=null;
        rend.renderMode=sparks?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
        rend.alignment=ParticleSystemRenderSpace.View;
        rend.pivot=Vector3.zero;
        rend.velocityScale=.023f;
        rend.lengthScale=1.4f;
        rend.sortingOrder=order;
        rend.sharedMaterial=mat;
        rend.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
            ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
    }

    public static string Run()
    {
        if(Application.isPlaying) throw new Exception("请退出播放模式");
        foreach(bool impact in new[]{false,true})
        {
            var star=Paint("ImpactStar",0,impact);
            var cloud=Paint("FlareCloud",1,impact);
            var streak=Paint("HotShard",2,impact);
            string path=Root+"Generic_Shoot_"+(impact?"Hit":"Muzzle")+".prefab";
            var obj=PrefabUtility.LoadPrefabContents(path);
            try
            {
                float k=1/obj.transform.localScale.x;
                var core=obj.GetComponent<ParticleSystem>();
                var shell=obj.transform.Find("flash_front").GetComponent<ParticleSystem>();
                var sparks=obj.transform.Find("particle").GetComponent<ParticleSystem>();
                var amber=new Color(1,.52f,.025f);
                var orange=new Color(1,.15f,.015f);
                var yellow=new Color(1,.93f,.28f);
                shell.transform.localPosition=impact?Vector3.up*(.09f*k):Vector3.forward*(.10f*k);
                sparks.transform.localPosition=Vector3.zero;
                Layer(core,impact?cloud:star,(impact?.43f:.59f)*k,impact?.17f:.13f,1,0,impact?amber:Color.white,impact?orange:yellow,5,false,impact);
                Layer(shell,impact?star:cloud,(impact?1.12f:.36f)*k,impact?.21f:.14f,1,0,impact?new Color(1,.95f,.58f):amber,orange,impact?6:3,false,impact);
                Layer(sparks,streak,(impact?.18f:.13f)*k,impact?.235f:.16f,impact?7:4,5.8f*k,yellow,orange,4,true,impact);
                PrefabUtility.SaveAsPrefabAsset(obj,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(obj); }
        }
        AssetDatabase.SaveAssets();
        return "Muzzle + Hit";
    }
}
