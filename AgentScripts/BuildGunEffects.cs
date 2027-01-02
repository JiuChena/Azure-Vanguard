using System;
using UnityEngine;
using UnityEditor;

// 俯视镜头中沿枪管方向展开短焰，命中点独立使用放射碎光。保留原挂点与 GUID。
public static class BuildGunEffects
{
    const string Root="Assets/Art/VFX/General/Gun/";
    static Mesh FlameMesh()
    {
        const string path=Root+"BarrelFlash.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh) return mesh;
        mesh=new Mesh { name="BarrelFlash" };
        mesh.vertices=new[]{
            new Vector3(-.4f,0,-.14f),new Vector3(.4f,0,-.14f),new Vector3(.4f,0,.86f),new Vector3(-.4f,0,.86f),
            new Vector3(0,-.28f,-.14f),new Vector3(0,.28f,-.14f),new Vector3(0,.28f,.86f),new Vector3(0,-.28f,.86f)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up,Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        mesh.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }

    static float Sliver(float x,float y,float angle,float length,float width)
    {
        float dx=Mathf.Cos(angle),dy=Mathf.Sin(angle);
        float t=(dx*x+dy*y)/length;
        if(t<0 || t>1) return 2;
        return Mathf.Abs(dy*x-dx*y)/(width*Mathf.Max(.01f,1-t));
    }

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
                float edge;
                if(shape==3)
                {
                    // 贴图纵轴沿枪管，靠近出口有短侧焰，前端分叉。
                    float a=(v+1)*.5f-.14f;
                    edge=Mathf.Min(Sliver(a,u,.04f,.86f,.26f),Sliver(a-.05f,u-.10f,.41f,.47f,.125f));
                    edge=Mathf.Min(edge,Sliver(a-.07f,u+.10f,-.45f,.41f,.105f));
                    edge=Mathf.Min(edge,Sliver(a,u,1.12f,.56f,.09f));
                    edge=Mathf.Min(edge,Sliver(a,u,-1.19f,.48f,.075f));
                    edge=Mathf.Min(edge,Sliver(a,u,2.03f,.29f,.063f));
                    edge=Mathf.Min(edge,Sliver(a,u,-2.12f,.25f,.062f));
                }
                else if(shape==0)
                {
                    // 四个宽尖围出实心亮部，边缘略收弧，避免细线叠在脸上。
                    edge=Mathf.Pow(Mathf.Pow(Mathf.Abs(u),.72f)+Mathf.Pow(Mathf.Abs(v),.72f),1/.72f);
                }
                else edge=shape==1?r:Mathf.Abs(v)*3.7f+Mathf.Abs(u);
                float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(shape==1?0:shape==0?.9f:.62f,1,edge));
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
        mat.SetFloat("_DepthBias",impact?.34f:.05f);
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
        main.startRotation=impact?new ParticleSystem.MinMaxCurve(0,Mathf.PI):new ParticleSystem.MinMaxCurve(0);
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
        shape.angle=impact?84:17;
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
        rend.lengthScale=1.1f;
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
            if(!impact) Paint("ImpactStar",0);
            var star=impact?Paint("ImpactStar",0,true):Paint("BarrelFlash",3);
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
                var gold=new Color(1,.79f,.055f);
                var amber=new Color(1,.38f,.016f);
                shell.transform.localPosition=impact?Vector3.up*(.035f*k):Vector3.forward*(.045f*k);
                sparks.transform.localPosition=Vector3.zero;
                Layer(core,impact?cloud:star,(impact?.62f:.58f)*k,impact?.09f:.095f,1,0,
                    impact?new Color(1,.13f,.02f,.83f):new Color(1,.85f,.12f),impact?new Color(1,.05f,.005f,.25f):gold,5,false,impact);
                if (!impact)
                {
                    var renderer=core.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode=ParticleSystemRenderMode.Mesh;
                    renderer.alignment=ParticleSystemRenderSpace.Local;
                    renderer.mesh=FlameMesh();
                    renderer.enableGPUInstancing=false;
                }
                Layer(shell,impact?star:cloud,(impact?.34f:.19f)*k,.105f,1,0,
                      impact?new Color(1,1,.055f):new Color(1,.83f,.32f),impact?gold:amber,6,false,impact);
                Layer(sparks,streak,(impact?.065f:.064f)*k,impact?.145f:.085f,impact?3:2,
                    (impact?2.25f:6f)*k,gold,amber,4,true,impact);
                PrefabUtility.SaveAsPrefabAsset(obj,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(obj); }
        }
        AssetDatabase.SaveAssets();
        return "Muzzle + Hit";
    }
}
