using BepInEx;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using SharpDX.Win32;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static System.Net.Mime.MediaTypeNames;
using Text = UnityEngine.UI.Text;

namespace silksong_plugin;


[BepInAutoPlugin(ID, "True Steelsoul", "1.0.0")]
public partial class True_Steelsoul : BaseUnityPlugin
{
    public const string ID = "io.github.lordloss90.true_steelsoul";
    static ManualLogSource logger;
    static float battleTimer;
    const float battleTime = 10;
    const int healthThreshold = 3;

    private void Awake()
    {
        // Put your initialization logic here
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        logger = Logger;
        Harmony.CreateAndPatchAll(typeof(True_Steelsoul), null);
    }


    [HarmonyPrefix]
    [HarmonyPatch(typeof(UIManager), "GoToReturnMenuPrompt")]
    private static bool GoToReturnMenuPrefix()
    {

        if (HeroController.instance.playerData.permadeathMode == PermadeathModes.On)
        {
            return isPauseOrQuitAllowed();
        }
        return true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameManager), "PauseGameToggle")]
    private static void PauseGamePostfix()
    {
        if (HeroController.instance.playerData.permadeathMode == PermadeathModes.On)
        {
            Text text = UIManager.instance.UICanvas.transform.Find("NewPauseMenuScreen/Container/Controls/ExitButton/Menu Button Text").GetComponent<Text>();
            if (isPauseOrQuitAllowed())
            {
                text.CrossFadeColor(new Color(1f, 1f, 1f, 1f), 0, true, true);
            }
            else
            {
                text.CrossFadeColor(new Color(0.4f, 0.4f, 0.4f, 1f), 0, true, true);
            }
        }

    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerData), "TakeHealth")]
    private static void TakeHealthPostfix ()
    {
        battleTimer = Time.time;
    }

    private static bool isPauseOrQuitAllowed()
    {
        bool allowed = true;

        if (Time.time <= battleTimer + battleTime)
            allowed = false;

        if (PlayerData.instance.health <= healthThreshold)
            allowed = false;

        return allowed;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameManager), "OnApplicationQuit")]
    private static bool ApplicationQuitPrefix()
    {

        if (HeroController.instance.playerData.permadeathMode == PermadeathModes.On)
        {
            if (!isPauseOrQuitAllowed())
                killCurrentSaveFile();
        }
        
        return true;
    }


    private static void killCurrentSaveFile()
    {
        HeroController.instance.playerData.permadeathMode = PermadeathModes.Dead;
        GameManager gm = GameManager.instance;
        logger.LogInfo("kill save file in slot "+gm.profileID+" on quitting");
        SaveGameData saveData = new SaveGameData(gm.playerData, gm.sceneData);
        saveData.playerData.UpdateDate();
        string result = SaveDataUtility.SerializeSaveData<SaveGameData>(saveData, null);
        Platform.Current.WriteSaveSlot(gm.profileID, gm.GetBytesForSaveJson(result), null);
    }

}
