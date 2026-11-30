using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SlimeRancher
{
    public sealed class WorkSelectionFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader outlineShader;
        SelectionPass pass;
        Material material;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            pass = null;
            if (outlineShader == null) return;
            material = CoreUtils.CreateEngineMaterial(outlineShader);
            pass = new SelectionPass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            GameManager game = GameManager.Instance;
            if (pass == null || game == null || !game.IsWorkMode || game.SelectedSlime == null ||
                renderingData.cameraData.cameraType != CameraType.Game ||
                renderingData.cameraData.renderType == CameraRenderType.Overlay) return;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class SelectionPass : ScriptableRenderPass
        {
            readonly Material material;

            internal SelectionPass(Material effect) => material = effect;

            sealed class MaskData
            {
                internal readonly List<Renderer> Slime = new(), Building = new(), Destination = new();
                internal readonly List<Material> Slots = new();
                internal Material Material;
            }

            sealed class CompositeData
            {
                internal TextureHandle Mask;
                internal Material Material;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var game = GameManager.Instance;
                var selected = game != null ? game.SelectedSlime : null;
                if (selected == null) return;
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid()) return;
                var maskInfo = graph.GetTextureDesc(resources.activeColorTexture);
                maskInfo.name = "Visible work selection";
                maskInfo.colorFormat = GraphicsFormat.R8G8B8A8_UNorm;
                maskInfo.depthBufferBits = DepthBits.None;
                maskInfo.msaaSamples = MSAASamples.None;
                maskInfo.bindTextureMS = false;
                maskInfo.clearBuffer = true;
                maskInfo.clearColor = Color.clear;
                var mask = graph.CreateTexture(maskInfo);

                using (var builder = graph.AddRasterRenderPass<MaskData>("Work selection mask", out var data))
                {
                    selected.GetComponentsInChildren(false, data.Slime);
                    var building = selected.IsCarrying ? selected.CargoSource : selected.Station;
                    data.Building.Clear();
                    data.Destination.Clear();
                    if (building != null) building.GetComponentsInChildren(false, data.Building);
                    if (selected.IsCarrying) selected.CargoDestination.GetComponentsInChildren(false, data.Destination);
                    data.Material = material;
                    builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                    builder.SetRenderAttachment(mask, 0);
                    builder.SetRenderFunc(static (MaskData value, RasterGraphContext context) =>
                    {
                        DrawMask(context.cmd, value.Building, value, false);
                        DrawMask(context.cmd, value.Destination, value, false);
                        DrawMask(context.cmd, value.Slime, value, true);
                    });
                }

                using (var builder = graph.AddRasterRenderPass<CompositeData>("Work selection outline", out var data))
                {
                    data.Mask = mask;
                    data.Material = material;
                    builder.UseTexture(mask, AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (CompositeData value, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, value.Mask, new Vector4(1f, 1f, 0f, 0f), value.Material, 2));
                }
            }

            static void DrawMask(RasterCommandBuffer commands, List<Renderer> renderers, MaskData mask, bool slime)
            {
                foreach (var renderer in renderers)
                {
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                        renderer is ParticleSystemRenderer || renderer is LineRenderer ||
                        renderer.name is "Work particle" or "Spinning laundry" or "Washer water") continue;
                    renderer.GetSharedMaterials(mask.Slots);
                    for (int i = 0; i < mask.Slots.Count; i++)
                    {
                        var original = mask.Slots[i];
                        int deformationPass = slime && original != null ? original.FindPass("WorkSelectionMask") : -1;
                        if (deformationPass >= 0) commands.DrawRenderer(renderer, original, i, deformationPass);
                        else commands.DrawRenderer(renderer, mask.Material, i, slime ? 0 : 1);
                    }
                }
            }
        }
    }
}
