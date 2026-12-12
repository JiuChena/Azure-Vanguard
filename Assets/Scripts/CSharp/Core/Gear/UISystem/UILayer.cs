namespace Core.Gear
{
    /// <summary>
    /// 各 UI 大层级的 Canvas 排序基值。
    /// </summary>
    public enum UILayer
    {
        /// <summary>底层，用于背景与主场景 UI。</summary>
        Bot = 0,
        /// <summary>中层，用于常规功能面板。</summary>
        Mid = 1000,
        /// <summary>顶层，用于弹出层与浮层。</summary>
        Top = 2000,
        /// <summary>系统层，用于系统级提示与全局覆盖。</summary>
        System = 3000,
    }
}
