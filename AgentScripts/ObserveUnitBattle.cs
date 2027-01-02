using System;
using System.Linq;
using System.Threading.Tasks;
using Business.Gameplay.Player;
using Business.Gameplay.Battle;
using Business.UI;
using Core.Base;
using UnityEngine;

// 从大厅经正式选关接口进场。仅在本机已有角色时部署，截图在实际施放帧采集。
public static class ObserveUnitBattle
{
    public static async Task<string> Run(string id)
    {
        var warehouse = CharacterWarehouseManager.Instance;
        if (!Application.isPlaying || !warehouse.HasCharacter(id)) return "missing unit";
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Home") return "wait for Home";
        var battle = CombatService.Instance;
        PanelManager.Instance.ClosePanel(UIPath.CULTIVATEPANEL);
        if (!battle.IsBattleActive && !await battle.RequestSceneBattleAsync("LV_0001",new[]{id})) return "entry failed";
        float deadline=Time.realtimeSinceStartup+20;
        while ((!battle.IsBattleActive || battle.Points<10) && Time.realtimeSinceStartup<deadline) await Task.Yield();
        var pos = new Vector3(1.8f,0,-3);
        if (!battle.SubmitDeploy(id,pos) || battle.SubmitDeploy(id,pos)) return "deploy failed";
        int session = battle.BattleSessionId;
        int hits=0, skills=0, received=0, enemySkill=0, peak=0;
        float def=0;
        bool capturedNormal=false;
        float impactAt=float.PositiveInfinity;
        var played = new System.Collections.Generic.HashSet<string>();
        void Damage(BattleDamageEvent d)
        {
            if (d.Target.UnitId==id) { received++; if (d.Kind==BattleDamageKind.Skill) enemySkill++; }
            if (d.Attacker?.UnitId!=id) return;
            if (d.Kind==BattleDamageKind.NormalAttack)
            {
                hits++;
                if (hits==1) impactAt=Time.time;
            }
            if (d.Kind==BattleDamageKind.Skill) skills++;
        }
        BattleOutcome outcome=BattleOutcome.Ongoing;
        void Ended(BattleOutcome value) => outcome=value;
        battle.OutcomeDecided+=Ended;
        battle.DamageDealt+=Damage;
        float start=Time.time, burst=-1;
        int frame=0;
        var times = new[]{.55f,1.2f,2.4f,3.55f};
        var seen = new System.Collections.Generic.HashSet<int>();
        float enemyStart=-1;
        try
        {
            while (battle.IsBattleActive && session==battle.BattleSessionId && Time.time-start<75)
            {
                if (Time.time>=impactAt)
                {
                    impactAt=float.PositiveInfinity;
                    var fx=UnityEngine.Object.FindObjectsOfType<ParticleSystem>().Where(p=>p.name.Contains("Shoot_Hit")).ToArray();
                    Debug.Log("UnitQA impact "+string.Join(",",fx.Select(p=>p.name+" "+p.transform.position+" "+p.particleCount+" "+p.transform.lossyScale)));
                    ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-"+id+"-impact.png");
                }
                if (Time.frameCount%3==0)
                {
                    foreach (var a in UnityEngine.Object.FindObjectsOfType<AudioSource>())
                        if (a.isPlaying && a.clip) played.Add(a.clip.name);
                    if (!capturedNormal && UnityEngine.Object.FindObjectsOfType<ParticleSystem>()
                        .Any(p=>(p.name=="Generic_Shoot_Muzzle" || p.name=="FX_Shoot_01_muzzle") && p.particleCount>0 && p.transform.root!=null
                            && p.GetComponentsInParent<Transform>().Any(t=>t.name.StartsWith(id))))
                    {
                        capturedNormal=true;
                        ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-"+id+"-fire.png");
                    }
                }
                foreach (var unit in battle.Units)
                {
                    if (unit.Camp==BattleCamp.Enemy) def=Math.Max(def,unit.GetStat(Business.Gameplay.GAS.Stat.StatType.Def));
                    peak=Math.Max(peak,battle.Effects.ContainerCount);
                    int key=unit.CastingSkillId;
                    if (key!=0 && seen.Add(key)) Debug.Log("UnitQA cast="+key+" target="+unit.CastTargetPosition);
                    if (key==16703 && burst<0) burst=Time.time;
                    if (key==90103 && enemyStart<0 && id=="CH0167") enemyStart=Time.time;
                }
                if (burst>=0 && frame<times.Length && Time.time-burst>=times[frame])
                    ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-CH0167-EX"+(++frame)+".png");
                if (enemyStart>=0 && Time.time-enemyStart>1.51f)
                {
                    ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-AR-EX.png");
                    enemyStart=float.PositiveInfinity;
                }
                if (battle.Outcome.ToString() != "Ongoing" && battle.Units.Count==0) break;
                await Task.Yield();
            }
            return $"UnitQA {id} normal={hits} skill={skills} def={def} peak={peak} received={received} enemySkill={enemySkill} casts={string.Join(",",seen)} outcome={outcome} sounds={string.Join(",",played)}";
        }
        finally { battle.DamageDealt-=Damage; battle.OutcomeDecided-=Ended; }
    }
}
