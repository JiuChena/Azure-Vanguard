using System;
using System.Collections.Generic;
using Framework.Gameplay.Battle;
using UnityEngine;

/// <summary>
/// 波次开启条件验证（CombatWaveService）：W1 无条件立即出；W2 配 clear，必须等存活敌人清零才开波并起算。
/// 入口：VerifyWaveCondition.Run（UnityCLI run_script）。
/// </summary>
public static class VerifyWaveCondition
{
    private const string Tag = "[VerifyWaveCondition]";

    public static string Run()
    {
        GameObject point = new GameObject("VerifyWaveCondition_P1");
        try
        {
            var config = new CombatBattleConfig
            {
                SpawnInterval = 0.1f,
                SpawnPoints = new List<SpawnPointBinding>
                {
                    new SpawnPointBinding { pointId = "P1", point = point.transform },
                },
            };

            int alive = 1;
            var w1 = new WaveRow
            {
                Id = "W1", StageId = "LV_TEST", WaveId = "W1",
                EnemyCreatePointId = "P1", TimeNode = "0[EN_TEST@1:1]", StartCondition = "",
            };
            var w2 = new WaveRow
            {
                Id = "W2", StageId = "LV_TEST", WaveId = "W2",
                EnemyCreatePointId = "P1", TimeNode = "0[EN_TEST@1:1]", StartCondition = "clear",
            };
            var groups = new List<WaveGroup>
            {
                new WaveGroup("W1", new[] { w1 }),
                new WaveGroup("W2", new[] { w2 }, "clear"),
            };

            var wave = new CombatWaveService();
            wave.Begin(groups, config, () => alive);

            int spawned = 0;
            Action<string, int, Vector3, IReadOnlyList<Vector3>> callback = (_, __, ___, ____) => spawned++;

            // 第一拍：W1 的 0 秒条目立即出；W1 出兵队列排空后切 W2，但存活>0 → 等待
            wave.Tick(0.1f, callback);
            bool firstWaveDone = wave.CurrentWaveNumber == 2 && spawned == 1;

            // 等待期间不推进、不出兵
            for (int i = 0; i < 5; i++) wave.Tick(0.1f, callback);
            bool blocked = spawned == 1;

            // 清零后下一拍：条件满足 → 归零起算 → W2 的 0 秒条目立即出
            alive = 0;
            wave.Tick(0.1f, callback);
            bool started = spawned == 2;

            string result = $"firstWaveDone={firstWaveDone} blocked={blocked} started={started} spawned={spawned}";
            if (!(firstWaveDone && blocked && started))
            {
                throw new InvalidOperationException($"{Tag} FAIL {result}");
            }

            Debug.Log($"{Tag} PASS {result}");
            return result;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(point);
        }
    }
}
