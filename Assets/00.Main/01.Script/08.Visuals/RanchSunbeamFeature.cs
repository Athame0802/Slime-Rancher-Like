using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SlimeRancher
{
    public sealed class RanchSunbeamFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader sunbeamShader;
        [SerializeField] Texture2D cloudMap;
        [SerializeField, Range(6, 24)] int samples = 16;
        [SerializeField, Range(2, 4)] int downsample = 2;
        Material material;
        SunbeamPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            pass = null;
            if (sunbeamShader == null || cloudMap == null) return;
            material = CoreUtils.CreateEngineMaterial(sunbeamShader);
            material.SetTexture("_CloudMap", cloudMap);
            pass = new SunbeamPass(material, samples, downsample);
            pass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData;
            if (pass == null || !camera.postProcessEnabled || camera.renderType == CameraRenderType.Overlay ||
                (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView)) return;
            if (VolumeManager.instance.stack.GetComponent<RanchSunbeams>()?.IsActive() == true)
                renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class SunbeamPass : ScriptableRenderPass
        {
            static readonly int BeamParams = Shader.PropertyToID("_BeamParams");
            static readonly int ScaleBias = Shader.PropertyToID("_BlitScaleBias");
            static readonly Vector4 FullViewport = new Vector4(1f, 1f, 0f, 0f);
            readonly Material material;
            readonly int samples, downsample;

            internal SunbeamPass(Material material, int samples, int downsample)
            {
                this.material = material;
                this.samples = samples;
                this.downsample = downsample;
            }

            sealed class TraceData { internal Material material; internal Vector4 parameters; }
            sealed class CompositeData { internal Material material; internal TextureHandle light; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var lights = frameData.Get<UniversalLightData>();
                if (lights.mainLightIndex < 0 || !resources.cameraDepthTexture.IsValid()) return;

                var settings = VolumeManager.instance.stack.GetComponent<RanchSunbeams>();
                var desc = frameData.Get<UniversalCameraData>().cameraTargetDescriptor;
                desc.width = Mathf.Max(1, (desc.width + downsample - 1) / downsample);
                desc.height = Mathf.Max(1, (desc.height + downsample - 1) / downsample);
                desc.msaaSamples = 1;
                desc.bindMS = false;
                desc.depthStencilFormat = GraphicsFormat.None;
                desc.graphicsFormat = SystemInfo.IsFormatSupported(GraphicsFormat.R16G16_SFloat, GraphicsFormatUsage.Render)
                    ? GraphicsFormat.R16G16_SFloat : GraphicsFormat.R8G8B8A8_UNorm;
                var scatteredLight = UniversalRenderer.CreateRenderGraphTexture(graph, desc, "Ranch scattered sunlight", false);

                using (var builder = graph.AddRasterRenderPass<TraceData>("Ranch sunlight through clouds", out var data))
                {
                    data.material = material;
                    data.parameters = new Vector4(settings.intensity.value, settings.distance.value, samples, 0f);
                    builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.SetRenderAttachment(scatteredLight, 0, AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (TraceData data, RasterGraphContext context) =>
                    {
                        var properties = context.renderGraphPool.GetTempMaterialPropertyBlock();
                        properties.SetVector(BeamParams, data.parameters);
                        properties.SetVector(ScaleBias, FullViewport);
                        context.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1, properties);
                    });
                }

                using (var builder = graph.AddRasterRenderPass<CompositeData>("Ranch sunlight composite", out var data))
                {
                    data.material = material;
                    data.light = scatteredLight;
                    builder.UseTexture(scatteredLight);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (CompositeData data, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, data.light, FullViewport, data.material, 1));
                }
            }
        }
    }
}
