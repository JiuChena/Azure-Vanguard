namespace Business
{
    /// <summary>启动时向基础模块提供的项目参数。</summary>
    public static class CorePathDependencies
    {
        // 与 Addressables 的 UI-Basic 组保持一致。
        public const string CanvasAddress = "Canvas";

        // 与现有玩家设置存档的目录和文件名保持一致。
        public const string AudioFolder = "PlayerData/Setting/";
        public const string AudioFile = "GlobalAudio";
    }
}
