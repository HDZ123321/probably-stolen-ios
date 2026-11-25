using System;
using System.Collections.Generic;
using UnityEngine;

namespace RandomPortraitLibrary;

internal static class PortraitPools
{
	internal const int Vanilla = 0;

	internal const int Ordinary = 1;

	internal const int UpperProfession = 2;

	internal const int StoneMiner = 3;

	internal const int UpperHospital = 4;

	internal const int LowerChemist = 5;

	internal const int IceMiner = 6;

	internal const int AugNormal = 7;

	internal const int RareLowerChemist = 8;

	internal const int LowerInventor = 9;

	private const string OriginalModId = "ps_random_portrait_library";

	private const string TestModId = "ps_random_portrait_library_test";

	[ThreadStatic]
	internal static int Scope;

	[ThreadStatic]
	private static Stack<int> factoryScopes;

	private static ModManifest manifest;

	private static ConfigEntry<bool> augExpansion;

	private static bool modOnly;

	private static ModLog log;

	private static Dictionary<string, Sprite> boundDictionary;

	private static readonly Dictionary<string, Sprite> addedSprites = new Dictionary<string, Sprite>();

	private static readonly Dictionary<string, List<string>> ordinary = new Dictionary<string, List<string>>();

	private static readonly string[] LowerElderMalePortraits = new string[3] { "maleLower_psrl_resident_lower_03", "maleLower_psrl_resident_lower_20", "maleLower_psrl_resident_lower_m15" };

	private static readonly string[] LowerElderFemalePortraits = new string[2] { "femaleLower_psrl_resident_lower_06", "femaleLower_psrl_resident_lower_14" };

	internal static bool AugExpansionEnabled
	{
		get
		{
			if (manifest != null && augExpansion != null)
			{
				return augExpansion.Value;
			}
			return false;
		}
	}

