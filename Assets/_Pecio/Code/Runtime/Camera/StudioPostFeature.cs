// Pecio — el pase de postproceso del estudio en el Universal Renderer (fx.js: Post.render). Después de lo
// transparente: si se pide, el filtro pictórico del estilo anime; luego tilt-shift horizontal, vertical y el pase final, y la imagen resultante pasa a ser el color de la
// cámara. Solo actúa en cámaras de juego que llevan StudioPost.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Pecio.Camera
{
    public sealed class StudioPostFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;

        Material material;
        StudioPass pass;
        DepthPass depth;

        public override void Create()
        {
            pass = new StudioPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            depth = new DepthPass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            if (!renderingData.cameraData.camera.TryGetComponent(out StudioPost post) || !post.isActiveAndEnabled) return;
            if (post.depthForWater) renderer.EnqueuePass(depth);
            if (material == null)
            {
                if (shader == null) shader = Shader.Find(StudioPost.ShaderName);
                if (shader == null) return;
                material = CoreUtils.CreateEngineMaterial(shader);
            }
            int height = renderingData.cameraData.cameraTargetDescriptor.height;
            post.Write(material, height);
            pass.Material = material;
            pass.Paint = post.PaintRadius(height) > 0;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        /// <summary>No dibuja nada: solo hace que URP tenga lista la textura de profundidad antes de lo transparente.</summary>
        sealed class DepthPass : ScriptableRenderPass
        {
            public DepthPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame) { }
        }

        sealed class StudioPass : ScriptableRenderPass
        {
            static readonly int ResId = Shader.PropertyToID("_PecioRes");
            public Material Material;
            public bool Paint;

            public StudioPass() { requiresIntermediateTexture = true; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer || Material == null) return;

                var src = res.activeColorTexture;
                var desc = graph.GetTextureDesc(src);
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                Material.SetVector(ResId, new Vector4(desc.width, desc.height, 0, 0));

                if (Paint)
                {
                    desc.name = "Pecio_Paint";
                    var painted = graph.CreateTexture(desc);
                    graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(src, painted, Material, 3), "Pecio filtro pictórico");
                    src = painted;
                }
                desc.name = "Pecio_TiltH";
                var h = graph.CreateTexture(desc);
                desc.name = "Pecio_TiltV";
                var v = graph.CreateTexture(desc);
                desc.name = "Pecio_Studio";
                var dst = graph.CreateTexture(desc);

                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(src, h, Material, 0), "Pecio tilt-shift H");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(h, v, Material, 1), "Pecio tilt-shift V");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(v, dst, Material, 2), "Pecio pase final");
                res.cameraColor = dst;
            }
        }
    }
}
