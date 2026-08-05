using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.UI;

namespace AIAircraftLimit
{
    [BepInPlugin("com.noms.aiaircraftlimit", "AI Aircraft Limit", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<int> sliderMax;
        internal static ConfigEntry<int> overrideLimit;

        private Harmony harmony;

        // Cached reflection
        private static FieldInfo aiLimitField;
        private static FieldInfo sliderField;

        private void Awake()
        {
            Log = Logger;

            sliderMax = Config.Bind("General", "SliderMax", 128,
                "Mission editor slider maximum value. Only affects the editor UI.");
            overrideLimit = Config.Bind("General", "OverrideLimit", 0,
                "If > 0, force ALL factions to this AI aircraft limit regardless of mission setting. 0 = use mission setting (default).");

            harmony = new Harmony("com.noms.aiaircraftlimit");

            ApplyPatches();

            Log.LogInfo($"AI Aircraft Limit v1.1.0 loaded — slider max: {sliderMax.Value}, override: {(overrideLimit.Value > 0 ? overrideLimit.Value.ToString() : "off")}");
        }

        private void ApplyPatches()
        {
            try
            {
                var asm = typeof(Unit).Assembly;
                var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

                // 1. Patch FactionHQ.DeployAIAircraft — optional override only if OverrideLimit > 0
                var fhqType = asm.GetType("FactionHQ");
                if (fhqType != null)
                {
                    aiLimitField = fhqType.GetField("AIAircraftLimit", flags);
                    Log.LogInfo($"FactionHQ.AIAircraftLimit field found: {aiLimitField != null}");

                    if (overrideLimit.Value > 0)
                    {
                        var deployMethod = fhqType.GetMethod("DeployAIAircraft", flags);
                        if (deployMethod != null)
                        {
                            harmony.Patch(deployMethod,
                                prefix: new HarmonyMethod(typeof(Plugin), nameof(DeployAIAircraft_Prefix)));
                            Log.LogInfo($"Patched FactionHQ.DeployAIAircraft (override={overrideLimit.Value})");
                        }
                    }
                    else
                    {
                        Log.LogInfo("OverrideLimit=0, no runtime patch (using mission editor value)");
                    }
                }
                else
                {
                    Log.LogError("FactionHQ type not found");
                }

                // 2. Patch mission editor slider max value
                var tabType = asm.GetType("NuclearOption.MissionEditorScripts.FactionSettingsTab");
                if (tabType != null)
                {
                    sliderField = tabType.GetField("AIAircraftLimitSlider", flags);
                    Log.LogInfo($"FactionSettingsTab.AIAircraftLimitSlider field found: {sliderField != null}");

                    // Patch OnEnable or Start to modify slider range
                    var onEnableMethod = tabType.GetMethod("OnEnable", flags);
                    var startMethod = tabType.GetMethod("Start", flags);
                    var targetMethod = onEnableMethod ?? startMethod;

                    if (targetMethod != null)
                    {
                        harmony.Patch(targetMethod,
                            postfix: new HarmonyMethod(typeof(Plugin), nameof(FactionSettingsTab_Postfix)));
                        Log.LogInfo($"Patched FactionSettingsTab.{targetMethod.Name} for slider max");
                    }
                    else
                    {
                        Log.LogWarning("FactionSettingsTab: no OnEnable or Start method found, trying all methods");
                        TryPatchSliderInit(tabType, flags);
                    }
                }
                else
                {
                    Log.LogInfo("FactionSettingsTab not found (ok if not in mission editor)");
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Patch failed: {e}");
            }
        }

        private void TryPatchSliderInit(Type tabType, BindingFlags flags)
        {
            // Try common Unity callback names
            string[] candidates = { "Awake", "Initialize", "Init", "Setup", "SetupUI", "LoadSettings" };
            foreach (var name in candidates)
            {
                var method = tabType.GetMethod(name, flags);
                if (method != null)
                {
                    harmony.Patch(method,
                        postfix: new HarmonyMethod(typeof(Plugin), nameof(FactionSettingsTab_Postfix)));
                    Log.LogInfo($"Patched FactionSettingsTab.{name} for slider max");
                    return;
                }
            }
            Log.LogWarning("Could not find any init method on FactionSettingsTab to patch slider");
        }

        /// <summary>
        /// Before each DeployAIAircraft call, force the limit to OverrideLimit value.
        /// Only active when OverrideLimit > 0 in config.
        /// </summary>
        static void DeployAIAircraft_Prefix(object __instance)
        {
            if (aiLimitField == null || overrideLimit.Value <= 0) return;
            try
            {
                aiLimitField.SetValue(__instance, overrideLimit.Value);
            }
            catch { }
        }

        /// <summary>
        /// After FactionSettingsTab initializes, increase the slider max value.
        /// </summary>
        static void FactionSettingsTab_Postfix(object __instance)
        {
            if (sliderField == null) return;
            try
            {
                var slider = sliderField.GetValue(__instance) as Slider;
                if (slider != null && slider.maxValue < sliderMax.Value)
                {
                    slider.maxValue = sliderMax.Value;
                    slider.wholeNumbers = true;
                    Log.LogInfo($"Mission editor slider max set to {sliderMax.Value}");
                }
            }
            catch (Exception e)
            {
                Log.LogWarning($"Slider patch failed: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }
    }
}
