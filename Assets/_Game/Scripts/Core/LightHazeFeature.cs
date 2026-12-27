using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>Zeichnet den Lichtnebel vor allem Durchsichtigen. Eingetragen im Renderer (GraphicsBuilder).</summary>
    public sealed class LightHazeFeature : ScriptableRendererFeature
    {
        public Shader shader;

        Material material;
        Pass pass;

        public override void Create()
        {
            if (shader != null && material == null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new Pass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var type = renderingData.cameraData.cameraType;
            var haze = VolumeManager.instance.stack.GetComponent<LightHaze>();
            if (material == null || haze == null || haze.density.value <= 0f || haze.steps.value == 0) return;
            if (type == CameraType.Reflection || type == CameraType.Preview || renderingData.cameraData.camera.orthographic) return;
            material.SetVector(Pass.Haze, new Vector4(haze.density.value, haze.reach.value, haze.forward.value, haze.steps.value));
            pass.material = material;
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class Pass : ScriptableRenderPass
        {
            public static readonly int Haze = Shader.PropertyToID("_Nebel");
            public Material material;

            sealed class Data
            {
                public Material material;
                public TextureHandle source;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid()) return;
                var size = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
                var half = graph.CreateTexture(new TextureDesc(Mathf.Max(1, size.width / 2), Mathf.Max(1, size.height / 2))
                {
                    name = "Lichtnebel", colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                });

                using (var builder = graph.AddRasterRenderPass<Data>("Lichtnebel sammeln", out var data))
                {
                    data.material = material;
                    builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    if (resources.additionalShadowsTexture.IsValid()) builder.UseTexture(resources.additionalShadowsTexture);
                    builder.SetRenderAttachment(half, 0);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, new Vector4(1f, 1f, 0f, 0f), d.material, 0));
                }
                using (var builder = graph.AddRasterRenderPass<Data>("Lichtnebel auflegen", out var data))
                {
                    data.material = material;
                    data.source = half;
                    builder.UseTexture(half);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, 1));
                }
            }
        }
    }
}
