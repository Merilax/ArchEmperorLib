using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

#if NET6_0_OR_GREATER
// Implements nullables
namespace System.Runtime.CompilerServices
{
	internal static class IsExternalInit { }

	[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
	internal sealed class NullableAttribute : Attribute
	{
		public readonly byte[] NullableFlags;
		public NullableAttribute(byte flag) => NullableFlags = new[] { flag };
		public NullableAttribute(byte[] flags) => NullableFlags = flags;
	}

	[AttributeUsage(AttributeTargets.Module, AllowMultiple = false, Inherited = false)]
	internal sealed class NullableContextAttribute : Attribute
	{
		public readonly byte Flag;
		public NullableContextAttribute(byte flag) => Flag = flag;
	}
}
#endif

namespace ArchEmperorLib
{
	/// <summary>How strictly a version must match between two peers.</summary>
	public enum VersionStrictness { None, Major, Minor, Exact }

	/// <summary>Where a mod (or bundle) is required to be present.</summary>
	public enum RequirementScope { Everyone, HostOnly, ClientOptional }

	public readonly struct ModRecord(string guid, string name, string version, RequirementScope scope, VersionStrictness strictness, List<RPCComms.RPCDefinition> RPCDefinitions = null, Func<bool, bool> pluginLoader = null)
	{
		public string Id { get; } = guid;
		public string Name { get; } = name;
		public string Version { get; } = version;
		public RequirementScope Scope { get; } = scope;
		public VersionStrictness Strictness { get; } = strictness;
		public List<RPCComms.RPCDefinition> RPCDefinitions { get; } = RPCDefinitions;
		public Func<bool, bool> PluginLoader { get; } = pluginLoader;
	}

	/// <summary>A single sub-item a mod wants matched, e.g. an asset/content bundle.</summary>
	public readonly struct BundleRecord(string name, string version)
	{
		public string Name { get; } = name;
		public string Version { get; } = version;
	}

	public static class ModRegistry
	{
		private static bool vanillaCompatible = true;
		private static readonly Dictionary<string, ModRecord> _records = new();
		private static readonly Dictionary<string, Func<IReadOnlyList<BundleRecord>>> _bundleProviders = new();
		// private static readonly Dictionary<string, ICustomCompatibilityCheck> _customChecks = new();
		public static IReadOnlyCollection<ModRecord> LocalMods => _records.Values;

		public static bool IsVanillaCompatible() => vanillaCompatible;

		// TODO Remove after Oresy updates his build
		public static void Register(
			string guid,
			string name,
			string version,
			RequirementScope scope,
			VersionStrictness strictness)
		{
			RegisterCommon(guid, name, version, scope, strictness, null, null, null);
		}
		public static void Register(
			string guid,
			string name,
			string version,
			RequirementScope scope,
			VersionStrictness strictness,
			Func<IReadOnlyList<BundleRecord>> bundleRetriever)
		{
			RegisterCommon(guid, name, version, scope, strictness, bundleRetriever, null, null);
		}
		public static void Register(
			string guid,
			string name,
			string version,
			RequirementScope scope,
			VersionStrictness strictness,
			// ICustomCompatibilityCheck customCheck = null,
			Func<IReadOnlyList<BundleRecord>> bundleRetriever,
			Func<bool, bool> pluginLoader = null,
			List<RPCComms.RPCDefinition> RPCDefinitions = null)
		{
			RegisterCommon(guid, name, version, scope, strictness, bundleRetriever, pluginLoader, RPCDefinitions);
		}
		private static void RegisterCommon(
			string guid,
			string name,
			string version,
			RequirementScope scope,
			VersionStrictness strictness,
			// ICustomCompatibilityCheck customCheck = null,
			Func<IReadOnlyList<BundleRecord>> bundleRetriever,
			Func<bool, bool> pluginLoader,
			List<RPCComms.RPCDefinition> RPCDefinitions)
		{
			if (guid != MyPluginInfo.PLUGIN_GUID && (scope == RequirementScope.HostOnly || scope == RequirementScope.Everyone)) vanillaCompatible = false;

			// if (customCheck != null) _customChecks[id] = customCheck; TODO
			if (bundleRetriever != null) _bundleProviders[guid] = bundleRetriever;

			if (RPCDefinitions != null)
				foreach (var def in RPCDefinitions)
					RPCComms.RPC_Register(guid, def);

			_records[guid] = new ModRecord(guid, name, version, scope, strictness, RPCDefinitions, pluginLoader);
			ModManager.RegisterMod(guid);
		}

		public static bool GetModRecord(string guid, out ModRecord record)
		{
			record = new();
			if (!_records.ContainsKey(guid)) return false;
			record = _records[guid];
			return true;
		}

		public static Func<IReadOnlyList<BundleRecord>> GetBundles(string id)
		{
			if (_bundleProviders.ContainsKey(id))
				return _bundleProviders[id];
			return null;
		}

		public static bool CheckVanilla()
		{
			foreach (var modRec in _records)
			{
				if(modRec.Key == MyPluginInfo.PLUGIN_GUID) continue;
				if (modRec.Value.Scope == RequirementScope.Everyone || modRec.Value.Scope == RequirementScope.HostOnly)
				{
					if (!ModManager.ModStatus.ContainsKey(modRec.Key)) { vanillaCompatible = false; return false; }
					if (ModManager.GetModStatus(modRec.Key) != ModManager.ModStatusEnum.Unloaded) { vanillaCompatible = false; return false; }
				}
			}
			vanillaCompatible = true;
			return true;
		}

		// Quickly compute a hash of the local mod and bundle set.
		public static string ComputeDigest(bool doNotHash = false)
		{
			// Add the basic data of each mod.
			var parts = new List<string>();
			foreach (var modRec in _records.Values.OrderBy(r => r.Id, StringComparer.Ordinal))
			{
				// Do not pre-filter mods that won't affect clients.
				if (modRec.Scope != RequirementScope.Everyone) continue;
				if (ModManager.GetModStatus(modRec.Id) == ModManager.ModStatusEnum.Unloaded) continue;

				parts.Add($"{modRec.Id}@{modRec.Version}:{modRec.Scope}:{modRec.Strictness}");
				Plugin.LogDebug($"{modRec.Id}@{modRec.Version}:{modRec.Scope}:{modRec.Strictness}");

				if (_bundleProviders.TryGetValue(modRec.Id, out var provider))
				{
					// If the mod has any bundles, add all of them, as they are obligatory.
					foreach (var bundleRec in provider().OrderBy(b => b.Name, StringComparer.Ordinal))
					{
						parts.Add($">{modRec.Id}/{bundleRec.Name}@{bundleRec.Version}");
						Plugin.LogDebug($">{modRec.Id}/{bundleRec.Name}@{bundleRec.Version}");
					}
				}
			}
			if (doNotHash)
			{
				string rawHash = string.Join("|", parts);
				Plugin.LogDebug(rawHash);
				return rawHash;
			}
			using var sha = SHA256.Create();
			var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("|", parts)));

			Plugin.LogDebug(Convert.ToBase64String(hash));
			return Convert.ToBase64String(hash);
		}
	}
}