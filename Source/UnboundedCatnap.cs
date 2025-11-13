using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NineSolsAPI;
using UnityEngine;

namespace UnboundedCatnap;

[HarmonyPatch]
[BepInDependency(NineSolsAPICore.PluginGUID)]
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class UnboundedCatnap : BaseUnityPlugin {
    // https://docs.bepinex.dev/articles/dev_guide/plugin_tutorial/4_configuration.html
    private ConfigEntry<KeyboardShortcut> pauseAndResumeKeybind = null!;

    private Harmony harmony = null!;

    private void Awake() {
        Log.Init(Logger);
        RCGLifeCycle.DontDestroyForever(gameObject);

        // Load patches from any class annotated with @HarmonyPatch
        harmony = Harmony.CreateAndPatchAll(typeof(UnboundedCatnap).Assembly);

        pauseAndResumeKeybind = Config.Bind("",
            "Pause and Resume",
            new KeyboardShortcut(KeyCode.P, KeyCode.LeftControl),
            "The keybind to pause and resume the sit-and-smoke cutscene.");
        KeybindManager.Add(this, PauseOrResume, () => pauseAndResumeKeybind.Value);

        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    private static SimpleCutsceneManager? sitAndSmokeSCM = null!;

    private void PauseOrResume() {
        if (sitAndSmokeSCM == null) {
            Log.Info($"doing nothing because the sit-and-smoke cutscene is not currently playing");
            return;
        }

        var isPaused = AccessTools.FieldRefAccess<SimpleCutsceneManager, bool>("isPause").Invoke(sitAndSmokeSCM);
        if (isPaused) {
            Log.Info($"calling Resume() on the sit-and-smoke cutscene");
            sitAndSmokeSCM.Resume();
        } else {
            Log.Info($"calling Pause() on the sit-and-smoke cutscene");
            sitAndSmokeSCM.Pause();
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(SimpleCutsceneManager), "PlayAnimation")]
    private static void SimpleCutsceneManager_PlayAnimation_Postfix(SimpleCutsceneManager __instance) {
        if (__instance.name == "[CutScene] 吸菸區互動" && __instance.transform.parent.parent.parent.name == "吸菸區 FSM") {
            Log.Info("sit-and-smoke cutscene started");
            sitAndSmokeSCM = __instance;
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(SimpleCutsceneManager), "End")]
    private static void SimpleCutsceneManager_End(SimpleCutsceneManager __instance) {
        if (__instance.name == "[CutScene] 吸菸區互動" && __instance.transform.parent.parent.parent.name == "吸菸區 FSM") {
            Log.Info("sit-and-smoke cutscene ended");
            sitAndSmokeSCM = null;
        }
    }

    private void OnDestroy() {
        // Make sure to clean up resources here to support hot reloading

        harmony.UnpatchSelf();
    }
}