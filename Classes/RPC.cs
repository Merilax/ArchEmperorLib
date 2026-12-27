using System;
using System.Collections.Generic;
using HarmonyLib;

namespace ArchEmperorLib;

public class RPCComms
{
	public struct RPCDefinition()
	{
		public string command;
		public Action<string> callable;
	}
	private static Dictionary<string, Dictionary<string, Action<string>>> callables = [];

	public static bool RPC_Register(string guid, RPCDefinition RPCDef)
	{
		if (guid.Length > 16) guid = guid[..16];

		string command = RPCDef.command;
		if (command.Length < 1 || command.Length > 16)
		{
			Plugin.Log.LogError($"Command '{command}' must be between 1 and 16 characters.");
			return false;
		}
		if (callables.ContainsKey(command))
		{
			Plugin.Log.LogError($"Command '{command}' was already registered by another mod.");
			return false;
		}

		if (!callables.ContainsKey(guid)) callables.Add(guid, []);

		callables[guid].Add(command, RPCDef.callable);
		Plugin.LogDebug($"Registered RPC command '{command}' (GUID: {guid})");
		return true;
	}

	public static void RPC_SendString(string guid, string command, string data)
	{
		if (guid.Length > 16) guid = guid[..16];

		Plugin.LogDebug($"Outbound RPC command. GUID: {guid}, command: {command}");
		Plugin.LogDebug(data);

		if (!callables.ContainsKey(guid))
		{
			Plugin.Log.LogWarning($"Plugin GUID '{guid}' was not registered.");
			return;
		}
		if (!callables[guid].ContainsKey(command))
		{
			Plugin.Log.LogWarning($"Command '{command}' for GUID '{guid}' was not registered.");
			return;
		}
		if (data.Length < 1)
		{
			Plugin.Log.LogWarning($"Data cannot be empty.");
			return;
		}

		if (NetworkManager.ins.networkBridge == null)
		{
			Plugin.Log.LogWarning("NetworkBridge does not exist; cannot communicate.");
			return;
		}
		NetworkManager.ins.networkBridge?.RPC_SendInformation(0, "@rchRPC" + guid, command, data);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(UI_InGame), nameof(UI_InGame.SetInfomationNetwork))]
	private static void RPC_ReceiveString(string targetName, string subjectName, string helperName, ref bool __runOriginal)
	{
		if (!targetName.StartsWith("@rchRPC")) return;
		__runOriginal = false;

		string guid = targetName[7..];

		Plugin.LogDebug($"Inbound RPC command. GUID: {guid}, command: {subjectName}");
		Plugin.LogDebug(helperName);

		if (callables.ContainsKey(guid))
			if (callables[guid].ContainsKey(subjectName))
				try
				{
					callables[guid][subjectName].Invoke(helperName);
				}
				catch (System.Exception ex)
				{
					Plugin.Log.LogError(ex);
				}
			else
				Plugin.Log.LogWarning($"Command '{subjectName}' for GUID '{guid}' was not registered.");
		else
			Plugin.Log.LogWarning($"Plugin GUID '{guid}' was not registered.");
	}
}