#if UNITY_EDITOR

#if UNITY_6000_7_OR_NEWER
#pragma warning disable UAL0010
#pragma warning disable UAL0013
#endif

#if UNITY_7000_0_OR_NEWER
#if URP7
#define UPR7MODE
#elif HDRP7
#define HDRP7MODE
#endif
#endif

using UnityEditor;
using UnityEngine;

#if UPR7MODE
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

[InitializeOnLoad]
public class ftSceneViewShader
{
    static bool on;
    static BakeryDebugPass pass;
    internal static Shader shader;

    public static void ReplaceSceneViewShader(SceneView sceneView, Shader s)
    {
        shader = s;
        on = s != null;
    }

    static ftSceneViewShader()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    static void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (!on) return;
        if (shader == null) return;
        if (cam.cameraType != CameraType.SceneView) return;
        var urpData = cam.GetUniversalAdditionalCameraData();
        if (urpData == null)
        {
            Debug.LogError("GetUniversalAdditionalCameraData() == null");
            return;
        }
        var renderer = urpData.scriptableRenderer;
        if (renderer == null)
        {
            Debug.LogError("scriptableRenderer == null");
            return;
        }
        if (pass == null) pass = new BakeryDebugPass();
        renderer.EnqueuePass(pass);
    }

    // Based on https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/universal-render-pipeline/customizing-urp/render-graph/draw-objects-in-a-pass
    class BakeryDebugPass : ScriptableRenderPass
    {
        class PassData
        {
            // Create a field to store the list of objects to draw
            public RendererListHandle rendererListHandle;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameContext)
        {
            PassData passData;
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Draw Scene View with replaced shader", out passData))
            {
                // Get the data needed to create the list of objects to draw
                var renderingData = frameContext.Get<UniversalRenderingData>();
                var cameraData = frameContext.Get<UniversalCameraData>();
                var lightData = frameContext.Get<UniversalLightData>();
                var sortFlags = cameraData.defaultOpaqueSortFlags;
                var renderQueueRange = RenderQueueRange.opaque;
                var filterSettings = new FilteringSettings(renderQueueRange, ~0);

                // Redraw only objects that have their LightMode tag set to UniversalForward 
                ShaderTagId shadersToOverride = new ShaderTagId("UniversalForward");

                // Create drawing settings
                DrawingSettings drawSettings = RenderingUtils.CreateDrawingSettings(shadersToOverride, renderingData, cameraData, lightData, sortFlags);
                drawSettings.overrideShader = ftSceneViewShader.shader;

                // Create the list of objects to draw
                var rendererListParameters = new RendererListParams(renderingData.cullResults, drawSettings, filterSettings);

                // Convert the list to a list handle that the render graph system can use
                passData.rendererListHandle = renderGraph.CreateRendererList(rendererListParameters);
                
                // Set the render target as the color and depth textures of the active camera texture
                var resourceData = frameContext.Get<UniversalResourceData>();
                builder.UseRendererList(passData.rendererListHandle);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Write);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => ExecutePass(data, context));
            }
        }

        static void ExecutePass(PassData data, RasterGraphContext context)
        {
            context.cmd.ClearRenderTarget(true, true, Color.black);
            context.cmd.DrawRendererList(data.rendererListHandle);
        }
    }
}

#elif HDRP7
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[InitializeOnLoad]
public class ftSceneViewShader
{
    static bool on;
    internal static Shader shader;
    static BakeryDebugPass pass;

    class BakeryDebugPass : DrawRenderersCustomPass
    {
        protected override void Execute(CustomPassContext ctx)
        {
            if (ctx.hdCamera.camera.cameraType != CameraType.SceneView) return;
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ctx.cameraDepthBuffer, ClearFlag.All, Color.black);
            base.Execute(ctx);
        }
    }

    public static void ReplaceSceneViewShader(SceneView sceneView, Shader s)
    {
        bool wasOn = on;
        shader = s;
        on = s != null;

        if (on)
        {
            if (pass == null)
            {
                pass = new BakeryDebugPass();
                pass.renderQueueType = CustomPass.RenderQueueType.All;
                pass.layerMask = ~0;
                pass.overrideMode = DrawRenderersCustomPass.OverrideMaterialMode.Shader;
            }

            pass.overrideShader = shader;
            if (!wasOn) CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.AfterPostProcess, pass);
        }
        else
        {
            if (pass != null && wasOn)
            {
                CustomPassVolume.UnregisterGlobalCustomPass(CustomPassInjectionPoint.AfterPostProcess, pass);
            }
        }
    }
}

#else

public class ftSceneViewShader
{
    public static void ReplaceSceneViewShader(SceneView sceneView, Shader s)
    {
        sceneView.SetSceneViewShaderReplace(s, null);
    }
}

#endif

#endif