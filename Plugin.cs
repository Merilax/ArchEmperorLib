using System.IO;
using ArchEmperor;
using ArchEmperorLib.UI;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ArchEmperorLib;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInProcess("BREAK ARTS III.exe")]

public class Plugin : BasePlugin
{
	internal static new ManualLogSource Log;
	public static ConfigEntry<ModSettingsManager.ToggleEnum> debugMode;
	public static CycleConfigEntry<ModSettingsManager.ToggleEnum> confDebugMode;

	public static UniverseLib.AssetBundle assets = null;

	public override void Load()
	{
		Log = Logger.CreateLogSource("ArchEmperorLib");

		debugMode = Config.Bind("Debug", "logVerbose", ModSettingsManager.ToggleEnum.off, "Log additional events for debugging purposes.");

		string bundlePath = Path.Combine(Paths.PluginPath, "ArchEmperorLib", "archemperor_ui");
		if (!File.Exists(bundlePath))
			Log.LogError($"AssetBundle could not be located found at: {bundlePath}. Aborting mod initializaton.");
		else
			try
			{
				assets = UniverseLib.AssetBundle.LoadFromFile(bundlePath);
			}
			catch (System.Exception ex)
			{
				Log.LogError(ex);
			}
		if (assets == null) Log.LogError("Failed to load assets! Please report this bug to the developer, along with any game logs. Aborting mod initializaton.");

		var harmony = Harmony.CreateAndPatchAll(typeof(OnlinePatch));
		harmony.PatchAll(typeof(RPCComms));
		harmony.PatchAll(typeof(MainMenuPatch));
		harmony.PatchAll(typeof(GeoramaPatch));
		harmony.PatchAll(typeof(MatchmakingUIPatch));

		IL2CPPChainloader.AddUnityComponent<ModManager>();

		ModRecord record = new()
		{
			Id = MyPluginInfo.PLUGIN_GUID,
			Name = MyPluginInfo.PLUGIN_NAME,
			Version = MyPluginInfo.PLUGIN_VERSION,
			Scope = RequirementScope.Everyone,
			Strictness = VersionStrictness.Exact
		};
		ModRegistry.Register(record);
	}
	public static void LogInfo(object data) => Log.LogInfo(data);
	public static void LogWarning(object data) => Log.LogWarning(data);
	public static void LogError(object data) => Log.LogError(data);
	public static void LogDebug(object data) { if (debugMode.Value == ModSettingsManager.ToggleEnum.on) Log.LogInfo(data); }
}