using System;
using Core.Gear;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Inventory;
using Framework.Gameplay.Item;
using Framework.Gameplay.Player;
using Framework.Gameplay.Progression;
using Framework.Gameplay.Trinket;
using Framework.Gameplay.Unit;
using MessagePack;

public static class VerifyMessagePackAot
{
    private static IFormatterResolver resolver;
    public static string Run()
    {
        var type = typeof(EffectRow).Assembly.GetType("MessagePack.GeneratedMessagePackResolver", true);
        resolver = (IFormatterResolver)type.GetField("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).GetValue(null);
        int count = 0;
        Check<ConfigTableFile<EffectRow>>(ref count);
        Check<ConfigTableFile<EffectParameterRow>>(ref count);
        Check<ConfigTableFile<CharacterRow>>(ref count);
        Check<ConfigTableFile<CharacterBaseStatsRow>>(ref count);
        Check<ConfigTableFile<CharacterLevelRow>>(ref count);
        Check<ConfigTableFile<CharacterSkillRow>>(ref count);
        Check<ConfigTableFile<CharacterSkillLevelRow>>(ref count);
        Check<ConfigTableFile<EnemyRow>>(ref count);
        Check<ConfigTableFile<EnemyLevelRow>>(ref count);
        Check<ConfigTableFile<WeaponRow>>(ref count);
        Check<ConfigTableFile<WeaponLevelRow>>(ref count);
        Check<ConfigTableFile<TrinketRow>>(ref count);
        Check<ConfigTableFile<EnsembleRow>>(ref count);
        Check<ConfigTableFile<BreakthroughRow>>(ref count);
        Check<ConfigTableFile<ItemRow>>(ref count);
        Check<ConfigTableFile<StageRow>>(ref count);
        Check<ConfigTableFile<WaveRow>>(ref count);
        Check<CharacterWarehouseData>(ref count);
        Check<CharacterEntry>(ref count);
        Check<FormationTeamData>(ref count);
        Check<InventoryData>(ref count);
        Check<ItemStack>(ref count);
        Check<PlayerInfo>(ref count);
        Check<ProgressionOpJournal>(ref count);
        Check<TrinketData>(ref count);
        Check<TrinketInstance>(ref count);
        return $"MESSAGEPACK-AOT PASS {count}/26";
    }

    private static void Check<T>(ref int count)
    {
        if (resolver.GetFormatter<T>() == null)
            throw new Exception("Generated formatter missing for " + typeof(T).FullName);
        count++;
    }
}
