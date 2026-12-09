using DG.Tweening;
using HarmonyLib;

namespace ArchEmperor;

public class MatchmakingUIPatch()
{
    [HarmonyPostfix]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInLooby))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInSession))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInCoopSession))]
	public static void MatchmakingUI_DisconnectInLooby(MatchmakingUI __instance)
	{
		__instance.CloseAll(); // Bug with JoinLobby's MoveNext patch.
	}
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.IS_MoveDesigner))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.HideInSessionForMatchStart))]
	public static void MatchmakingUI_HideInSession(MatchmakingUI __instance)
	{
		__instance.InSession_Gp.DOFade(0, 0.5f).WaitForCompletion();
	}
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.CloseInLobby))]
	public static void MatchmakingUI_CloseInLobby(MatchmakingUI __instance)
	{
		__instance.InLobby_Gp.DOFade(0, 0.5f).WaitForCompletion();
	}
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.ShowInSession))]
	public static void MatchmakingUI_ShowInSession(MatchmakingUI __instance)
	{
		__instance.mainMenu.MainMenuGp.enabled = true;
	}
}