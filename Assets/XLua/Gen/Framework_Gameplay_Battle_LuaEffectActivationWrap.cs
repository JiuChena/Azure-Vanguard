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
    public class FrameworkGameplayBattleLuaEffectActivationWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(Framework.Gameplay.Battle.LuaEffectActivation);
			Utils.BeginObjectRegister(type, L, translator, 0, 3, 5, 0);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "UnitAt", _m_UnitAt);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Parameter", _m_Parameter);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Apply", _m_Apply);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "Source", _g_get_Source);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Target", _g_get_Target);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Count", _g_get_Count);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Elapsed", _g_get_Elapsed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Epoch", _g_get_Epoch);
            
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 7, 0, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "Health", _m_Health_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "MaxHealth", _m_MaxHealth_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Alive", _m_Alive_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Same", _m_Same_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SameCamp", _m_SameCamp_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "DistanceSquared", _m_DistanceSquared_xlua_st_);
            
			
            
			
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            
			try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
				if(LuaAPI.lua_gettop(L) == 2 && translator.Assignable<Framework.Gameplay.Battle.EffectActivationContext>(L, 2))
				{
					Framework.Gameplay.Battle.EffectActivationContext _context;translator.Get(L, 2, out _context);
					
					var gen_ret = new Framework.Gameplay.Battle.LuaEffectActivation(_context);
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.LuaEffectActivation constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_UnitAt(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _index = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.UnitAt( _index );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Parameter(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _key = LuaAPI.lua_tostring(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.Parameter( _key );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Apply(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    Framework.Gameplay.Battle.BattleUnitState _unit = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                    gen_to_be_invoked.Apply( _unit );
                    
                    
                    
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
                    Framework.Gameplay.Battle.BattleUnitState _unit = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.Health( _unit );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_MaxHealth_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Framework.Gameplay.Battle.BattleUnitState _unit = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.MaxHealth( _unit );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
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
                    Framework.Gameplay.Battle.BattleUnitState _unit = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.Alive( _unit );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Same_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Framework.Gameplay.Battle.BattleUnitState _first = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    Framework.Gameplay.Battle.BattleUnitState _second = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.Same( _first, _second );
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
                    Framework.Gameplay.Battle.BattleUnitState _first = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    Framework.Gameplay.Battle.BattleUnitState _second = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.SameCamp( _first, _second );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_DistanceSquared_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    Framework.Gameplay.Battle.BattleUnitState _first = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    Framework.Gameplay.Battle.BattleUnitState _second = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = Framework.Gameplay.Battle.LuaEffectActivation.DistanceSquared( _first, _second );
                        LuaAPI.lua_pushnumber(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Source(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Source);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Target(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Target);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Count(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.Count);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Elapsed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.Elapsed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Epoch(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.LuaEffectActivation gen_to_be_invoked = (Framework.Gameplay.Battle.LuaEffectActivation)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.Epoch);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
		
		
    }
}
