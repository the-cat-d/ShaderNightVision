using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderNightVision.MonoBehaviour
{
   public class CameraHook : UnityEngine.MonoBehaviour
    {
        private Camera BaseCamera;
  
        
        private RenderTexture FinalRenderTexture;
        private RenderTexture HUDTexture;

        private RenderTexture emptyTexture;
        
        private CommandBuffer BlitCmd;
        
        private static readonly int _globalTexture = Shader.PropertyToID( "_CustomBGTex");
        private static readonly int _HUDTex = Shader.PropertyToID( "_HUDTex");

        // TODO: Possibly replace this with RenderPipeline.SubmitRenderRequest()?

        void Awake()
        {
            BaseCamera = GetComponent<Camera>();
            if (!BaseCamera) return;
            
            emptyTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            emptyTexture.filterMode = FilterMode.Bilinear;
            emptyTexture.wrapMode = TextureWrapMode.Clamp;
            emptyTexture.Create();

            
            FinalRenderTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            FinalRenderTexture.filterMode = FilterMode.Bilinear;
            FinalRenderTexture.wrapMode = TextureWrapMode.Clamp;
            FinalRenderTexture.Create();

               
            HUDTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            HUDTexture.filterMode = FilterMode.Bilinear;
            HUDTexture.wrapMode = TextureWrapMode.Clamp;
            HUDTexture.Create();
            
            BlitCmd = new CommandBuffer { name = "ShaderNV_GrabPass" };
            Shader.SetGlobalTexture(_globalTexture, FinalRenderTexture);
            Shader.SetGlobalTexture(_HUDTex, HUDTexture);

            
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }


        
        void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            BlitCmd.Clear();
 
            
         
            RenderTargetIdentifier activeBuffer = BuiltinRenderTextureType.CurrentActive;

            if (CameraStateManager.cameraMode == CameraMode.cockpit)
            {
                if (camera.name == "HUDOverlayCamera")
                {
                    BlitCmd.Blit(activeBuffer, HUDTexture);
                
                    BlitCmd.SetGlobalTexture(_HUDTex, HUDTexture);
                
                }
                else if  (camera.name == "cockpitRenderer")
                {
                    BlitCmd.Blit(activeBuffer, FinalRenderTexture);
                    BlitCmd.SetGlobalTexture(_globalTexture, FinalRenderTexture);
                }
            }
            else if (camera == BaseCamera)
            {
                
                              
                BlitCmd.SetGlobalTexture(_HUDTex, emptyTexture);
                
                BlitCmd.Blit(activeBuffer, FinalRenderTexture);
                BlitCmd.SetGlobalTexture(_globalTexture, FinalRenderTexture);
            }
            
            
            

            
            context.ExecuteCommandBuffer(BlitCmd);
            context.Submit();
        }

        void OnDestroy()
        {
            
            Plugin.logger.LogDebug("Camera hook destroyed");
            
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

            BlitCmd?.Release();
            if (FinalRenderTexture != null)
            {
                FinalRenderTexture.Release();
                Destroy(FinalRenderTexture);
            }
        }
    }

}
