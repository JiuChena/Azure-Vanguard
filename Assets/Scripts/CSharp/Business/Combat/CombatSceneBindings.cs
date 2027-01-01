using System.Collections.Generic;
using Business.Gameplay.Battle;
using UnityEngine;

namespace Business.Combat
{
    /// <summary>Stores battle scene references authored in the Inspector.</summary>
    public sealed class CombatSceneBindings : MonoBehaviour
    {
        // Rules for the level.
        [Tooltip("Level rules for the guard point, resource economy and battle outcome.")]
        [SerializeField] private LevelConfig levelConfig;

        // Stage and wave overrides for direct scene play.
        [Header("Direct Scene Play")]
        [Tooltip("Stage ID used when playing this scene directly.")]
        [SerializeField] private string debugStageId = "LV_0001";
        [Tooltip("Wave table used when playing this scene directly.")]
        [SerializeField] private string debugWaveTable = "Wave_LV_0001";

        // Opposite corners of the deployment area.
        [Header("Deployment")]
        [Tooltip("First corner of the world-space deployment bounds.")]
        [SerializeField] private Transform deployAreaPointA;
        [Tooltip("Opposite corner of the world-space deployment bounds.")]
        [SerializeField] private Transform deployAreaPointB;

        // Radius and layers used to validate deployment.
        [Tooltip("Deployment overlap radius in metres.")]
        [SerializeField] private float deployCheckRadius = 1f;
        [Tooltip("Layers that block deployment.")]
        [SerializeField] private LayerMask unputableLayers;
        [Tooltip("Allowed ground layers. An empty mask skips the ground check.")]
        [SerializeField] private LayerMask placeableGroundLayers;

        // Deployment preview appearance.
        [Header("Deployment Preview")]
        [Tooltip("Opacity multiplier for the deployment preview.")]
        [SerializeField] private float ghostAlpha = 0.5f;
        [Tooltip("Tint applied when the position cannot be used.")]
        [SerializeField] private Color ghostInvalidTint = new Color(1f, 0.35f, 0.35f);

        // Objective and parent for spawned views.
        [Header("Scene References")]
        [Tooltip("Objective anchor used by enemies and guard-point checks.")]
        [SerializeField] private Transform guardPoint;
        [Tooltip("Optional parent for spawned combat views.")]
        [SerializeField] private Transform viewRoot;

        // Enemy spawn spacing, spawn IDs and route IDs.
        [Tooltip("Delay between enemies in one spawn batch, in seconds.")]
        [SerializeField] private float spawnInterval = 1.5f;
        [Tooltip("Maps wave spawn point IDs to scene transforms.")]
        [SerializeField] private List<SpawnPointBinding> spawnPoints = new List<SpawnPointBinding>();
        [Tooltip("Maps route IDs to world-space waypoints.")]
        [SerializeField] private List<EnemyRoute> routes = new List<EnemyRoute>();

        /// <summary>Copies the authored bindings into a battle configuration.</summary>
        /// <returns>Configuration with the scene's default stage and wave IDs.</returns>
        public CombatBattleConfig BuildBattleConfig()
        {
            return new CombatBattleConfig
            {
                LevelConfig = levelConfig,
                StageId = debugStageId,
                WaveTable = debugWaveTable,
                GuardPoint = guardPoint,
                ViewRoot = viewRoot,
                DeployAreaPointA = deployAreaPointA,
                DeployAreaPointB = deployAreaPointB,
                DeployCheckRadius = deployCheckRadius,
                UnputableLayers = unputableLayers,
                PlaceableGroundLayers = placeableGroundLayers,
                GhostAlpha = ghostAlpha,
                GhostInvalidTint = ghostInvalidTint,
                SpawnInterval = spawnInterval,
                SpawnPoints = spawnPoints,
                Routes = routes,
            };
        }

        /// <summary>Draws authored deployment bounds, routes and the live deployment test.</summary>
        private void OnDrawGizmos()
        {
            if (deployAreaPointA != null && deployAreaPointB != null)
            {
                Vector3 min = Vector3.Min(deployAreaPointA.position, deployAreaPointB.position);
                Vector3 max = Vector3.Max(deployAreaPointA.position, deployAreaPointB.position);
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube((min + max) * 0.5f, max - min);
                Gizmos.DrawSphere(deployAreaPointA.position, 0.15f);
                Gizmos.DrawSphere(deployAreaPointB.position, 0.15f);

                if (Application.isPlaying)
                {
                    CombatCommandService deploy = CombatService.Instance.Commands;
                    if (deploy != null && !string.IsNullOrEmpty(deploy.DraggingUnitId))
                    {
                        Vector3 checkPoint = deploy.DebugCheckPoint;
                        Camera camera = Camera.main;
                        if (camera != null)
                        {
                            Vector3 origin = camera.transform.position;
                            Gizmos.color = Color.white;
                            Gizmos.DrawSphere(origin, 0.12f);
                            Gizmos.DrawLine(origin, checkPoint);
                            Gizmos.color = Color.gray;
                            Gizmos.DrawLine(origin, origin + (checkPoint - origin).normalized * 2f);
                        }

                        Gizmos.color = Color.yellow;
                        Gizmos.DrawLine(checkPoint, checkPoint + Vector3.up * 3f);
                        Gizmos.color = deploy.DebugCheckDeployable ? Color.green : Color.red;
                        Gizmos.DrawWireSphere(checkPoint, deployCheckRadius);
                    }
                }
            }

            if (routes == null) return;
            for (int index = 0; index < routes.Count; index++)
            {
                EnemyRoute route = routes[index];
                if (route == null || !route.showGizmos || route.points == null) continue;
                Gizmos.color = Color.HSVToRGB((index * 0.35f) % 1f, 0.75f, 1f);
                for (int pointIndex = 0; pointIndex < route.points.Count; pointIndex++)
                {
                    Gizmos.DrawWireSphere(route.points[pointIndex], 0.2f);
                    if (pointIndex > 0) Gizmos.DrawLine(route.points[pointIndex - 1], route.points[pointIndex]);
                }
            }
        }
    }
}
