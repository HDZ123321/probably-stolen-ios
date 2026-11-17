using System.Collections.Generic;
using UnityEngine;

public class AchievementTracker : MonoBehaviour
{
	private const string ACH_TUTORIAL = "ACH_TUTORIAL";

	private const string ACH_BUYOUT = "ACH_BUYOUT";

	private const string ACH_HONEST_MERCHANT = "ACH_HONEST_MERCHANT";

	private const string ACH_AUTHORIZED = "ACH_AUTHORIZED";

	private const string ACH_RATS = "ACH_RATS";

	private const string ACH_RAG_TO_RICHES = "ACH_RAG_TO_RICHES";

	private const string ACH_NOTHING_TO_RICHES = "ACH_NOTHING_TO_RICHES";

	private const string ACH_PERFECT_MEDIATOR = "ACH_PERFECT_MEDIATOR";

	private const string ACH_LUCKY = "ACH_LUCKY";

	private const string ACH_SETTLED = "ACH_SETTLED";

	private const string ACH_RICH = "ACH_RICH";

	private const string ACH_LAB_PURE = "ACH_LAB_PURE";

	private const string ACH_HUGE_NUTRIFRUIT = "ACH_HUGE_NUTRIFRUIT";

	private const string ACH_PRODIGIOUS = "ACH_PRODIGIOUS";

	private const string ACH_SHINY = "ACH_SHINY";

	private const string ACH_OVERLOAD = "ACH_OVERLOAD";

	private const string ACH_MODEL_CITIZEN = "ACH_MODEL_CITIZEN";

	private const string ACH_AUG_HUNTER = "ACH_AUG_HUNTER";

	private const string ACH_LOWER_LEVELS_SPECIAL = "ACH_LOWER_LEVELS_SPECIAL";

	private const string ACH_MASTER_APPRAISER = "ACH_MASTER_APPRAISER";

	private const string ACH_INDUSTRIOUS = "ACH_INDUSTRIOUS";

	private const string STAT_PERFECT_APPRAISALS = "STAT_PERFECT_APPRAISALS";

	private const string STAT_CRIMINALS_REPORTED = "STAT_CRIMINALS_REPORTED";

	private const string STAT_AUGS_SHOT = "STAT_AUGS_SHOT";

	private const int WEALTH_SETTLED = 10000;

	private const int WEALTH_RICH = 100000;

	private const int ATTRACTIVENESS_SHINY = 1000;

	private const int MACHINES_INDUSTRIOUS = 10;

	private const int QUALITY_OVERLOAD = 250;

	private const int REPUTATION_MAX = 200;

	private const int PRODIGIOUS_DAY_LIMIT = 50;

	private const int PERFECT_APPRAISALS_REQUIRED = 10;

	private const int CRIMINALS_REPORTED_REQUIRED = 10;

	private const int AUGS_SHOT_REQUIRED = 10;

	private const string LOCAL_ACH_FILE = "achievements.es3";

	private const string LOCAL_ACH_KEY = "unlocked";

	private const string LOCAL_STAT_PREFIX = "stat_";

	private static readonly HashSet<string> unlockedLocal = new HashSet<string>();

	private static bool localLoaded;

	public static AchievementTracker Instance { get; private set; }

