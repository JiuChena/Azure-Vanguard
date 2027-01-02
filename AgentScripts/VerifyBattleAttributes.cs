using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using Business.Gameplay.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// UnityCLI 编辑态运行 Preview，进入 Home 后运行 Play。测试不修改预制体或单位配置。
public static class VerifyBattleAttributes
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly string[] Attacks = { "Normal", "Piercing", "Special", "Explosive" };
    private static readonly string[] Armors = { "General", "Heavy", "Special", "BlastProof" };
    private static readonly string[] Fonts = { "Normal", "Weak", "Resist", "Normal" };
    private static T Field<T>(object obj, string name) =>
        (T)obj.GetType().GetField(name, Private).GetValue(obj);

    private static void Check(bool valid, string message)
    {
        if (!valid) throw new Exception(message);
    }

    public static string Preview()
    {
        Check(!Application.isPlaying, "请在编辑态执行");
        var type = Type.GetType("CombatFloaterSetting, Assembly-CSharp-Editor", true);
        var window = (EditorWindow)ScriptableObject.CreateInstance(type);
        try
        {
            window.position = new Rect(150, 100, 630, 540);
            window.ShowUtility();
            var attack = Field<PopupField<string>>(window, "attackField");
            var crit = Field<Toggle>(window, "criticalField");
            var category = Field<PopupField<string>>(window, "typeField");
            var glyphs = Field<IDictionary>(Field<object>(window, "previewService"), "glyphs");
            var samples = new UIVertex[8][];
            for (int a = 0; a < 4; a++)
            for (int c = 0; c < 2; c++)
            {
                attack.index = a;
                crit.value = c == 1;
                var digits = Field<Array>(window, "glyphBuffer");
                Check(ReferenceEquals(digits.GetValue(9), glyphs["D_Font_" + Fonts[a] + "_4"]), Attacks[a]);
                Check(Field<bool>(window, "hasIcon") == crit.value, "暴击底板错误");
                Check(Field<Button>(window, "saveButton").enabledSelf, "无法保存");
                var triangles = Field<System.Collections.Generic.List<UIVertex>>(window, "triangles");
                samples[c*4+a] = triangles.ToArray();
                Color32 color = triangles[triangles.Count - 1].color;
                Check(color.r == 255 && color.g == (a == 3 ? 84 : 255), "染色错误");
            }
            RenderSamples(Field<Texture>(window, "texture"), samples);
            for (int i = 1; i < category.choices.Count; i++)
            {
                category.index = i;
                Check(!ReferenceEquals(Field<Texture>(window, "texture"), null) &&
                    attack.style.display.value == DisplayStyle.None, category.value);
            }
            category.index = 0;
            Check(crit.value && attack.index == 3, "切回伤害时预览选择丢失");
            var plate = Field<UnityEditor.UIElements.ObjectField>(window, "iconField");
            Check(!plate.enabledSelf && plate.value != null && plate.value.name == "Crit", "暴击应锁定红色底板");
            crit.value = false;
            Check(plate.style.display.value == DisplayStyle.None, "非暴击不应显示底板配置");
            return "Preview OK: 8 damage styles, 7 other styles";
        }
        finally { window.Close(); }
    }

    // 直接使用编辑器生成的三角形、顶点色和 UV，避免复刻一套跳字排版。
    private static void RenderSamples(Texture atlas, UIVertex[][] samples)
    {
        var previous = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(1200, 340, 0);
        var output = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var material = new Material(Shader.Find("UI/Default")) {mainTexture = atlas};
        GL.PushMatrix();
        try
        {
            RenderTexture.active = rt;
            GL.Clear(true,true,new Color(0.022f,0.036f,0.06f));
            GL.LoadPixelMatrix(0, rt.width, 0, rt.height);
            Check(material.SetPass(0), "预览材质不可用");
            GL.Begin(GL.TRIANGLES);
            for(int i=0;i<samples.Length;i++)
            {
                var offset = new Vector3(150 + 300*(i%4), i<4 ? 250 : 100, 0);
                foreach (var v in samples[i])
                {
                    Color tint = v.color;
                    GL.Color(QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint);
                    GL.TexCoord2(v.uv0.x,v.uv0.y);
                    GL.Vertex(offset + 2*v.position);
                }
            }
            GL.End();
            output.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            output.Apply();
            System.IO.File.WriteAllBytes("production/qa/evidence/2027-01-02-BattlePreview.png", output.EncodeToPNG());
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(output);
            UnityEngine.Object.DestroyImmediate(material);
        }
    }

    private static string Matrix()
    {
        var sim = CombatService.CreateForSimulation(new GuardPointState(10), Vector3.zero,
            new PointLedger(0, 2f, 1, 99), new CombatWaveService(), new BattleDataPack(), new GuardPointEvaluator());
        try
        {
            int[,] expected = { {100,120,110,110}, {90,60,120,85}, {95,110,60,120}, {95,85,85,60} };
            BattleDamageEvent hit = default;
            sim.DamageDealt += e => hit = e;
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            for (int c = 0; c < 2; c++)
            {
                var source = new BattleUnitState("source", BattleCamp.Character,
                    new BattleUnitStats(1000, 100, 0, c, 1, 1, 1, 1, attackAttribute: Attacks[j]), Vector3.zero);
                var target = new BattleUnitState("target", BattleCamp.Enemy,
                    new BattleUnitStats(1000, 1, 0, 0, 0, 1, 1, 1, armorAttribute: Armors[i]), Vector3.zero);
                int amount = BattleDamage.Apply(sim, new BattleDamageRequest(source, source, target,
                    BattleDamageKind.NormalAttack, rate: 1));
                Check(amount == expected[i,j] * (c + 1) && hit.IsCrit == (c == 1) &&
                    target.Hp == 1000 - amount && hit.Amount == amount, $"{Attacks[j]}/{Armors[i]} {amount}");
                int follow = BattleDamage.Apply(sim, new BattleDamageRequest(target, source, target,
                    BattleDamageKind.FollowUp, baseValue: 100, useDefense: false));
                Check(follow == amount && hit.StatSource == source, "追击来源或伤害错误");
            }
            var resolve = typeof(BattleDamage).GetMethod("ResolveMultiplier", BindingFlags.NonPublic | BindingFlags.Static);
            var rules = new[] {
                new BattleAttributeRule {attackAttribute="Special", armorAttribute="Heavy", multiplier=-1},
                new BattleAttributeRule {attackAttribute="Special", armorAttribute="Heavy", multiplier=0}
            };
            float Get(string a, string b) => (float)resolve.Invoke(null, new object[]{rules, a, b});
            Check(Get("Special","Heavy")==0 && Get("Piercing","Heavy")==0.6f &&
                Get(null,"Heavy")==1 && Get("Normal","?")==1 && Get("?","Heavy")==1, "关卡覆盖或回退错误");
            var shooter = new BattleUnitState("shooter", BattleCamp.Character,
                new BattleUnitStats(100, 110, 0, 0, 0, 1, 1, 1, attackAttribute: "Piercing"), Vector3.zero);
            var dummy = new BattleUnitState("dummy", BattleCamp.Enemy,
                new BattleUnitStats(2000000, 1, 10, 0, 0, 1, 1, 1, armorAttribute: "Heavy"), Vector3.zero);
            var request = new BattleDamageRequest(shooter, shooter, dummy, BattleDamageKind.Skill, rate: 1);
            Check(BattleDamage.Apply(sim, request) == 60 && hit.AttributeResult == BattleAttributeResult.Resist,
                "技能应先减防再应用乘区");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i=0; i<10000; i++) BattleDamage.Apply(sim, request);
            long delta = GC.GetAllocatedBytesForCurrentThread() - before;
            watch.Stop();
            Check(dummy.Hp == 2000000 - 60*10001, "连续伤害数值异常");
            return $"10k hits {watch.Elapsed.TotalMilliseconds:F2}ms {delta}B";
        }
        finally { sim.Dispose(); }
    }

    // 借实战的画布与相机排两行数字，上排非暴击，下排暴击。由正常 Tick 完成回池。
    private static async Task Sample(CombatService battle)
    {
        var hud = battle.Floater;
        float limit = Time.realtimeSinceStartup + 10;
        while ((Field<ICollection>(hud, "pool").Count < 8 || Camera.main == null) &&
            Time.realtimeSinceStartup < limit) await Task.Yield();
        var camera = Camera.main;
        var list = Field<IList>(hud, "active");
        var pool = Field<ICollection>(hud, "pool");
        int capacity = list.Count + pool.Count;
        var glyphs = Field<IDictionary>(hud, "glyphs");
        var samples = new object[8];
        for (int c=0; c<2; c++)
        for (int a=0; a<4; a++)
        {
            Vector3 position = camera.ViewportToWorldPoint(new Vector3(0.315f + a*0.12f, 0.59f - c*0.12f, 10f));
            hud.ApplyFloater_Number(FloaterNumberType.Damage, 1234, position - Vector3.up*1.2f, c==1, Attacks[a]);
            var v = samples[c*4+a] = list[list.Count-1];
            Check(ReferenceEquals(Field<Array>(v, "content").GetValue(9), glyphs["D_Font_"+Fonts[a]+"_4"])
                && ReferenceEquals(Field<object>(v,"icon"), c==1 ? glyphs["Crit"] : null), "实战字形或底板不符");
        }
        float start = Time.time;
        limit = Time.realtimeSinceStartup + 8;
        while (Time.time-start < 0.11f && Time.realtimeSinceStartup < limit) await Task.Yield();
        ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-BattleAttributes.png");
        while (Time.time-start < 1.1f && Time.realtimeSinceStartup < limit) await Task.Yield();
        foreach (var sample in samples) Check(!list.Contains(sample), "跳字未回池");
        Check(capacity == list.Count+pool.Count, "样例意外扩池");
    }

    public static async Task<string> Play()
    {
        Check(Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Home", "等待 Home");
        var battle = CombatService.Instance;
        string[] ids = { "CH0221", "CH0209", "CH0167" };
        Check(await battle.RequestSceneBattleAsync("LV_0001", ids), "关卡入口失败");
        float limit = Time.realtimeSinceStartup + 25;
        while (!Field<bool>(battle,"sceneBattleRunning") && Time.realtimeSinceStartup < limit) await Task.Yield();
        Check(battle.IsBattleActive && Field<bool>(battle,"sceneBattleRunning"), "战斗未启动");
        float reveal = Time.time;
        while (Time.time - reveal < 3f && Time.realtimeSinceStartup < limit) await Task.Yield();
        var timing = Matrix();
        await Sample(battle);
        for (int i = 0; i < ids.Length; i++)
            Check(BattleDataModule.TryGetUnitStats(ids[i], out var s) && s.AttackAttribute == Attacks[i+1]
                && s.ArmorAttribute == Armors[i == 0 ? 0 : i+1], ids[i]);
        // 等前排敌军走进射程，再部署，避免远程单位在敌人开火前就将其击倒。
        Vector3 drop = new Vector3(1.8f,0,-3);
        bool near = false;
        while (!near && battle.IsBattleActive && Time.realtimeSinceStartup < limit)
        {
            foreach (var unit in battle.Units)
                if (unit.Camp == BattleCamp.Enemy && Vector3.Distance(unit.Position,drop) < 2.8f) near = true;
            await Task.Yield();
        }
        Check(battle.SubmitDeploy("CH0209", drop), "部署失败");
        int dealt = 0, received = 0;
        void OnHit(BattleDamageEvent e)
        {
            if (e.StatSource.UnitId == "CH0209" && e.Target.Stats.ArmorAttribute == "Heavy" &&
                e.AttributeResult == BattleAttributeResult.Weak) dealt++;
            if (e.Target.UnitId == "CH0209" && e.StatSource.Stats.AttackAttribute == "Normal" &&
                e.AttributeResult == BattleAttributeResult.Resist) received++;
        }
        battle.DamageDealt += OnHit;
        try
        {
            limit = Time.realtimeSinceStartup + 35;
            while ((dealt == 0 || received == 0) && battle.IsBattleActive && Time.realtimeSinceStartup < limit)
                await Task.Yield();
            Check(dealt > 0 && received > 0, $"实际命中 {dealt}/{received}");
            float impact = Time.time;
            while (Time.time-impact < 0.12f && Time.realtimeSinceStartup < limit) await Task.Yield();
            ScreenCapture.CaptureScreenshot("production/qa/evidence/2027-01-02-BattleHit.png");
            return $"Matrix OK: 32 hits + 32 follow-ups, 5 fallback checks. {timing}. LV_0001 dealt={dealt}, received={received}";
        }
        finally { battle.DamageDealt -= OnHit; }
    }
}
