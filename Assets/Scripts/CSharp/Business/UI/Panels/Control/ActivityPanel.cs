using Core.Base;
using UnityEngine;

namespace Business.UI
{
    /// <summary>Provides the prefab component for Lua-backed activity panels.</summary>
    public sealed class ActivityPanel : PanelBase
    {
        // Script that binds and updates the panel's visual components.
        [Header("Lua Scripts")]
        [SerializeField, Tooltip("Lua script for component bindings and visual updates.")]
        private TextAsset viewScript;

        // Script that provides data for the activity page.
        [SerializeField, Tooltip("Lua script for loading and holding activity data.")]
        private TextAsset modelScript;

        // Script that coordinates panel interactions and lifecycle callbacks.
        [SerializeField, Tooltip("Lua script for panel interactions and lifecycle callbacks.")]
        private TextAsset controllerScript;

        /// <summary>Gets the configured visual binding script, if assigned.</summary>
        public TextAsset ViewScript => viewScript;

        /// <summary>Gets the configured data script, if assigned.</summary>
        public TextAsset ModelScript => modelScript;

        /// <summary>Gets the configured controller script, if assigned.</summary>
        public TextAsset ControllerScript => controllerScript;

        /// <summary>Reserves the panel event initialization hook.</summary>
        protected override void EventInit() { }

        /// <summary>Reserves the panel component initialization hook.</summary>
        protected override void ComponentInit() { }
    }
}
