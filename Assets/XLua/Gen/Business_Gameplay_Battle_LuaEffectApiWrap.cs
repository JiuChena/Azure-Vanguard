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
    public class BusinessGameplayBattleLuaEffectApiWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(Business.Gameplay.Battle.LuaEffectApi);
			Utils.BeginObjectRegister(type, L, translator, 0, 0, 0, 0);
			
			
			
			
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 29, 0, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "TriggerFromBehavior", _m_TriggerFromBehavior_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Health", _m_Health_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Stat", _m_Stat_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Parameter", _m_Parameter_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "PlayGroundEffect", _m_PlayGroundEffect_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "ClearModifiers", _m_ClearModifiers_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "AddModifier", _m_AddModifier_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Stacks", _m_Stacks_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Damage", _m_Damage_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Heal", _m_Heal_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Register", _m_Register_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Random", _m_Random_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Level", _m_Level_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "TalentLevel", _m_TalentLevel_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "UnitCount", _m_UnitCount_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "UnitAt", _m_UnitAt_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Source", _m_Source_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Target", _m_Target_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SameUnit", _m_SameUnit_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Alive", _m_Alive_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SameCamp", _m_SameCamp_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "RegisterOn", _m_RegisterOn_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "RemoveChild", _m_RemoveChild_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OwnedChild", _m_OwnedChild_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Roll", _m_Roll_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "FollowUpKind", _m_FollowUpKind_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SourceStat", _m_SourceStat_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "FollowUp", _m_FollowUp_xlua_st_);
            
			
            
			
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            return LuaAPI.luaL_error(L, "Business.Gameplay.Battle.LuaEffectApi does not have a constructor!");
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TriggerFromBehavior_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Core.Base.GAS.AbilityOwnerContext _ownerContext = (Core.Base.GAS.AbilityOwnerContext)translator.GetObject(L, 1, typeof(Core.Base.GAS.AbilityOwnerContext));
                    int _effectId = LuaAPI.xlua_tointeger(L, 2);
                    
                    Business.Gameplay.Battle.LuaEffectApi.TriggerFromBehavior( _ownerContext, _effectId );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Health_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Health( _instance );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Stat_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.GAS.Stat.StatType _type;translator.Get(L, 2, out _type);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Stat( _instance, _type );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Parameter_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    string _key = LuaAPI.lua_tostring(L, 2);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Parameter( _instance, _key );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_PlayGroundEffect_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    string _node = LuaAPI.lua_tostring(L, 2);
                    UnityEngine.Vector3 _center;translator.Get(L, 3, out _center);
                    float _radius = (float)LuaAPI.lua_tonumber(L, 4);
                    
                    Business.Gameplay.Battle.LuaEffectApi.PlayGroundEffect( _instance, _node, _center, _radius );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ClearModifiers_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                    Business.Gameplay.Battle.LuaEffectApi.ClearModifiers( _instance );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_AddModifier_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.GAS.Stat.StatType _type;translator.Get(L, 2, out _type);
                    Business.Gameplay.GAS.Stat.StatModifier.ModifierType _kind;translator.Get(L, 3, out _kind);
                    float _value = (float)LuaAPI.lua_tonumber(L, 4);
                    
                    Business.Gameplay.Battle.LuaEffectApi.AddModifier( _instance, _type, _kind, _value );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Stacks_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Stacks( _instance );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Damage_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    float _multiplier = (float)LuaAPI.lua_tonumber(L, 2);
                    float _flatDamage = (float)LuaAPI.lua_tonumber(L, 3);
                    Business.Gameplay.Battle.BattleDamageKind _kind;translator.Get(L, 4, out _kind);
                    
                    Business.Gameplay.Battle.LuaEffectApi.Damage( _instance, _multiplier, _flatDamage, _kind );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Heal_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    float _value = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    Business.Gameplay.Battle.LuaEffectApi.Heal( _instance, _value );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Register_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    int _effectId = LuaAPI.xlua_tointeger(L, 2);
                    int _level = LuaAPI.xlua_tointeger(L, 3);
                    
                    Business.Gameplay.Battle.LuaEffectApi.Register( _instance, _effectId, _level );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Random_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    int _exclusiveMax = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Random( _instance, _exclusiveMax );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Level_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Level( _instance );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TalentLevel_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.TalentLevel( _instance );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_UnitCount_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.UnitCount( _instance );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_UnitAt_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    int _index = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.UnitAt( _instance, _index );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Source_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Source( _instance );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Target_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Target( _instance );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SameUnit_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.Battle.BattleUnitState _first = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Business.Gameplay.Battle.BattleUnitState));
                    Business.Gameplay.Battle.BattleUnitState _second = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Business.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.SameUnit( _first, _second );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Alive_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.Battle.BattleUnitState _unit = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Business.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Alive( _unit );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SameCamp_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.Battle.BattleUnitState _first = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Business.Gameplay.Battle.BattleUnitState));
                    Business.Gameplay.Battle.BattleUnitState _second = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Business.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.SameCamp( _first, _second );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RegisterOn_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.Battle.BattleUnitState _unit = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Business.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.RegisterOn( _instance, _unit );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RemoveChild_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.Battle.BattleUnitState _unit = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Business.Gameplay.Battle.BattleUnitState));
                    Business.Gameplay.GAS.Buff.EffectInstance _child = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 3, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                    Business.Gameplay.Battle.LuaEffectApi.RemoveChild( _instance, _unit, _child );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OwnedChild_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.GAS.Buff.EffectInstance _child = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 2, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.OwnedChild( _instance, _child );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Roll_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    float _chance = (float)LuaAPI.lua_tonumber(L, 2);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.Roll( _instance, _chance );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_FollowUpKind_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.FollowUpKind(  );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SourceStat_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.GAS.Stat.StatType _type;translator.Get(L, 2, out _type);
                    
                        var gen_ret = Business.Gameplay.Battle.LuaEffectApi.SourceStat( _instance, _type );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_FollowUp_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Business.Gameplay.GAS.Buff.EffectInstance _instance = (Business.Gameplay.GAS.Buff.EffectInstance)translator.GetObject(L, 1, typeof(Business.Gameplay.GAS.Buff.EffectInstance));
                    Business.Gameplay.Battle.BattleUnitState _target = (Business.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Business.Gameplay.Battle.BattleUnitState));
                    float _value = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    Business.Gameplay.Battle.LuaEffectApi.FollowUp( _instance, _target, _value );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        
        
		
		
		
		
    }
}
