using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;



namespace ShaderNightVision.MonoBehaviour
{
    class ColorGrabPass : ScriptableRenderPass
    {
        
        public RTHandle targetTexture;


        public ColorGrabPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = false;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            
            if (resourceData == null || resourceData.isActiveTargetBackBuffer) return;

            renderGraph.AddBlitPass(
                resourceData.activeColorTexture,
                renderGraph.ImportTexture(targetTexture),
                Vector2.one,Vector2.zero, passName: "NV ColorGrabPass"
                );

        }

    }
    
   public class CameraHook : UnityEngine.MonoBehaviour
    {
        private Camera BaseCamera;
        
        private RenderTexture WorldTexture;
        private RenderTexture HUDTexture;

        private RTHandle WorldHandle;
        private RTHandle HUDHandle;
        

        private ColorGrabPass WorldPass;
        private ColorGrabPass HUDPass;
        
        private static readonly int _globalTexture = Shader.PropertyToID( "_CustomBGTex");
        private static readonly int _HUDTex = Shader.PropertyToID( "_HUDTex");


        void Awake()
        {
            BaseCamera = GetComponent<Camera>();
            if (!BaseCamera) return;
            
            // Creating Textures
            
            // World Texture (cockpitRenderer)
            
            WorldTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            WorldTexture.filterMode = FilterMode.Bilinear;
            WorldTexture.wrapMode = TextureWrapMode.Clamp;
            WorldTexture.Create();

            // HUD Texture (HUDOverlayCamera)   
            
            HUDTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            HUDTexture.filterMode = FilterMode.Bilinear;
            HUDTexture.wrapMode = TextureWrapMode.Clamp;
            HUDTexture.Create();

            
            // Allocating Handles

            WorldHandle = RTHandles.Alloc(WorldTexture);
            HUDHandle = RTHandles.Alloc(HUDTexture);
            
            // Initializing ScriptableRenderPasses
            
            WorldPass = new ColorGrabPass() {targetTexture = WorldHandle};
            HUDPass = new ColorGrabPass() {targetTexture = HUDHandle};
            
            // Initializing Global Textures
            
            Shader.SetGlobalTexture(_globalTexture, WorldTexture);
            Shader.SetGlobalTexture(_HUDTex, HUDTexture);

 
            // Subscribing to camera render function
            
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }



        void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            ColorGrabPass currentPass = null;
            
            bool isInCockpit = CameraStateManager.cameraMode == CameraMode.cockpit;

            if (isInCockpit && camera.name.Equals("HUDOverlayCamera")) currentPass = HUDPass;
            else if (isInCockpit && camera.name.Equals("cockpitRenderer")) currentPass = WorldPass;
            else if (!isInCockpit && camera == BaseCamera) currentPass = WorldPass;


            if (currentPass == null) return;

            Shader.SetGlobalTexture(_HUDTex, isInCockpit ? HUDTexture : Texture2D.blackTexture);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(currentPass);
        }
        
       
        void OnDestroy()
        {
            
            Plugin.logger.LogDebug("Camera hook destroyed");
            
            RenderPipelineManager.endCameraRendering -= OnBeginCameraRendering;

           
        }
    }

}
