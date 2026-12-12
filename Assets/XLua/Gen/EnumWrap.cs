#if USE_UNI_LUA
using LuaAPI = UniLua.Lua;
using RealStatePtr = UniLua.ILuaState;
using LuaCSFunction = UniLua.CSharpFunctionDelegate;
#else
using LuaAPI = XLua.LuaDLL.Lua;
using RealStatePtr = System.IntPtr;
using LuaCSFunction = XLua.LuaDLL.lua_CSFunction;
#endif

using XLua;
using System.Collections.Generic;


namespace XLua.CSObjectWrap
{
    using Utils = XLua.Utils;
    
    public class FrameworkGameplayAbilitiesStatStatTypeWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Framework.Gameplay.Abilities.Stat.StatType), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Framework.Gameplay.Abilities.Stat.StatType), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Framework.Gameplay.Abilities.Stat.StatType), L, null, 12, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "MaxHp", Framework.Gameplay.Abilities.Stat.StatType.MaxHp);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Atk", Framework.Gameplay.Abilities.Stat.StatType.Atk);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Def", Framework.Gameplay.Abilities.Stat.StatType.Def);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CritRate", Framework.Gameplay.Abilities.Stat.StatType.CritRate);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CritDmg", Framework.Gameplay.Abilities.Stat.StatType.CritDmg);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "EnergyRecharge", Framework.Gameplay.Abilities.Stat.StatType.EnergyRecharge);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "DamageBonus", Framework.Gameplay.Abilities.Stat.StatType.DamageBonus);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "HealBonus", Framework.Gameplay.Abilities.Stat.StatType.HealBonus);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "MoveSpeed", Framework.Gameplay.Abilities.Stat.StatType.MoveSpeed);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "AtkInterval", Framework.Gameplay.Abilities.Stat.StatType.AtkInterval);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Range", Framework.Gameplay.Abilities.Stat.StatType.Range);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Framework.Gameplay.Abilities.Stat.StatType), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushFrameworkGameplayAbilitiesStatStatType(L, (Framework.Gameplay.Abilities.Stat.StatType)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "MaxHp"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.MaxHp);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Atk"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.Atk);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Def"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.Def);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CritRate"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.CritRate);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CritDmg"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.CritDmg);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "EnergyRecharge"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.EnergyRecharge);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "DamageBonus"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.DamageBonus);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "HealBonus"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.HealBonus);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "MoveSpeed"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.MoveSpeed);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "AtkInterval"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.AtkInterval);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Range"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatType(L, Framework.Gameplay.Abilities.Stat.StatType.Range);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Framework.Gameplay.Abilities.Stat.StatType!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Framework.Gameplay.Abilities.Stat.StatType! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class FrameworkGameplayAbilitiesStatStatModifierModifierTypeWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType), L, null, 4, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Flat", Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.Flat);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "PercentAdd", Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.PercentAdd);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Mul", Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.Mul);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushFrameworkGameplayAbilitiesStatStatModifierModifierType(L, (Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "Flat"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatModifierModifierType(L, Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.Flat);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "PercentAdd"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatModifierModifierType(L, Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.PercentAdd);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Mul"))
                {
                    translator.PushFrameworkGameplayAbilitiesStatStatModifierModifierType(L, Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType.Mul);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Framework.Gameplay.Abilities.Stat.StatModifier.ModifierType! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class FrameworkGameplayBattleBattleDamageKindWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Framework.Gameplay.Battle.BattleDamageKind), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Framework.Gameplay.Battle.BattleDamageKind), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Framework.Gameplay.Battle.BattleDamageKind), L, null, 5, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "NormalAttack", Framework.Gameplay.Battle.BattleDamageKind.NormalAttack);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Skill", Framework.Gameplay.Battle.BattleDamageKind.Skill);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "FollowUp", Framework.Gameplay.Battle.BattleDamageKind.FollowUp);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Other", Framework.Gameplay.Battle.BattleDamageKind.Other);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Framework.Gameplay.Battle.BattleDamageKind), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushFrameworkGameplayBattleBattleDamageKind(L, (Framework.Gameplay.Battle.BattleDamageKind)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "NormalAttack"))
                {
                    translator.PushFrameworkGameplayBattleBattleDamageKind(L, Framework.Gameplay.Battle.BattleDamageKind.NormalAttack);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Skill"))
                {
                    translator.PushFrameworkGameplayBattleBattleDamageKind(L, Framework.Gameplay.Battle.BattleDamageKind.Skill);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "FollowUp"))
                {
                    translator.PushFrameworkGameplayBattleBattleDamageKind(L, Framework.Gameplay.Battle.BattleDamageKind.FollowUp);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Other"))
                {
                    translator.PushFrameworkGameplayBattleBattleDamageKind(L, Framework.Gameplay.Battle.BattleDamageKind.Other);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Framework.Gameplay.Battle.BattleDamageKind!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Framework.Gameplay.Battle.BattleDamageKind! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
}