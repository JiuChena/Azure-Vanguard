using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class HairFaceRenderFeature : ScriptableRendererFeature
{
    [SerializeField, HideInInspector] private Shader compositeShader;

    private static readonly int PassId = Shader.PropertyToID("_HairFacePass");
    private SuppressDefaultPass suppressDefaultPass;
    private HairFacePass hairFacePass;
    private Material compositeMaterial;

    public override void Create()
    {
        ReleaseResources();
        if (compositeShader != null && compositeShader.isSupported)
            compositeMaterial = CoreUtils.CreateEngineMaterial(compositeShader);

        suppressDefaultPass = new SuppressDefaultPass { renderPassEvent = (RenderPassEvent)((int)RenderPassEvent.BeforeRenderingOpaques - 1) };
        hairFacePass = new HairFacePass(compositeMaterial) { renderPassEvent = (RenderPassEvent)((int)RenderPassEvent.AfterRenderingOpaques - 1) };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(suppressDefaultPass);
        renderer.EnqueuePass(hairFacePass);
    }

    public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
    {
        hairFacePass.SetTargets(renderer.cameraColorTargetHandle, renderer.cameraDepthTargetHandle);
    }

    protected override void Dispose(bool disposing)
    {
        ReleaseResources();
    }

    private void ReleaseResources()
    {
        hairFacePass?.Release();
        CoreUtils.Destroy(compositeMaterial);
        compositeMaterial = null;
    }

    private sealed class SuppressDefaultPass : ScriptableRenderPass
    {
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer command = CommandBufferPool.Get("Defer hair and face");
            command.SetGlobalFloat(PassId, -1);
            context.ExecuteCommandBuffer(command);
            CommandBufferPool.Release(command);
        }
    }

    private sealed class HairFacePass : ScriptableRenderPass
    {
        private static readonly int OverlayId = Shader.PropertyToID("_HairFaceOverlay");
        private static readonly ShaderTagId ForwardTag = new ShaderTagId("UniversalForward");
        private readonly Material composite;
        private FilteringSettings hair = new FilteringSettings(new RenderQueueRange { lowerBound = 2400, upperBound = 2400 });
        private FilteringSettings face = new FilteringSettings(new RenderQueueRange { lowerBound = 2490, upperBound = 2490 });
        private RTHandle cameraColor;
        private RTHandle cameraDepth;
        private RTHandle overlayColor;
        private RTHandle overlayDepth;

        public HairFacePass(Material composite)
        {
            this.composite = composite;
        }

        public void SetTargets(RTHandle color, RTHandle depth)
        {
            cameraColor = color;
            cameraDepth = depth;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer command = CommandBufferPool.Get("Draw hair and face");
            DrawingSettings drawing = CreateDrawingSettings(ForwardTag, ref renderingData, renderingData.cameraData.defaultOpaqueSortFlags);
            bool blendHair = renderingData.cameraData.isDefaultViewport && PrepareOverlay();
            command.SetGlobalFloat(PassId, 0);

            if (blendHair)
            {
                command.SetRenderTarget(overlayColor.nameID);
                command.CopyTexture(cameraDepth.nameID, overlayDepth.nameID);
                BindCamera(command);
                CoreUtils.DrawFullScreen(command, composite, shaderPassId: 0);
            }

            context.ExecuteCommandBuffer(command);
            command.Clear();
            context.DrawRenderers(renderingData.cullResults, ref drawing, ref hair);
            context.DrawRenderers(renderingData.cullResults, ref drawing, ref face);

            if (!blendHair)
            {
                CommandBufferPool.Release(command);
                return;
            }

            RenderBufferStoreAction overlayStore = overlayColor.rt.antiAliasing > 1 ? RenderBufferStoreAction.Resolve : RenderBufferStoreAction.Store;
            CoreUtils.SetRenderTarget(command, overlayColor, RenderBufferLoadAction.DontCare, overlayStore,
                overlayDepth, RenderBufferLoadAction.Load, RenderBufferStoreAction.DontCare, ClearFlag.Color, Color.clear);
            command.SetGlobalFloat(PassId, 1);
            context.ExecuteCommandBuffer(command);
            command.Clear();

            RenderStateBlock state = new RenderStateBlock(RenderStateMask.Stencil | RenderStateMask.Depth | RenderStateMask.Blend)
            {
                stencilState = StencilState.defaultValue,
                depthState = new DepthState(true, CompareFunction.LessEqual),
                blendState = BlendState.defaultValue
            };
            context.DrawRenderers(renderingData.cullResults, ref drawing, ref face, ref state);

            BindCamera(command);
            command.SetGlobalFloat(PassId, 0);
            command.SetGlobalTexture(OverlayId, overlayColor.nameID);
            CoreUtils.DrawFullScreen(command, composite, shaderPassId: 1);
            context.ExecuteCommandBuffer(command);
            CommandBufferPool.Release(command);
        }

        private bool PrepareOverlay()
        {
            RenderTexture color = cameraColor?.rt;
            RenderTexture depth = cameraDepth?.rt;
            if (composite == null || color == null || depth == null || depth.graphicsFormat != GraphicsFormat.None ||
                color.width != depth.width || color.height != depth.height || color.antiAliasing != depth.antiAliasing ||
                color.dimension != TextureDimension.Tex2D || depth.dimension != TextureDimension.Tex2D ||
                depth.memorylessMode != RenderTextureMemoryless.None ||
                (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) == 0)
                return false;

            RenderTextureDescriptor depthDescriptor = depth.descriptor;
            if (depthDescriptor.depthStencilFormat != GraphicsFormat.D24_UNorm_S8_UInt &&
                depthDescriptor.depthStencilFormat != GraphicsFormat.D32_SFloat_S8_UInt)
                return false;

            RenderTextureDescriptor colorDescriptor = depthDescriptor;
            colorDescriptor.depthStencilFormat = GraphicsFormat.None;
            colorDescriptor.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
            colorDescriptor.bindMS = false;
            if (!SystemInfo.IsFormatSupported(colorDescriptor.graphicsFormat, FormatUsage.Blend) ||
                SystemInfo.GetRenderTextureSupportedMSAASampleCount(colorDescriptor) != depthDescriptor.msaaSamples)
                return false;

            RenderingUtils.ReAllocateIfNeeded(ref overlayDepth, depthDescriptor, FilterMode.Point, TextureWrapMode.Clamp, name: "_HairFaceOverlayDepth");
            RenderingUtils.ReAllocateIfNeeded(ref overlayColor, colorDescriptor, FilterMode.Point, TextureWrapMode.Clamp, name: "_HairFaceOverlay");
            return overlayDepth.rt.depthStencilFormat == depth.depthStencilFormat && overlayDepth.rt.antiAliasing == depth.antiAliasing &&
                overlayColor.rt.antiAliasing == depth.antiAliasing;
        }

        private void BindCamera(CommandBuffer command)
        {
            RenderBufferStoreAction colorStore = cameraColor.rt.antiAliasing > 1 && !cameraColor.rt.bindTextureMS
                ? RenderBufferStoreAction.StoreAndResolve : RenderBufferStoreAction.Store;
            CoreUtils.SetRenderTarget(command, cameraColor, RenderBufferLoadAction.Load, colorStore,
                cameraDepth, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store, ClearFlag.None, Color.clear);
        }

        public override void OnCameraCleanup(CommandBuffer command)
        {
            cameraColor = null;
            cameraDepth = null;
        }

        public void Release()
        {
            overlayColor?.Release();
            overlayDepth?.Release();
        }
    }
}
