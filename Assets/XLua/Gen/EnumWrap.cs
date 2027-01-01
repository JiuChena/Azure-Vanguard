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
    
    public class BusinessGameplayGASStatStatTypeWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Business.Gameplay.GAS.Stat.StatType), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Business.Gameplay.GAS.Stat.StatType), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Business.Gameplay.GAS.Stat.StatType), L, null, 12, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "MaxHp", Business.Gameplay.GAS.Stat.StatType.MaxHp);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Atk", Business.Gameplay.GAS.Stat.StatType.Atk);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Def", Business.Gameplay.GAS.Stat.StatType.Def);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CritRate", Business.Gameplay.GAS.Stat.StatType.CritRate);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CritDmg", Business.Gameplay.GAS.Stat.StatType.CritDmg);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "EnergyRecharge", Business.Gameplay.GAS.Stat.StatType.EnergyRecharge);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "DamageBonus", Business.Gameplay.GAS.Stat.StatType.DamageBonus);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "HealBonus", Business.Gameplay.GAS.Stat.StatType.HealBonus);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "MoveSpeed", Business.Gameplay.GAS.Stat.StatType.MoveSpeed);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "AtkInterval", Business.Gameplay.GAS.Stat.StatType.AtkInterval);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Range", Business.Gameplay.GAS.Stat.StatType.Range);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Business.Gameplay.GAS.Stat.StatType), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushBusinessGameplayGASStatStatType(L, (Business.Gameplay.GAS.Stat.StatType)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "MaxHp"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.MaxHp);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Atk"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.Atk);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Def"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.Def);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CritRate"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.CritRate);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CritDmg"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.CritDmg);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "EnergyRecharge"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.EnergyRecharge);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "DamageBonus"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.DamageBonus);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "HealBonus"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.HealBonus);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "MoveSpeed"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.MoveSpeed);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "AtkInterval"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.AtkInterval);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Range"))
                {
                    translator.PushBusinessGameplayGASStatStatType(L, Business.Gameplay.GAS.Stat.StatType.Range);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Business.Gameplay.GAS.Stat.StatType!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Business.Gameplay.GAS.Stat.StatType! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class BusinessGameplayGASStatStatModifierModifierTypeWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Business.Gameplay.GAS.Stat.StatModifier.ModifierType), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Business.Gameplay.GAS.Stat.StatModifier.ModifierType), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Business.Gameplay.GAS.Stat.StatModifier.ModifierType), L, null, 4, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Flat", Business.Gameplay.GAS.Stat.StatModifier.ModifierType.Flat);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "PercentAdd", Business.Gameplay.GAS.Stat.StatModifier.ModifierType.PercentAdd);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Mul", Business.Gameplay.GAS.Stat.StatModifier.ModifierType.Mul);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Business.Gameplay.GAS.Stat.StatModifier.ModifierType), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushBusinessGameplayGASStatStatModifierModifierType(L, (Business.Gameplay.GAS.Stat.StatModifier.ModifierType)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "Flat"))
                {
                    translator.PushBusinessGameplayGASStatStatModifierModifierType(L, Business.Gameplay.GAS.Stat.StatModifier.ModifierType.Flat);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "PercentAdd"))
                {
                    translator.PushBusinessGameplayGASStatStatModifierModifierType(L, Business.Gameplay.GAS.Stat.StatModifier.ModifierType.PercentAdd);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Mul"))
                {
                    translator.PushBusinessGameplayGASStatStatModifierModifierType(L, Business.Gameplay.GAS.Stat.StatModifier.ModifierType.Mul);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Business.Gameplay.GAS.Stat.StatModifier.ModifierType!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Business.Gameplay.GAS.Stat.StatModifier.ModifierType! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class BusinessGameplayBattleBattleDamageKindWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(Business.Gameplay.Battle.BattleDamageKind), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(Business.Gameplay.Battle.BattleDamageKind), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(Business.Gameplay.Battle.BattleDamageKind), L, null, 5, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "NormalAttack", Business.Gameplay.Battle.BattleDamageKind.NormalAttack);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Skill", Business.Gameplay.Battle.BattleDamageKind.Skill);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "FollowUp", Business.Gameplay.Battle.BattleDamageKind.FollowUp);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Other", Business.Gameplay.Battle.BattleDamageKind.Other);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(Business.Gameplay.Battle.BattleDamageKind), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushBusinessGameplayBattleBattleDamageKind(L, (Business.Gameplay.Battle.BattleDamageKind)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "NormalAttack"))
                {
                    translator.PushBusinessGameplayBattleBattleDamageKind(L, Business.Gameplay.Battle.BattleDamageKind.NormalAttack);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Skill"))
                {
                    translator.PushBusinessGameplayBattleBattleDamageKind(L, Business.Gameplay.Battle.BattleDamageKind.Skill);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "FollowUp"))
                {
                    translator.PushBusinessGameplayBattleBattleDamageKind(L, Business.Gameplay.Battle.BattleDamageKind.FollowUp);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Other"))
                {
                    translator.PushBusinessGameplayBattleBattleDamageKind(L, Business.Gameplay.Battle.BattleDamageKind.Other);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for Business.Gameplay.Battle.BattleDamageKind!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for Business.Gameplay.Battle.BattleDamageKind! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
}