	public static bool SteamConnected => false;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		Instance = this;
		Object.DontDestroyOnLoad(base.gameObject);
		LoadLocalProgress();
	}

	private void Start()
	{
		Debug.Log("[AchievementTracker] Running in offline mode; achievements are stored locally.");
	}

	private void Update()
	{
	}

	private static void LoadLocalProgress()
	{
		if (localLoaded)
		{
			return;
		}
		localLoaded = true;
		try
		{
			if (ES3.KeyExists(LOCAL_ACH_KEY, LOCAL_ACH_FILE))
			{
				List<string> list = ES3.Load<List<string>>(LOCAL_ACH_KEY, LOCAL_ACH_FILE);
				if (list != null)
				{
					for (int i = 0; i < list.Count; i++)
					{
						unlockedLocal.Add(list[i]);
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Debug.LogWarning("[AchievementTracker] Could not read local achievements: " + ex.Message);
		}
	}

	private static void SaveLocalProgress()
	{
		try
		{
			List<string> list = new List<string>(unlockedLocal);
			ES3.Save(LOCAL_ACH_KEY, list, LOCAL_ACH_FILE);
		}
		catch (System.Exception ex)
		{
			Debug.LogWarning("[AchievementTracker] Could not save local achievements: " + ex.Message);
		}
	}

	public static bool HasUnlocked(string apiName)
	{
		LoadLocalProgress();
		return unlockedLocal.Contains(apiName);
	}

	public static int GetStat(string statName)
	{
		LoadLocalProgress();
		try
		{
			string key = LOCAL_STAT_PREFIX + statName;
			if (ES3.KeyExists(key, LOCAL_ACH_FILE))
			{
				return ES3.Load<int>(key, LOCAL_ACH_FILE);
			}
		}
		catch (System.Exception ex)
		{
			Debug.LogWarning("[AchievementTracker] Could not read stat " + statName + ": " + ex.Message);
		}
		return 0;
	}

	private static void SetStat(string statName, int value)
	{
		try
		{
			ES3.Save(LOCAL_STAT_PREFIX + statName, value, LOCAL_ACH_FILE);
		}
		catch (System.Exception ex)
		{
			Debug.LogWarning("[AchievementTracker] Could not write stat " + statName + ": " + ex.Message);
		}
	}

	private void Unlock(string apiName)
	{
		LoadLocalProgress();
		if (unlockedLocal.Contains(apiName))
		{
			return;
		}
		unlockedLocal.Add(apiName);
		SaveLocalProgress();
		Debug.Log("[AchievementTracker] Unlocked: " + apiName);
	}

	private void IncrementCountAndUnlock(string statName, int threshold, string achApiName)
	{
		LoadLocalProgress();
		if (unlockedLocal.Contains(achApiName))
		{
			return;
		}
		int stat = GetStat(statName) + 1;
		SetStat(statName, stat);
		if (stat >= threshold)
		{
			unlockedLocal.Add(achApiName);
			SaveLocalProgress();
			Debug.Log("[AchievementTracker] Unlocked: " + achApiName);
		}
	}

	public void CheckTutorialComplete()
	{
		Unlock("ACH_TUTORIAL");
	}

	public void CheckBuyout()
	{
		Unlock("ACH_BUYOUT");
	}

	public void CheckHonestMerchant()
	{
		if (PlayerStore.Instance != null && !PlayerStore.Instance.soldStolenOrContrabandThisRun)
		{
			Unlock("ACH_HONEST_MERCHANT");
		}
	}

	public void CheckAuthorized()
	{
		Unlock("ACH_AUTHORIZED");
	}

	public void CheckRats()
	{
		Unlock("ACH_RATS");
	}

	public void CheckRagToRiches()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.IsRockBottomStart())
		{
			Unlock("ACH_RAG_TO_RICHES");
		}
	}

	public void CheckNothingToRiches()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.IsRockBottomStart() && Difficulty.IsHardOrAbove())
		{
			Unlock("ACH_NOTHING_TO_RICHES");
		}
	}

	public void CheckPerfectMediator()
	{
		if (PlayerStore.Instance == null || PlayerStore.Instance.storeReputations == null)
		{
			return;
		}
		foreach (StoreReputation storeReputation in PlayerStore.Instance.storeReputations)
		{
			if (storeReputation.GetReputation() >= 200)
			{
				Unlock("ACH_PERFECT_MEDIATOR");
				break;
			}
		}
	}

	public void CheckLucky(bool isJackpot)
	{
		if (isJackpot)
		{
			Unlock("ACH_LUCKY");
		}
	}

	public void CheckSettled()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.GetTotalEstimatedValue() > 10000)
		{
			Unlock("ACH_SETTLED");
		}
	}

	public void CheckRich()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.GetTotalEstimatedValue() > 100000)
		{
			Unlock("ACH_RICH");
		}
	}

	public void CheckLabPure(GameItem outputItem)
	{
		if (outputItem != null && ChemicalProductHelper.GetCurrentChemicalConditionId(outputItem) == "lab_pure")
		{
			Unlock("ACH_LAB_PURE");
		}
	}

	public void CheckHugeNutrifruit()
	{
		Unlock("ACH_HUGE_NUTRIFRUIT");
	}

	public void CheckProdigious()
	{
		if (StoreStation.Instance != null && StoreStation.Instance.dayCounter < 50)
		{
			Unlock("ACH_PRODIGIOUS");
		}
	}

	public void CheckShiny()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.GetCurrentStoreAttractiveness() >= 1000)
		{
			Unlock("ACH_SHINY");
		}
	}

	public void CheckOverload(int qualityBonus)
	{
		if (qualityBonus >= 250)
		{
			Unlock("ACH_OVERLOAD");
		}
	}

	public void CheckModelCitizen()
	{
		IncrementCountAndUnlock("STAT_CRIMINALS_REPORTED", 10, "ACH_MODEL_CITIZEN");
	}

	public void CheckAugHunter()
	{
		StoreClientInstance storeClientInstance = ((PlayerStore.Instance != null) ? PlayerStore.Instance.currentClientInstance : null);
		if (storeClientInstance != null && storeClientInstance.GetClientBlueprint() != null && storeClientInstance.GetClientBlueprint().isAug)
		{
			IncrementCountAndUnlock("STAT_AUGS_SHOT", 10, "ACH_AUG_HUNTER");
		}
	}

	public void CheckLowerLevelsSpecial()
	{
		Unlock("ACH_LOWER_LEVELS_SPECIAL");
	}

	public void CheckMasterAppraiser(bool isPerfect)
	{
		if (isPerfect)
		{
			IncrementCountAndUnlock("STAT_PERFECT_APPRAISALS", 10, "ACH_MASTER_APPRAISER");
		}
	}

	public void CheckIndustrious()
	{
		if (EmporiumEntry.Instance == null)
		{
			return;
		}
		int num = 0;
		foreach (GameItem allOwnedItem in EmporiumEntry.Instance.GetAllOwnedItems())
		{
			if (allOwnedItem.IsGameItemType("MACHINE"))
			{
				num++;
			}
		}
		if (num >= 10)
		{
			Unlock("ACH_INDUSTRIOUS");
		}
	}
}
