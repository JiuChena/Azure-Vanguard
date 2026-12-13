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
    public class FrameworkGameplayBattleCombatServiceWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(Framework.Gameplay.Battle.CombatService);
			Utils.BeginObjectRegister(type, L, translator, 0, 29, 36, 0);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Reset", _m_Reset);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Dispose", _m_Dispose);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "EndBattle", _m_EndBattle);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "BeginBattleAsync", _m_BeginBattleAsync);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Tick", _m_Tick);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "RequestPause", _m_RequestPause);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ReleasePause", _m_ReleasePause);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryGetUnitByView", _m_TryGetUnitByView);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "IsUnitDeployed", _m_IsUnitDeployed);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "BeginDeployDrag", _m_BeginDeployDrag);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "UpdateDeployDrag", _m_UpdateDeployDrag);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "EndDeployDrag", _m_EndDeployDrag);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "CancelDeployDrag", _m_CancelDeployDrag);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "IsDeployable", _m_IsDeployable);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SubmitDeploy", _m_SubmitDeploy);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SubmitMove", _m_SubmitMove);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SubmitRevive", _m_SubmitRevive);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryGetDeployCost", _m_TryGetDeployCost);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "GetReviveCost", _m_GetReviveCost);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Step", _m_Step);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "RequestSceneBattleAsync", _m_RequestSceneBattleAsync);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "UnitSpawned", _e_UnitSpawned);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "UnitDowned", _e_UnitDowned);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "UnitRevived", _e_UnitRevived);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "EnemyRemoved", _e_EnemyRemoved);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "PointsChanged", _e_PointsChanged);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "WaveChanged", _e_WaveChanged);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "OutcomeDecided", _e_OutcomeDecided);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "DamageDealt", _e_DamageDealt);
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "Roster", _g_get_Roster);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Resources", _g_get_Resources);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "OutcomeService", _g_get_OutcomeService);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Commands", _g_get_Commands);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Effects", _g_get_Effects);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Views", _g_get_Views);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Floater", _g_get_Floater);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Deploy", _g_get_Deploy);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Events", _g_get_Events);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Assembly", _g_get_Assembly);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "DeployRoster", _g_get_DeployRoster);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SimulationPaused", _g_get_SimulationPaused);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "DataPack", _g_get_DataPack);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Rng", _g_get_Rng);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Waves", _g_get_Waves);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "WaveService", _g_get_WaveService);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsBattleActive", _g_get_IsBattleActive);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsBattlePreparingOrActive", _g_get_IsBattlePreparingOrActive);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BattleSessionId", _g_get_BattleSessionId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Cooldowns", _g_get_Cooldowns);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Ledger", _g_get_Ledger);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Points", _g_get_Points);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SecondsToNextSupply", _g_get_SecondsToNextSupply);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GuardPoint", _g_get_GuardPoint);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GuardPointPosition", _g_get_GuardPointPosition);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Outcome", _g_get_Outcome);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Snapshot", _g_get_Snapshot);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CommandLog", _g_get_CommandLog);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Units", _g_get_Units);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MaxDeployed", _g_get_MaxDeployed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "DeployedCharacterCount", _g_get_DeployedCharacterCount);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "TotalWaves", _g_get_TotalWaves);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CurrentWaveNumber", _g_get_CurrentWaveNumber);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "AllSpawned", _g_get_AllSpawned);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GuardHp", _g_get_GuardHp);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GuardMaxHp", _g_get_GuardMaxHp);
            
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 2, 1, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "CreateForSimulation", _m_CreateForSimulation_xlua_st_);
            
			
            
			Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "Instance", _g_get_Instance);
            
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            
			try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
				if(LuaAPI.lua_gettop(L) == 1)
				{
					
					var gen_ret = new Framework.Gameplay.Battle.CombatService();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_CreateForSimulation_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
			    int gen_param_count = LuaAPI.lua_gettop(L);
            
                if(gen_param_count == 7&& translator.Assignable<Framework.Gameplay.Battle.GuardPointState>(L, 1)&& translator.Assignable<UnityEngine.Vector3>(L, 2)&& translator.Assignable<Framework.Gameplay.Battle.PointLedger>(L, 3)&& translator.Assignable<Framework.Gameplay.Battle.IBattleWaveDriver>(L, 4)&& translator.Assignable<Framework.Gameplay.Battle.BattleDataPack>(L, 5)&& translator.Assignable<Framework.Gameplay.Battle.BattleOutcomeEvaluator>(L, 6)&& translator.Assignable<System.Random>(L, 7)) 
                {
                    Framework.Gameplay.Battle.GuardPointState _guardPoint = (Framework.Gameplay.Battle.GuardPointState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.GuardPointState));
                    UnityEngine.Vector3 _guardPosition;translator.Get(L, 2, out _guardPosition);
                    Framework.Gameplay.Battle.PointLedger _ledger = (Framework.Gameplay.Battle.PointLedger)translator.GetObject(L, 3, typeof(Framework.Gameplay.Battle.PointLedger));
                    Framework.Gameplay.Battle.IBattleWaveDriver _waves = (Framework.Gameplay.Battle.IBattleWaveDriver)translator.GetObject(L, 4, typeof(Framework.Gameplay.Battle.IBattleWaveDriver));
                    Framework.Gameplay.Battle.BattleDataPack _data = (Framework.Gameplay.Battle.BattleDataPack)translator.GetObject(L, 5, typeof(Framework.Gameplay.Battle.BattleDataPack));
                    Framework.Gameplay.Battle.BattleOutcomeEvaluator _evaluator = (Framework.Gameplay.Battle.BattleOutcomeEvaluator)translator.GetObject(L, 6, typeof(Framework.Gameplay.Battle.BattleOutcomeEvaluator));
                    System.Random _rng = (System.Random)translator.GetObject(L, 7, typeof(System.Random));
                    
                        var gen_ret = Framework.Gameplay.Battle.CombatService.CreateForSimulation( _guardPoint, _guardPosition, _ledger, _waves, _data, _evaluator, _rng );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                if(gen_param_count == 6&& translator.Assignable<Framework.Gameplay.Battle.GuardPointState>(L, 1)&& translator.Assignable<UnityEngine.Vector3>(L, 2)&& translator.Assignable<Framework.Gameplay.Battle.PointLedger>(L, 3)&& translator.Assignable<Framework.Gameplay.Battle.IBattleWaveDriver>(L, 4)&& translator.Assignable<Framework.Gameplay.Battle.BattleDataPack>(L, 5)&& translator.Assignable<Framework.Gameplay.Battle.BattleOutcomeEvaluator>(L, 6)) 
                {
                    Framework.Gameplay.Battle.GuardPointState _guardPoint = (Framework.Gameplay.Battle.GuardPointState)translator.GetObject(L, 1, typeof(Framework.Gameplay.Battle.GuardPointState));
                    UnityEngine.Vector3 _guardPosition;translator.Get(L, 2, out _guardPosition);
                    Framework.Gameplay.Battle.PointLedger _ledger = (Framework.Gameplay.Battle.PointLedger)translator.GetObject(L, 3, typeof(Framework.Gameplay.Battle.PointLedger));
                    Framework.Gameplay.Battle.IBattleWaveDriver _waves = (Framework.Gameplay.Battle.IBattleWaveDriver)translator.GetObject(L, 4, typeof(Framework.Gameplay.Battle.IBattleWaveDriver));
                    Framework.Gameplay.Battle.BattleDataPack _data = (Framework.Gameplay.Battle.BattleDataPack)translator.GetObject(L, 5, typeof(Framework.Gameplay.Battle.BattleDataPack));
                    Framework.Gameplay.Battle.BattleOutcomeEvaluator _evaluator = (Framework.Gameplay.Battle.BattleOutcomeEvaluator)translator.GetObject(L, 6, typeof(Framework.Gameplay.Battle.BattleOutcomeEvaluator));
                    
                        var gen_ret = Framework.Gameplay.Battle.CombatService.CreateForSimulation( _guardPoint, _guardPosition, _ledger, _waves, _data, _evaluator );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
            return LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.CreateForSimulation!");
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Reset(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.Reset(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Dispose(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.Dispose(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_EndBattle(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _session = LuaAPI.xlua_tointeger(L, 2);
                    
                    gen_to_be_invoked.EndBattle( _session );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_BeginBattleAsync(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    Framework.Gameplay.Battle.CombatBattleConfig _config = (Framework.Gameplay.Battle.CombatBattleConfig)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.CombatBattleConfig));
                    
                        var gen_ret = gen_to_be_invoked.BeginBattleAsync( _config );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Tick(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _dt = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.Tick( _dt );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RequestPause(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _source = LuaAPI.lua_tostring(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.RequestPause( _source );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ReleasePause(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _source = LuaAPI.lua_tostring(L, 2);
                    int _session = LuaAPI.xlua_tointeger(L, 3);
                    
                    gen_to_be_invoked.ReleasePause( _source, _session );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryGetUnitByView(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    UnityEngine.GameObject _view = (UnityEngine.GameObject)translator.GetObject(L, 2, typeof(UnityEngine.GameObject));
                    Framework.Gameplay.Battle.BattleUnitState _unit;
                    
                        var gen_ret = gen_to_be_invoked.TryGetUnitByView( _view, out _unit );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    translator.Push(L, _unit);
                        
                    
                    
                    
                    return 2;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_IsUnitDeployed(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.IsUnitDeployed( _unitId );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_BeginDeployDrag(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    
                    gen_to_be_invoked.BeginDeployDrag( _unitId );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_UpdateDeployDrag(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    UnityEngine.Vector3 _worldPoint;translator.Get(L, 2, out _worldPoint);
                    
                    gen_to_be_invoked.UpdateDeployDrag( _worldPoint );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_EndDeployDrag(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    UnityEngine.Vector3 _worldPoint;translator.Get(L, 2, out _worldPoint);
                    
                        var gen_ret = gen_to_be_invoked.EndDeployDrag( _worldPoint );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_CancelDeployDrag(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.CancelDeployDrag(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_IsDeployable(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    UnityEngine.Vector3 _point;translator.Get(L, 2, out _point);
                    
                        var gen_ret = gen_to_be_invoked.IsDeployable( _point );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SubmitDeploy(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    UnityEngine.Vector3 _position;translator.Get(L, 3, out _position);
                    
                        var gen_ret = gen_to_be_invoked.SubmitDeploy( _unitId, _position );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SubmitMove(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    UnityEngine.Vector3 _position;translator.Get(L, 3, out _position);
                    
                        var gen_ret = gen_to_be_invoked.SubmitMove( _unitId, _position );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SubmitRevive(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.SubmitRevive( _unitId );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryGetDeployCost(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _unitId = LuaAPI.lua_tostring(L, 2);
                    int _cost;
                    
                        var gen_ret = gen_to_be_invoked.TryGetDeployCost( _unitId, out _cost );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    LuaAPI.xlua_pushinteger(L, _cost);
                        
                    
                    
                    
                    return 2;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_GetReviveCost(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    Framework.Gameplay.Battle.BattleUnitState _unit = (Framework.Gameplay.Battle.BattleUnitState)translator.GetObject(L, 2, typeof(Framework.Gameplay.Battle.BattleUnitState));
                    
                        var gen_ret = gen_to_be_invoked.GetReviveCost( _unit );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Step(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _dt = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.Step( _dt );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RequestSceneBattleAsync(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _stageId = LuaAPI.lua_tostring(L, 2);
                    string[] _unitIds = (string[])translator.GetObject(L, 3, typeof(string[]));
                    
                        var gen_ret = gen_to_be_invoked.RequestSceneBattleAsync( _stageId, _unitIds );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Instance(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    translator.Push(L, Framework.Gameplay.Battle.CombatService.Instance);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Roster(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Roster);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Resources(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Resources);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_OutcomeService(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.OutcomeService);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Commands(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Commands);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Effects(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Effects);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Views(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Views);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Floater(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Floater);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Deploy(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Deploy);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Events(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Events);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Assembly(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Assembly);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_DeployRoster(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.PushAny(L, gen_to_be_invoked.DeployRoster);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SimulationPaused(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.SimulationPaused);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_DataPack(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.DataPack);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Rng(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Rng);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Waves(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.PushAny(L, gen_to_be_invoked.Waves);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_WaveService(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.WaveService);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsBattleActive(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsBattleActive);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsBattlePreparingOrActive(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsBattlePreparingOrActive);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BattleSessionId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.BattleSessionId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Cooldowns(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Cooldowns);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Ledger(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Ledger);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Points(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.Points);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SecondsToNextSupply(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SecondsToNextSupply);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GuardPoint(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.GuardPoint);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GuardPointPosition(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.PushUnityEngineVector3(L, gen_to_be_invoked.GuardPointPosition);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Outcome(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Outcome);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Snapshot(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Snapshot);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CommandLog(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.CommandLog);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Units(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                translator.PushAny(L, gen_to_be_invoked.Units);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MaxDeployed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.MaxDeployed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_DeployedCharacterCount(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.DeployedCharacterCount);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_TotalWaves(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.TotalWaves);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CurrentWaveNumber(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.CurrentWaveNumber);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_AllSpawned(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.AllSpawned);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GuardHp(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.GuardHp);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GuardMaxHp(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.GuardMaxHp);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_UnitSpawned(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleUnitState> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleUnitState>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleUnitState>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.UnitSpawned += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.UnitSpawned -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.UnitSpawned!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_UnitDowned(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleUnitState> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleUnitState>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleUnitState>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.UnitDowned += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.UnitDowned -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.UnitDowned!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_UnitRevived(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleUnitState> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleUnitState>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleUnitState>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.UnitRevived += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.UnitRevived -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.UnitRevived!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_EnemyRemoved(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleUnitState> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleUnitState>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleUnitState>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.EnemyRemoved += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.EnemyRemoved -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.EnemyRemoved!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_PointsChanged(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<int> gen_delegate = translator.GetDelegate<System.Action<int>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<int>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.PointsChanged += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.PointsChanged -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.PointsChanged!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_WaveChanged(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<int> gen_delegate = translator.GetDelegate<System.Action<int>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<int>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.WaveChanged += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.WaveChanged -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.WaveChanged!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_OutcomeDecided(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleOutcome> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleOutcome>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleOutcome>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.OutcomeDecided += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.OutcomeDecided -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.OutcomeDecided!");
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _e_DamageDealt(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    int gen_param_count = LuaAPI.lua_gettop(L);
			Framework.Gameplay.Battle.CombatService gen_to_be_invoked = (Framework.Gameplay.Battle.CombatService)translator.FastGetCSObj(L, 1);
                System.Action<Framework.Gameplay.Battle.BattleDamageEvent> gen_delegate = translator.GetDelegate<System.Action<Framework.Gameplay.Battle.BattleDamageEvent>>(L, 3);
                if (gen_delegate == null) {
                    return LuaAPI.luaL_error(L, "#3 need System.Action<Framework.Gameplay.Battle.BattleDamageEvent>!");
                }
				
				if (gen_param_count == 3)
				{
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "+")) {
						gen_to_be_invoked.DamageDealt += gen_delegate;
						return 0;
					} 
					
					
					if (LuaAPI.xlua_is_eq_str(L, 2, "-")) {
						gen_to_be_invoked.DamageDealt -= gen_delegate;
						return 0;
					} 
					
				}
			} catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
			LuaAPI.luaL_error(L, "invalid arguments to Framework.Gameplay.Battle.CombatService.DamageDealt!");
            return 0;
        }
        
		
		
    }
}