	internal static void Enable(ModManifest value, ConfigEntry<bool> setting)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		if (manifest == null || !(manifest.ID == "ps_random_portrait_library_test") || !(value.ID != "ps_random_portrait_library_test"))
		{
			if (manifest != null && manifest.ID != value.ID)
			{
				ClearBinding();
			}
			log = new ModLog(value);
			manifest = value;
			augExpansion = setting;
			modOnly = value.ID == "ps_random_portrait_library_test";
			log.Log((object)("Portrait library " + value.ModVersion + (modOnly ? " enabled in MOD-only mode." : " enabled in mixed mode.")));
		}
	}

	internal static void Disable(ModManifest value)
	{
		if (manifest != null && !(manifest.ID != value.ID))
		{
			manifest = null;
			augExpansion = null;
			Scope = 0;
			if (factoryScopes != null)
			{
				factoryScopes.Clear();
			}
			ClearBinding();
			log = null;
		}
	}

	private static void ClearBinding()
	{
		if (boundDictionary != null)
		{
			foreach (KeyValuePair<string, Sprite> addedSprite in addedSprites)
			{
				if (boundDictionary.TryGetValue(addedSprite.Key, out var value) && object.ReferenceEquals(value, addedSprite.Value))
				{
					boundDictionary.Remove(addedSprite.Key);
				}
				if ((Object)(object)addedSprite.Value != (Object)null)
				{
					Object.Destroy((Object)(object)addedSprite.Value);
				}
			}
		}
		addedSprites.Clear();
		ordinary.Clear();
		boundDictionary = null;
	}

	private static bool Bind()
	{
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		if (ModHelper.IsModRunning("ps_random_portrait_library") || (!modOnly && ModHelper.IsModRunning("ps_random_portrait_library_test")))
		{
			return false;
		}
		SpriteDict instance = SpriteDict.Instance;
		if ((Object)(object)instance == (Object)null || instance.spriteDictionary == null)
		{
			return false;
		}
		Dictionary<string, Sprite> spriteDictionary = instance.spriteDictionary;
		if (object.ReferenceEquals(spriteDictionary, boundDictionary))
		{
			return true;
		}
		LoadedMod val = ModLoader.Mods.Find((LoadedMod candidate) => candidate.Manifest.ID == manifest.ID);
		if (val == null || val.Textures == null || val.Textures.Count == 0)
		{
			return false;
		}
		ClearBinding();
		boundDictionary = spriteDictionary;
		PoolSpec[] pools = PoolPlan.Pools;
		Vector2 val2 = default(Vector2);
		foreach (PoolSpec poolSpec in pools)
		{
			if (!spriteDictionary.TryGetValue(poolSpec.TemplateKey, out var value) || (Object)(object)value == (Object)null)
			{
				log.Warning((object)("No vanilla template for " + poolSpec.Prefix + ". Pool skipped."));
				continue;
			}
			Rect rect = value.rect;
			val2 = new Vector2(value.pivot.x / rect.width, value.pivot.y / rect.height);
			List<string> list = new List<string>();
			string[] keys = poolSpec.Keys;
			foreach (string text in keys)
			{
				if (!val.Textures.TryGetValue(text, out var value2) || (Object)(object)value2 == (Object)null || ((Texture)value2).width != 288 || ((Texture)value2).height != 211 || spriteDictionary.ContainsKey(text))
				{
					log.Warning((object)("Portrait unavailable or duplicate: " + text));
					continue;
				}
				((Texture)value2).filterMode = (FilterMode)0;
				((Texture)value2).wrapMode = (TextureWrapMode)1;
				Sprite val3 = Sprite.Create(value2, new Rect(0f, 0f, 288f, 211f), val2, value.pixelsPerUnit, 0u, (SpriteMeshType)0);
				((Object)val3).name = text;
				spriteDictionary.Add(text, val3);
				addedSprites.Add(text, val3);
				list.Add(text);
			}
			ordinary.Add(poolSpec.Prefix, list);
		}
		log.Log((object)("Registered " + addedSprites.Count + " extra portraits."));
		return true;
	}

	internal static List<string> Expand(string prefix, int cap, List<string> originals)
	{
		if (manifest == null || originals == null || originals.Count == 0 || !CanExpand(prefix, cap) || !Bind())
		{
			return originals;
		}
		return ExpandBound(prefix, cap, originals);
	}

	private static bool CanExpand(string prefix, int cap)
	{
		if (IsDedicatedAugPool(prefix))
		{
			if (cap == int.MaxValue)
			{
				return AugExpansionEnabled;
			}
			return false;
		}
		if (Scope == 0)
		{
			return false;
		}
		if (Scope == 3)
		{
			if (prefix == "maleScav")
			{
				return cap == 2;
			}
			return false;
		}
		if (Scope == 6)
		{
			if (cap == int.MaxValue)
			{
				if (!(prefix == "maleLower"))
				{
					return prefix == "femaleLower";
				}
				return true;
			}
			return false;
		}
		if (Scope == 9)
		{
			if (cap == int.MaxValue)
			{
				return prefix == "femaleSci";
			}
			return false;
		}
		if (Scope == 7 && prefix.StartsWith("aug", StringComparison.Ordinal))
		{
			return false;
		}
		if (cap != int.MaxValue)
		{
			if (Scope == 7 && prefix == "maleScav")
			{
				return cap == 2;
			}
			return false;
		}
		return true;
	}

	private static bool IsDedicatedAugPool(string prefix)
	{
		switch (prefix)
		{
		case "augULMale":
		case "augULFemale":
		case "augLLMale":
		case "augLLFemale":
		case "augBMMale":
		case "augBMFemale":
			return true;
		default:
			return false;
		}
	}

	private static List<string> ExpandBound(string prefix, int cap, List<string> originals)
	{
		if (Scope == 3 || (Scope == 7 && prefix == "maleScav" && cap == 2))
		{
			return ExpandMiner(originals, "maleMiner", "femaleMiner");
		}
		if (Scope == 6)
		{
			return ExpandMiner(originals, (prefix == "maleLower") ? "maleMiner" : "femaleMiner");
		}
		return ExpandCandidates(prefix, originals);
	}

	private static List<string> ExpandMiner(List<string> originals, params string[] pools)
	{
		List<string> list = new List<string>();
		foreach (string prefix in pools)
		{
			AddPool(list, prefix);
		}
		return SelectCandidates(originals, list, modOnly);
	}

	private static string RoutePrefix(string prefix)
	{
		if (Scope == 4)
		{
			if (prefix == "maleUpper")
			{
				return "maleSci";
			}
			if (prefix == "femaleUpper")
			{
				return "femaleSci";
			}
		}
		return prefix switch
		{
			"maleMed" => "maleSci", 
			"femaleMed" => "femaleSci", 
			_ => prefix, 
		};
	}

	private static List<string> ExpandCandidates(string prefix, List<string> originals)
	{
		if (Scope == 9 && prefix == "femaleSci")
		{
			ordinary.TryGetValue("lowerInventor", out var value);
			return SelectCandidates(originals, value, useModOnly: true);
		}
		if (Scope == 5)
		{
			bool flag = prefix == "maleSci" || prefix == "maleScav";
			if (flag || prefix == "femaleSci" || prefix == "femaleScav")
			{
				ordinary.TryGetValue(flag ? "maleChemist" : "femaleChemist", out var value2);
				return SelectCandidates(originals, value2, useModOnly: true);
			}
		}
		string text = RoutePrefix(prefix);
		bool flag2 = text == "maleSci" || text == "femaleSci";
		if (flag2 && !modOnly)
		{
			string text2 = ((text == "maleSci") ? "maleMed" : "femaleMed");
			List<string> list = new List<string>((prefix == text2) ? originals : GetVanillaPool(text2));
			AppendMissing(list, (prefix == text) ? originals : GetVanillaPool(text));
			originals = list;
		}
		else if (text != prefix)
		{
			originals = GetVanillaPool(text);
		}
		bool flag3 = Scope == 2 || Scope == 4;
		string text3 = text;
		if (!flag2)
		{
			switch (text)
			{
			case "maleChef":
			case "femaleChef":
			case "maleMerc":
			case "femaleMerc":
				break;
			default:
				goto IL_01a4;
			}
		}
		text3 += (flag3 ? "@upper" : "@lower");
		goto IL_01a4;
		IL_01a4:
		if (flag2 && Scope == 8)
		{
			List<string> list2 = new List<string>();
			AddPool(list2, text3);
			AddPool(list2, (text == "maleSci") ? "maleChemist" : "femaleChemist");
			return SelectCandidates(originals, list2, modOnly);
		}
		ordinary.TryGetValue(text3, out var value3);
		return SelectCandidates(originals, value3, modOnly);
	}

	private static List<string> GetVanillaPool(string prefix, int cap = int.MaxValue)
	{
		int scope = Scope;
		Scope = 0;
		try
		{
			return SpriteDict.GetPool(prefix, cap);
		}
		finally
		{
			Scope = scope;
		}
	}

	private static List<string> SelectCandidates(List<string> originals, List<string> extra, bool useModOnly)
	{
		if (extra == null || extra.Count == 0)
		{
			return originals;
		}
		List<string> list = (useModOnly ? new List<string>() : new List<string>(originals));
		AppendMissing(list, extra);
		return list;
	}

	private static List<string> LowerElderAdditions(string[] sharedKeys, string elderPool)
	{
		List<string> list = new List<string>();
		foreach (string text in sharedKeys)
		{
			if (addedSprites.ContainsKey(text))
			{
				list.Add(text);
			}
		}
		AddPool(list, elderPool);
		return list;
	}

	internal static string PickLowerElder(string original)
	{
		if (manifest == null || !Bind())
		{
			return original;
		}
		return PickBoundLowerElder(original);
	}

	private static string PickBoundLowerElder(string original)
	{
		List<string> list = LowerElderAdditions(LowerElderMalePortraits, "maleElder");
		List<string> list2 = LowerElderAdditions(LowerElderFemalePortraits, "femaleElder");
		if (list.Count == 0 && list2.Count == 0)
		{
			return original;
		}
		if (boundDictionary.ContainsKey(original))
		{
			AppendMissing(list, list2);
			List<string> list3 = new List<string>();
			list3.Add(original);
			return ClientSpriteVariety.Pick(SelectCandidates(list3, list, modOnly));
		}
		return ClientSpriteVariety.PickGendered(SelectCandidates(GetVanillaPool("maleScav"), list, modOnly), SelectCandidates(GetVanillaPool("femaleScav"), list2, modOnly));
	}

	private static List<string> RetiredCandidates(string original)
	{
		List<string> list = new List<string>();
		list.Add(original);
		List<string> originals = list;
		List<string> list2 = new List<string>();
		if (original == "retired_farmer")
		{
			AddProfessionPool(originals, list2, "maleFarmer", "femaleFarmer");
		}
		else
		{
			AddPool(list2, original);
			if (original == "retired_aquafarmer" && modOnly && list2.Count == 0)
			{
				AddPool(list2, "maleFarmer");
				AddPool(list2, "femaleFarmer");
			}
		}
		return SelectCandidates(originals, list2, modOnly || original == "retired_chemist");
	}

	private static void AddProfessionPool(List<string> originals, List<string> extra, string male, string female)
	{
		if (!modOnly)
		{
			AppendMissing(originals, GetVanillaPool(male));
			AppendMissing(originals, GetVanillaPool(female));
		}
		AddPool(extra, male);
		AddPool(extra, female);
	}

	private static void AddPool(List<string> candidates, string prefix)
	{
		if (ordinary.TryGetValue(prefix, out var value))
		{
			AppendMissing(candidates, value);
		}
	}

	internal static void ApplyRetired(StoreClient client, string original)
	{
		if (manifest != null && client != null && !(client.spriteName != original) && Bind())
		{
			List<string> list = RetiredCandidates(original);
			if (list.Count > 1 || list[0] != original)
			{
				client.spriteName = ClientSpriteVariety.Pick(list);
			}
		}
	}

	internal static string ResolveSavedPortrait(string key)
	{
		if (manifest == null || key == null || !PoolPlan.LegacyFallbacks.TryGetValue(key, out var value))
		{
			return key;
		}
		return value;
	}

	internal static string GetVanillaAugAppearance(StoreClient client, string key)
	{
		if (manifest == null || AugExpansionEnabled || client == null || !client.isAug || string.IsNullOrEmpty(key) || key.IndexOf("_psrl_", StringComparison.Ordinal) < 0)
		{
			return key;
		}
		string text = ResolveSavedPortrait(key);
		PoolSpec[] pools = PoolPlan.Pools;
		foreach (PoolSpec poolSpec in pools)
		{
			if (Array.IndexOf(poolSpec.Keys, text) < 0)
			{
				continue;
			}
			if (IsDedicatedAugPool(poolSpec.Prefix))
			{
				return ClientSpriteVariety.Pick(GetVanillaPool(poolSpec.Prefix));
			}
			if (poolSpec.Prefix == "retired_aquafarmer" || poolSpec.Prefix == "retired_chemist")
			{
				return poolSpec.TemplateKey;
			}
			if (poolSpec.Prefix == "lowerInventor")
			{
				return ClientSpriteVariety.Pick(GetVanillaPool("femaleSci"));
			}
			string text2 = client.identifier ?? "";
			if (text2.EndsWith("_disguised_aug", StringComparison.Ordinal))
			{
				text2 = text2.Substring(0, text2.Length - "_disguised_aug".Length);
			}
			string text3 = poolSpec.Prefix.Split('@', StringSplitOptions.None)[0];
			string text4 = (text3.StartsWith("female", StringComparison.Ordinal) ? "female" : "male");
			switch (text3)
			{
			case "maleMiner":
			case "femaleMiner":
				return (text2 == "iceMiner") ? ClientSpriteVariety.Pick(GetVanillaPool(text4 + "Lower")) : ClientSpriteVariety.Pick(GetVanillaPool("maleScav", 2));
			case "maleChemist":
			case "femaleChemist":
				return ClientSpriteVariety.Pick(GetVanillaPool(text4 + ((text2 == "lowerLevelChemistBarter") ? "Scav" : "Sci")));
			case "maleSci":
			case "femaleSci":
				switch (text2)
				{
				case "hospitalAdmin":
					text3 = text4 + "Upper";
					break;
				case "lowerLevelChemistBarter":
					text3 = text4 + "Scav";
					break;
				case "clinicVolunteer":
					text3 = text4 + "Med";
					break;
				}
				break;
			}
			return ClientSpriteVariety.Pick(GetVanillaPool(text3));
		}
		return text;
	}

	private static void AppendMissing(List<string> expanded, List<string> keys)
	{
		if (keys == null)
		{
			return;
		}
		foreach (string key in keys)
		{
			if (!expanded.Contains(key))
			{
				expanded.Add(key);
			}
		}
	}

	internal static void EnterFactory(int scope)
	{
		if (factoryScopes == null)
		{
			factoryScopes = new Stack<int>();
		}
		factoryScopes.Push(Scope);
		Scope = scope;
	}

	internal static void LeaveFactory()
	{
		if (factoryScopes != null && factoryScopes.Count > 0)
		{
			Scope = factoryScopes.Pop();
		}
	}
}
