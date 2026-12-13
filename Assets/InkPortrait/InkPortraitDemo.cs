using UnityEngine;

namespace AzureVanguard.InkPortrait
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class InkPortraitDemo : MonoBehaviour
    {
        [Header("CH0221")]
        [SerializeField] private GameObject model;
        [SerializeField] private Mesh smoothBody;
        [Tooltip("按模型子网格顺序排列：脸、眼口、眉毛、服装、头发。")]
        [SerializeField] private Material[] bodyMaterials;
        [SerializeField] private Material haloMaterial;
        [SerializeField] private AnimationClip idle;
        [SerializeField] private AnimationClip walk;

        [Header("Stage")]
        [SerializeField] private Camera portraitCamera;
        [SerializeField] private MeshRenderer paper;
        [Tooltip("播放时按 C 对照、W 切换动作、空格暂停、R 复位。左键拖动或左右键旋转，滚轮缩放。")]
        [SerializeField, Range(-180f, 180f)] private float startAngle = -12f;

        private const float ComparisonOffset = 0.405f;
        private const float StartTime = 1.3f;
        private GameObject portrait;
        private GameObject reference;
        private AnimationClip motion;
        private MaterialPropertyBlock properties;
        private Vector3 cameraStart;
        private float fullSize;
        private float aspect;
        private float yaw;
        private float zoom;
        private float elapsed;
        private bool paused;
        private bool comparing;

        private void OnEnable()
        {
            if (!model || !smoothBody || !haloMaterial || !idle || !walk || !portraitCamera || !paper ||
                bodyMaterials == null || bodyMaterials.Length != smoothBody.subMeshCount ||
                System.Array.Exists(bodyMaterials, material => !material))
            {
                Debug.LogError("Ink Portrait 缺少模型、材质、动画或场景引用。", this);
                return;
            }

            // 编辑态也用临时副本，避免采样动画时把骨骼姿态写回场景或模型。
            portrait = Instantiate(model, transform, false);
            portrait.hideFlags = HideFlags.HideAndDontSave;
            portrait.name = "CH0221 - Ink";
            var body = portrait.transform.Find("CH0221_Body")?.GetComponent<SkinnedMeshRenderer>();
            var halo = portrait.transform.Find("HaloRoot/CH0221_Halo")?.GetComponent<MeshRenderer>();
            if (!body || !halo)
            {
                Debug.LogError("Ink Portrait 找不到 CH0221 的身体或光环。", this);
                ReleaseModel(portrait);
                portrait = null;
                return;
            }

            foreach (var part in portrait.GetComponentsInChildren<Renderer>(true))
                part.enabled = part == body || part == halo;

            body.sharedMesh = smoothBody;
            body.sharedMaterials = bodyMaterials;
            body.updateWhenOffscreen = true;
            halo.sharedMaterial = haloMaterial;
            halo.transform.parent.localPosition = new Vector3(0f, 1.105f, -0.106f);

            useGUILayout = false;
            cameraStart = portraitCamera.transform.localPosition;
            fullSize = portraitCamera.orthographicSize;
            properties = new MaterialPropertyBlock();
            comparing = false;
            ResetPortrait();
            SamplePose();
            if (Application.IsPlaying(gameObject))
                FrameCamera();
        }

        private void ResetPortrait()
        {
            motion = idle;
            elapsed = StartTime;
            SetAngle(startAngle);
            paused = false;
            zoom = 0f;
        }

        private void Update()
        {
            if (!portrait || !Application.IsPlaying(gameObject))
                return;

            if (Input.GetKeyDown(KeyCode.Space))
                paused = !paused;
            bool switchMotion = Input.GetKeyDown(KeyCode.W);
            bool switchView = Input.GetKeyDown(KeyCode.C);
            if (switchMotion)
            {
                motion = motion == idle ? walk : idle;
                elapsed = 0f;
            }
            if (switchView)
                SetComparison(!comparing);
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetPortrait();
                SetComparison(false);
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow))
                SetAngle(yaw + 15f);
            if (Input.GetKeyDown(KeyCode.RightArrow))
                SetAngle(yaw - 15f);

            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0f || !Mathf.Approximately(aspect, portraitCamera.aspect))
            {
                zoom = Mathf.Clamp01(zoom + scroll * 0.12f);
                FrameCamera();
            }

            if (!paused)
                elapsed = Mathf.Repeat(elapsed + Time.deltaTime, motion.length);
            if (!paused || switchMotion || switchView)
                SamplePose();
        }

        private void OnGUI()
        {
            // 逐个处理拖动事件，按下和抬起落在同一帧时也能保留位移。
            var current = Event.current;
            if (current.type != EventType.MouseDrag || current.button != 0 ||
                !portrait || !Application.IsPlaying(gameObject))
                return;
            SetAngle(yaw - current.delta.x * 320f / Mathf.Max(Screen.width, 1));
        }

        private void SetAngle(float degrees)
        {
            yaw = Mathf.Repeat(degrees, 360f);
            portrait.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (comparing)
                reference.transform.localRotation = portrait.transform.localRotation;
        }

        private void SetComparison(bool show)
        {
            if (show && !reference)
            {
                reference = Instantiate(portrait, transform, false);
                reference.hideFlags = HideFlags.HideAndDontSave;
                reference.name = "CH0221 - Smooth";
                properties.Clear();
                properties.SetFloat("_Smooth", 1f);
                foreach (var part in reference.GetComponentsInChildren<Renderer>())
                    part.SetPropertyBlock(properties);
            }

            // 相机朝世界 -Z，屏幕左侧对应世界 +X。
            comparing = show;
            float offset = show ? ComparisonOffset : 0f;
            if (reference)
            {
                reference.SetActive(show);
                reference.transform.localPosition = Vector3.right * offset;
                reference.transform.localRotation = portrait.transform.localRotation;
            }
            portrait.transform.localPosition = Vector3.left * offset;
            properties.Clear();
            properties.SetFloat("_Separation", offset);
            paper.SetPropertyBlock(properties);
            FrameCamera();
        }

        private void FrameCamera()
        {
            aspect = portraitCamera.aspect;
            float minSize = (comparing ? ComparisonOffset + 0.32f : 0.32f) / aspect;
            float size = Mathf.Max(minSize, Mathf.Lerp(fullSize, 0.285f, zoom));
            float closeUp = Mathf.InverseLerp(fullSize, 0.285f, size);
            portraitCamera.orthographicSize = size;
            portraitCamera.transform.localPosition = cameraStart + Vector3.up * (0.19f * closeUp);
        }

        private void SamplePose()
        {
            motion.SampleAnimation(portrait, elapsed);
            if (comparing)
                motion.SampleAnimation(reference, elapsed);
        }

        private void OnDisable()
        {
            if (paper && comparing)
                paper.SetPropertyBlock(null);
            if (portraitCamera && portrait && Application.IsPlaying(gameObject))
            {
                portraitCamera.orthographicSize = fullSize;
                portraitCamera.transform.localPosition = cameraStart;
            }
            ReleaseModel(reference);
            ReleaseModel(portrait);
            reference = null;
            portrait = null;
        }

        private static void ReleaseModel(GameObject instance)
        {
            if (!instance)
                return;
            if (Application.IsPlaying(instance))
                Destroy(instance);
            else
                DestroyImmediate(instance);
        }
    }
}
