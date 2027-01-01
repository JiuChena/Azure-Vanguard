using System;
using Business.Gameplay.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>用一台透视相机和一张透明纹理合成战备页的角色模型。</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class FormationModelPreview : MonoBehaviour
    {
        [Header("预览取景")]
        // 采用偏窄的透视视角，尽量保持旧版正交构图。
        [SerializeField, Range(8f, 40f), Tooltip("透视相机的垂直视场角，单位为度。")]
        private float verticalFieldOfView = 12f;
        // 用相机取景控制角色在画面中的大小，不修改模型缩放。
        [SerializeField, Min(0.1f), Tooltip("角色脚底所在平面的垂直取景高度，单位为世界米；越小，画面中的角色越大。")]
        private float framingHeight = 2.25f;
        // 场地独立于 Canvas，用面板方向和世界距离确定离屏位置。
        [SerializeField, Tooltip("以面板为基准的预览场地偏移，单位为世界米。")]
        private Vector3 stageOffset = new Vector3(0f, 8192f, 0f);

        // 限制纹理尺寸；更小的画布使用实际像素数。
        private const int MaxTextureEdge = 1920;
        // 只在预览相机绘制期间覆盖 GTS 固定像素描边的显示尺寸。
        private static readonly int OutlineDisplaySizeId = Shader.PropertyToID("_GTSOutlineDisplaySize");
        // 复用 RawImage 的世界角点数组，避免渲染回调分配。
        private readonly Vector3[] frameCorners = new Vector3[4];

        // 槽号 → 模型实例和原 UI 挂点。
        private readonly (Transform model, RectTransform anchor)[] slots =
            new (Transform, RectTransform)[FormationTeamData.TeamSlotCount];
        // 槽号 → 场地挂点；调整挂点而不覆盖模型自身的动画。
        private readonly Transform[] mounts = new Transform[FormationTeamData.TeamSlotCount];
        // 负责在本面板 Canvas 内显示相机结果。
        private RawImage image;
        // 面板坐标系，用于从原挂点读取尺寸及朝向。
        private RectTransform panel;
        // 用于按 Canvas 缩放计算纹理的像素密度。
        private Canvas rootCanvas;
        // 预览独占的场地、相机和纹理。
        private GameObject stage;
        private Camera previewCamera;
        private RenderTexture target;

        /// <summary>取得指定槽位的场地挂点，供现有加载链路实例化。</summary>
        /// <param name="index">从零开始的槽位号。</param>
        /// <returns>场地里的槽位 Transform。</returns>
        public Transform GetSlotParent(int index)
        {
            if (stage == null) CreateStage();
            if (mounts[index] == null)
            {
                var mount = new GameObject($"Slot {index + 1}").transform;
                mount.SetParent(stage.transform, false);
                mounts[index] = mount;
            }
            return mounts[index];
        }

        /// <summary>首次展示模型时创建仅此面板持有的预览场地。</summary>
        private void CreateStage()
        {
            // 场地独立为根物体，不继承 Canvas 缩放，生命周期仍归战备面板。
            image = GetComponent<RawImage>();
            panel = (RectTransform)transform.parent;
            rootCanvas = image.canvas.rootCanvas;
            stage = new GameObject("FormationModelPreview (RT)");
            Scene ownerScene = gameObject.scene;
            if (Application.isPlaying && ownerScene.name == "DontDestroyOnLoad") DontDestroyOnLoad(stage);
            else if (stage.scene != ownerScene) SceneManager.MoveGameObjectToScene(stage, ownerScene);
            AlignStage();

            var cameraObject = new GameObject("Preview Camera");
            cameraObject.transform.SetParent(stage.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.orthographic = false;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.useOcclusionCulling = false;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.depth = -10f;
            previewCamera.cullingMask = 1 << gameObject.layer;
            UniversalAdditionalCameraData data = previewCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            stage.SetActive(isActiveAndEnabled);
        }

        /// <summary>登记槽位模型，并保持原 UI 挂点的激活语义。</summary>
        /// <param name="index">从零开始的槽位号。</param>
        /// <param name="model">场地里的模型；为空时注销该槽。</param>
        /// <param name="anchor">原始 UI 挂点；注销时可为空。</param>
        public void SetSlot(int index, Transform model, RectTransform anchor)
        {
            slots[index] = (model, anchor);
            if (model != null) model.gameObject.SetActive(anchor.gameObject.activeInHierarchy);
        }

        /// <summary>切换可见半页时同步模型激活，供调用方随后重播 Timeline。</summary>
        public void SyncVisibleSlots()
        {
            foreach (var (model, anchor) in slots)
            {
                if (model == null) continue;
                bool visible = anchor != null && anchor.gameObject.activeInHierarchy;
                if (model.gameObject.activeSelf != visible) model.gameObject.SetActive(visible);
            }
        }

        /// <summary>沿用面板的方向和离屏偏移，不继承面板的缩放。</summary>
        private void AlignStage()
        {
            stage.transform.SetPositionAndRotation(panel.position + panel.TransformDirection(stageOffset), panel.rotation);
        }

        private void LateUpdate()
        {
            if (stage == null) return;
            SyncVisibleSlots();

            // 使用 RawImage 的完整画幅，模型间距及脚底位置从现有挂点直接换算。
            Rect frame = image.rectTransform.rect;
            if (frame.width <= 0f || frame.height <= 0f)
            {
                previewCamera.enabled = false;
                image.enabled = false;
                return;
            }
            bool anyVisible = false;
            foreach (var (model, _) in slots)
                if (model != null && model.gameObject.activeSelf) { anyVisible = true; break; }
            image.enabled = anyVisible;
            if (!anyVisible)
            {
                previewCamera.enabled = false;
                return;
            }
            AlignStage();

            float pixelScale = Mathf.Min(rootCanvas.scaleFactor, MaxTextureEdge / Mathf.Max(frame.width, frame.height));
            int width = Mathf.Max(1, Mathf.RoundToInt(frame.width * pixelScale));
            int height = Mathf.Max(1, Mathf.RoundToInt(frame.height * pixelScale));
            if (target == null || target.width != width || target.height != height) SetTarget(width, height);
            previewCamera.enabled = true;

            // 将槽位在画面中的相对位置映射到取景平面，模型挂点保持单位缩放。
            float worldUnitsPerFrameUnit = framingHeight / frame.height;
            float distance = framingHeight * 0.5f / Mathf.Tan(verticalFieldOfView * 0.5f * Mathf.Deg2Rad);
            previewCamera.fieldOfView = verticalFieldOfView;
            previewCamera.aspect = frame.width / frame.height;
            previewCamera.farClipPlane = distance + 20f;
            previewCamera.transform.localPosition = new Vector3(0f, 0f, -distance);
            Quaternion inversePanelRotation = Quaternion.Inverse(panel.rotation);
            Vector2 frameCentre = frame.center;
            for (int i = 0; i < slots.Length; i++)
            {
                var (model, anchor) = slots[i];
                if (model == null || !model.gameObject.activeSelf) continue;
                Transform mount = mounts[i];
                Vector3 local = image.rectTransform.InverseTransformPoint(anchor.position);
                mount.localPosition = new Vector3(local.x - frameCentre.x, local.y - frameCentre.y, 0f) * worldUnitsPerFrameUnit;
                mount.localRotation = inversePanelRotation * anchor.rotation;
            }
        }

        /// <summary>仅在画幅改变时替换 RT；先断开旧纹理引用再释放。</summary>
        /// <param name="width">宽度，单位为像素。</param>
        /// <param name="height">高度，单位为像素。</param>
        private void SetTarget(int width, int height)
        {
            ReleaseTarget();
            target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Formation Model Preview",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            previewCamera.targetTexture = target;
            image.texture = target;
        }

        /// <summary>释放 GPU 纹理和相机、RawImage 持有的引用。</summary>
        private void ReleaseTarget()
        {
            if (target == null) return;
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (image != null) image.texture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        /// <summary>面板恢复显示时激活独立场地，继续复用相机和纹理。</summary>
        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginPreviewRendering;
            RenderPipelineManager.endCameraRendering += EndPreviewRendering;
            if (stage != null) stage.SetActive(true);
        }

        /// <summary>隐藏面板时停止相机渲染和场地内的模型播放。</summary>
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginPreviewRendering;
            RenderPipelineManager.endCameraRendering -= EndPreviewRendering;
            if (previewCamera != null) previewCamera.enabled = false;
            if (stage != null) stage.SetActive(false);
        }

        /// <summary>让预览相机按 RawImage 的最终屏幕尺寸计算描边像素。</summary>
        /// <param name="context">当前渲染上下文。</param>
        /// <param name="camera">即将渲染的相机。</param>
        private void BeginPreviewRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != previewCamera || image == null || rootCanvas == null) return;

            // 相机画布用投影后的实际尺寸；没有相机的世界画布按 Canvas 像素密度换算。
            RectTransform frame = image.rectTransform;
            Vector2 size = frame.rect.size * rootCanvas.scaleFactor;
            Camera uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay || uiCamera != null)
            {
                frame.GetWorldCorners(frameCorners);
                Vector2 origin = RectTransformUtility.WorldToScreenPoint(uiCamera, frameCorners[0]);
                size.x = Vector2.Distance(origin, RectTransformUtility.WorldToScreenPoint(uiCamera, frameCorners[3]));
                size.y = Vector2.Distance(origin, RectTransformUtility.WorldToScreenPoint(uiCamera, frameCorners[1]));
            }

            Shader.SetGlobalVector(OutlineDisplaySizeId, new Vector4(size.x, size.y, 0f, 0f));
        }

        /// <summary>预览绘制完成后恢复默认画幅，避免影响其他相机。</summary>
        /// <param name="context">当前渲染上下文。</param>
        /// <param name="camera">刚完成渲染的相机。</param>
        private void EndPreviewRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == previewCamera) Shader.SetGlobalVector(OutlineDisplaySizeId, Vector4.zero);
        }

        /// <summary>关闭面板时释放纹理并销毁独立场地。</summary>
        private void OnDestroy()
        {
            ReleaseTarget();
            if (stage != null) Destroy(stage);
            Array.Clear(slots, 0, slots.Length);
        }
    }
}
