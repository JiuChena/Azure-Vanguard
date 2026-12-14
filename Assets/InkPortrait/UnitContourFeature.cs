using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.Universal;

namespace AzureVanguard.InkPortrait
{
    // 三档 URP 共用同一份描边材质，单位由 Shader 的 LightMode 识别。
    [DisallowMultipleRendererFeature("Unit Screen Contours")]
    public sealed class UnitContourFeature : ScriptableRendererFeature
    {
        [SerializeField, Tooltip("共用的角色与敌人屏幕描边材质。")]
        private Material contour;

        private static readonly int WidthId = Shader.PropertyToID("_ContourWidth");
        private static readonly int ColorId = Shader.PropertyToID("_ContourColor");
        private ContourPass pass;

        public override void Create()
        {
            // 等眉眼、头发和不透明场景合成完成，再让透明特效与前景 UI 正常覆盖。
            pass = new ContourPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents - 1 };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            ref CameraData camera = ref renderingData.cameraData;
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) return;
            if (!contour || !contour.shader.isSupported || contour.passCount < 2 ||
                contour.GetFloat(WidthId) <= 0f || contour.GetColor(ColorId).a <= 0f)
                return;
            pass.Material = contour;
            renderer.EnqueuePass(pass);
        }

        private sealed class ContourPass : ScriptableRenderPass
        {
            private static readonly ShaderTagId MaskTag = new ShaderTagId("UnitContourMask");
            private static readonly int MaskId = Shader.PropertyToID("_UnitContourMask");
            private static readonly ProfilingSampler Profile = new ProfilingSampler("Unit screen contours");
            private readonly List<RendererList> rendererLists = new List<RendererList>(1);
            public Material Material;

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                ref CameraData camera = ref renderingData.cameraData;
                // 复用该相机本帧的剔除结果。角色、敌人和 UI 模型处于不同层，临时部署模型在透明队列。
                var list = context.CreateRendererList(new RendererListDesc(MaskTag, renderingData.cullResults, camera.camera)
                {
                    renderQueueRange = RenderQueueRange.all,
                    layerMask = camera.camera.cullingMask,
                    sortingCriteria = SortingCriteria.CommonTransparent
                });
                // URP 14 在准备列表前返回 Invalid。先准备再判空，让没有模型的相机跳过遮罩和全屏合成。
                rendererLists.Clear();
                rendererLists.Add(list);
                context.PrepareRendererListsAsync(rendererLists);
                if (context.QueryRendererListStatus(list) == RendererListStatus.kRendererListEmpty) return;

                var color = camera.renderer.cameraColorTargetHandle;
                var depth = camera.renderer.cameraDepthTargetHandle;
                var desc = camera.cameraTargetDescriptor;
                // 借用已绘制的深度附件，不能清除深度或眉眼的模板，也不要求相机生成深度贴图。
                desc.depthStencilFormat = GraphicsFormat.None;
                desc.graphicsFormat = GraphicsFormat.R16G16_SFloat;
                desc.bindMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                desc.memoryless = RenderTextureMemoryless.None;
                if (depth.rt) desc.msaaSamples = depth.rt.antiAliasing;
                if (!SupportsMask(desc))
                {
                    desc.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
                    if (!SupportsMask(desc)) return;
                }

                var cmd = CommandBufferPool.Get();
                try
                {
                    using (new ProfilingScope(cmd, Profile))
                    {
                        cmd.GetTemporaryRT(MaskId, desc, FilterMode.Bilinear);
                        var store = desc.msaaSamples > 1 ? RenderBufferStoreAction.Resolve : RenderBufferStoreAction.Store;
                        cmd.SetRenderTarget(new RenderTargetIdentifier(MaskId), RenderBufferLoadAction.DontCare, store,
                            depth.nameID, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
                        cmd.ClearRenderTarget(false, true, Color.clear);
                        cmd.DrawRendererList(list);

                        var colorStore = color.rt && color.rt.antiAliasing > 1 && !color.rt.bindTextureMS
                            ? RenderBufferStoreAction.StoreAndResolve : RenderBufferStoreAction.Store;
                        cmd.SetRenderTarget(color.nameID, RenderBufferLoadAction.Load, colorStore,
                            depth.nameID, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
                        // 叠加相机上的 Canvas 背景稍后绘制，需写入线条深度；场景和透明 RT 保持原有深度。
                        int index = camera.renderType == CameraRenderType.Overlay ? 1 : 0;
                        CoreUtils.DrawFullScreen(cmd, Material, shaderPassId: index);
                        cmd.ReleaseTemporaryRT(MaskId);
                    }
                    context.ExecuteCommandBuffer(cmd);
                }
                finally
                {
                    CommandBufferPool.Release(cmd);
                }
            }

            private static bool SupportsMask(RenderTextureDescriptor desc)
            {
                return SystemInfo.IsFormatSupported(desc.graphicsFormat, FormatUsage.Render) &&
                       SystemInfo.IsFormatSupported(desc.graphicsFormat, FormatUsage.Linear) &&
                       (desc.msaaSamples <= 1 || SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc) == desc.msaaSamples);
            }
        }
    }
}
