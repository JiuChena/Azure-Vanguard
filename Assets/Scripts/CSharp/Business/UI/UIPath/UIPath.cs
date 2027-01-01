namespace Business.UI
{
    public static class UIPath
    {
        //地址以 AddressableAssetsData 中 UI-Panels-Load 组的实际配置为准（Address 字段 = PreloadPanel）
        public static string PRELOADERPANEL = "PreloadPanel";
        public static string HOMEPANEL = "HomePanel";
        public static string NOTICEPANEL = "NoticePanel";
        //角色列表面板（Prefab-UI-Panels-Normal 组；主城菜单栏"培养"入口打开）
        public static string CHARACTERLISTPANEL = "CharacterListPanel";
        //角色养成面板（Prefab-UI-Panels-Normal 组；角色列表面板点击列表项进入）
        public static string CULTIVATEPANEL = "CultivatePanel";
        //战斗选择出击面板（Prefab-UI-Panels-Normal 组；主城作战入口打开）
        public static string COMBATSELECTPANEL = "CombatSelectPanel";
        //编队（战备）面板（Prefab-UI-Panels-Normal 组；作战选择面板选关进入）
        public static string FORMATIONPANEL = "FormationPanel";
        public const string TEAMEDITPANEL = "TeamEditPanel";
        //战斗 HUD 面板（Prefab-UI-Panels-Normal 组；战斗场景装配完成后打开）
        public static string COMBATPANEL = "CombatPanel";
        //战斗状态过渡面板（Prefab-UI-Panels-Normal 组；UILayer.Top，高于 CombatPanel，播战斗开始/胜利/失败动画）
        public static string COMBATSTATEPANEL = "CombatStatePanel";
        public static string STATPANEL = "StatPanel";
        public static string LOADINGPANEL = "LoadingPanel";
        //HSM 状态调试面板（Prefab-UI-Panels-Normal 组；战斗场景 F1 切换开/关，左键点击角色选中）
        public static string HSMDEBUGPANEL = "HsmDebugPanel";
    }
}
