using System;
using System.Collections.Generic;
using System.Reflection;

namespace AppraisalAssistant;

internal static class CustomerDetails
{
	private static readonly FieldInfo StationField = typeof(StoreStation).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);

	private static readonly FieldInfo VanillaDifficulties = typeof(Difficulty).GetField("vanilla", BindingFlags.Static | BindingFlags.NonPublic);

	private static readonly FieldInfo ModdedDifficulties = typeof(Difficulty).GetField("modded", BindingFlags.Static | BindingFlags.NonPublic);

	private static DifficultyRules Rules(PlayerStore store)
	{
		string text = ((!string.IsNullOrEmpty(store.difficultyId)) ? store.difficultyId : (store.isHardMode ? "hard" : "normal"));
		FieldInfo[] array = new FieldInfo[2] { ModdedDifficulties, VanillaDifficulties };
		for (int i = 0; i < array.Length; i++)
		{
			if (!(array[i]?.GetValue(null) is List<Difficulty> list))
			{
				continue;
			}
			foreach (Difficulty item in list)
			{
				if (item != null && item.id == text)
				{
					return item.rules;
				}
			}
		}
		return null;
	}

	private static bool Menace(PlayerStore store)
	{
		if (store.startingPerks == null)
		{
			throw new InvalidOperationException("Starting perks unavailable");
		}
		foreach (StartingPerk startingPerk in store.startingPerks)
		{
			if (startingPerk != null && startingPerk.id == "aug_menace")
			{
				return true;
			}
		}
		return false;
	}

	internal static string AugRisk(PlayerStore store, string locale, bool showPressure = true)
	{
		try
		{
			if (store == null || !PlayerStore.HasInstance || PlayerStore.Instance != store)
			{
				return "";
			}
			DifficultyRules val = Rules(store);
			object? obj = StationField?.GetValue(null);
			StoreStation val2 = (StoreStation)((obj is StoreStation) ? obj : null);
			if (val == null || val2 == null || !store.isAugIntroduced || store.isAugEnded)
			{
				return "";
			}
			bool flag = Menace(store);
			AugRiskPreview augRiskPreview = AugRiskCalculator.Calculate(val2.dayCounter, store.augPresence, store.nextAugSpawnDay, flag ? 1 : 12, val.augKillPresenceDrop, val.augLeftAlivePresenceRise, val.augGameOverAtFullPresence, flag);
			string text = "";
			if (augRiskPreview.ExtinctionOnKill)
			{
				text = text + "\n<color=#BE514C>" + ResultText.Pick(locale, "击杀后若无其他变化，将触发改造体灭绝。", "With no further changes, killing this client will lead to augmented extinction.") + "</color>";
			}
			if (augRiskPreview.OutbreakOnRelease)
			{
				text = text + "\n<color=#BE514C>" + ResultText.Pick(locale, "放走后若压力未降低，次日将触发改造体泛滥结局。", "Unless pressure falls, releasing this client will trigger an augmented outbreak on the next day.") + "</color>";
			}
			return text;
		}
		catch
		{
			return "";
		}
	}

	internal static string Wanted(StoreClient client, string locale)
	{
		try
		{
			if (client == null || !PlayerStore.HasInstance)
			{
				return "";
			}
			PlayerStore instance = PlayerStore.Instance;
			DifficultyRules val = Rules(instance);
			if (instance.storeReputations == null || val == null)
			{
				return ResultText.Pick(locale, "举报声望预览：未知", "Report reputation preview: unknown");
			}
			StoreReputation val2 = null;
			bool upperLevelPetitionUnlocked = false;
			foreach (StoreReputation storeReputation in instance.storeReputations)
			{
				if (storeReputation == null)
				{
					continue;
				}
				if (storeReputation.factionId == client.clientFaction)
				{
					val2 = storeReputation;
				}
				if (storeReputation.perks == null)
				{
					continue;
				}
				foreach (StoreReputationPerk perk in storeReputation.perks)
				{
					if (perk != null && perk.perkId == "UL_PETITION" && (perk.isUnlocked || perk.isAlwaysActive))
					{
						upperLevelPetitionUnlocked = true;
					}
				}
			}
			string text = ((val2 == null) ? ResultText.Safe(client.clientFaction) : ResultText.Safe(val2.factionDisplay));
			string text2 = ResultText.Pick(locale, "所属势力：", "Faction: ") + text;
			if (val2 == null)
			{
				return text2 + "\n" + ResultText.Pick(locale, "举报声望：无对应势力", "Report reputation: no faction record");
			}
			if (client.isAug)
			{
				return text2 + "\n" + ResultText.Pick(locale, "改造体举报采用独立流程", "Augmented reports use a separate flow");
			}
			bool blabbermouth = false;
			bool sycophant = false;
			if (client.reportImprovesFaction)
			{
				if (instance.startingPerks == null)
				{
					throw new InvalidOperationException("Starting perks unavailable");
				}
				foreach (StartingPerk startingPerk in instance.startingPerks)
				{
					if (startingPerk != null)
					{
						if (startingPerk.id == "blabbermouth")
						{
							blabbermouth = true;
						}
						if (startingPerk.id == "sycophant")
						{
							sycophant = true;
						}
					}
				}
			}
			WantedReputationPreview wantedReputationPreview = WantedReputationCalculator.Calculate(val2.GetReputationExact(), client.reputationPenalty, client.clientFaction, upperLevelPetitionUnlocked, client.reportImprovesFaction, client.reportDegradesFaction, val.reputationGainMultiplier, val.reputationLossMultiplier, blabbermouth, sycophant);
			int current4 = wantedReputationPreview.Current;
			int afterReport = wantedReputationPreview.AfterReport;
			text2 = text2 + "\n" + ResultText.Pick(locale, "势力声望：", "Faction reputation: ") + current4;
			return text2 + "\n<color=#BE514C>" + ResultText.Pick(locale, "举报后：", "After report: ") + current4 + " → " + afterReport + " (" + ((afterReport - current4 > 0) ? "+" : "") + (afterReport - current4) + ")</color>";
		}
		catch
		{
			return ResultText.Pick(locale, "举报声望预览：未知", "Report reputation preview: unknown");
		}
	}
}
