using HarmonyLib;
using System;

namespace ShaderNightVision
{
    public static class NVPatches
    {

        private static class NVGPatches
        {
            [HarmonyPatch(typeof(NightVision), "NightVis_OnSwitchCam")]
            class NVGCamSwitchPatch
            {
                [HarmonyPostfix]
                static void NVGCamSwitch()
                {
            
                    if (!NVGHandler.nvgGameObject)
                    {
                        NVGHandler.InitializeNVGObject(force: true);
                        return;
                    };
                    if (PlayerSettings.cameraAutoNVG && (NetworkSceneSingleton<LevelInfo>.i.timeOfDay < 5.6f || NetworkSceneSingleton<LevelInfo>.i.timeOfDay > 18.4f))
                    {
                        NVGHandler.nvEnabled = true;
                    }
                    
                    NVGHandler.nvgGameObject.SetActive(NVGHandler.nvEnabled);
                }
            }
            
            
            
            [HarmonyPatch(typeof(NightVision), "SetActive")]
            class NVGSetActivePatch
            {
                [HarmonyPrefix]
                public static bool NVGSetActive(bool active)
                {
                    if (!NVGHandler.nvgGameObject)
                    {
                        NVGHandler.InitializeNVGObject(force: true);
                        return false;
                    }
                    NVGHandler.nvEnabled = active;
                    Plugin.logger.LogDebug($"setting nv to {active}");
                    NVGHandler.nvgGameObject.SetActive(active);
                    return false;
                }
            }
            
            [HarmonyPatch(typeof(NightVision), "Toggle")]
            class NVGTogglePatch
            {
                [HarmonyPrefix]
                public static bool NVGToggle()
                {
                    if (!NVGHandler.nvgGameObject)
                    {
                        return false;
                    }
    
                    NightVision.i.SetActive(!NVGHandler.nvEnabled);
                    
                    return false;
                }
            }

            [HarmonyPatch(typeof(NightVision), "Update")]
            class NVGUpdatePatch
            {
                [HarmonyPrefix]
                public static bool NVGUpdate(NightVision __instance)
                {
                    if (GameManager.playerInput.GetButtonDown("Night Vis") && !__instance.BlockToggle())
                    {
                        NightVision.Toggle();
                    }
                    return false;
                }
            }
        }
        
        
        [HarmonyPatch(typeof(CombatHUD), "Awake")]
        class HUDPatch
        {
            [HarmonyPrefix]
            public static void NVGHUDInit(CombatHUD __instance)
            {

                try
                {
                    NVGHandler.InitializeCanvas(__instance);
                    
                }
                catch (Exception e)
                {
                    Plugin.logger.LogError(e.ToString());
                }
            }
        }
        
        [HarmonyPatch(typeof(Aircraft), "OnStartClient")]
        class AircraftInitPatch
        {
            [HarmonyPostfix]
            public static void BindProfile(Aircraft __instance)
            {
                
                if (__instance != SceneSingleton<CombatHUD>.i.aircraft || !PluginConfig.aircraftProfiles.Value) return;
                
                
                PluginConfig.BindAircraftProfile(__instance.definition.unitName);
                NVGHandler.InitializeNVGObject(force: true);
            }
        }
        
        [HarmonyPatch(typeof(CameraStateManager), "SwitchState")]
        class CameraStateSwitchPatch
        {
            [HarmonyPostfix]
            public static void OnCamStateSwitch(CameraStateManager __instance)
            {

                if (CameraStateManager.cameraMode == CameraMode.cockpit)
                {
                    NVGHandler.InitializeNVGObject();
                }
                else if (PluginConfig.fullscreenOnCamSwitch.Value)
                {
                    NVGHandler.InitializeNVGObject(NVTubeType.Fullscreen);
                }

            }
        }

    }
}
