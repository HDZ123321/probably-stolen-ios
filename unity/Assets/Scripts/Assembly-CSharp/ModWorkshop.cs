using System;
using System.Collections.Generic;
using UnityEngine;

public static class ModWorkshop
{
	public struct ItemStats
	{
		public DateTime createdUtc;

		public uint votesUp;

		public uint votesDown;

		public uint Ratings => votesUp + votesDown;
	}

	[Serializable]
	private class OwnerStore
	{
		public List<string> entries = new List<string>();
	}

	public const uint MAIN_APP_ID = 4348910u;

	public const string HUB_URL = "https://steamcommunity.com/app/4348910/workshop/";

	private static readonly HashSet<ulong> pendingDownloads = new HashSet<ulong>();

	private static readonly HashSet<ulong> detailsPending = new HashSet<ulong>();

	private static readonly HashSet<ulong> detailsDone = new HashSet<ulong>();

	private static readonly Dictionary<ulong, string> previewUrls = new Dictionary<ulong, string>();

	private static readonly Dictionary<ulong, ItemStats> itemStats = new Dictionary<ulong, ItemStats>();

	public const string OWNERS_ES3_KEY = "workshopOwners";

	private static Dictionary<ulong, ulong> owners;

	public static int PendingDownloads => 0;

	public static bool IsAvailable => false;

	public static event Action<ulong> OnItemInstalled;

	public static event Action OnDownloadsChanged;

	public static event Action OnDetailsUpdated;

	public static string ItemPageUrl(ulong publishedFileId)
	{
		return $"https://steamcommunity.com/sharedfiles/filedetails/?id={publishedFileId}";
	}

	public static List<(ulong id, string folder)> GetInstalledItems()
	{
		return new List<(ulong, string)>();
	}

	public static void EnsureCallbacks()
	{
	}

	[ModRestricted("loader-target", "unsubscribes a Workshop item, which only the player does")]
	public static void Unsubscribe(ulong publishedFileId, Action<bool> done)
	{
		ModLoader.RequireNoMod("unsubscribe a Workshop item");
		done?.Invoke(obj: false);
	}

	public static void RequestDetails(IEnumerable<ulong> publishedFileIds)
	{
		if (publishedFileIds == null)
		{
			return;
		}
		bool flag = false;
		foreach (ulong publishedFileId in publishedFileIds)
		{
			if (publishedFileId != 0L && !detailsDone.Contains(publishedFileId) && detailsPending.Add(publishedFileId))
			{
				flag = true;
			}
		}
		if (flag)
		{
			OnDetailsUpdated?.Invoke();
		}
	}

	public static bool IsDetailsPending(ulong publishedFileId)
	{
		return detailsPending.Contains(publishedFileId);
	}

	public static bool HasDetails(ulong publishedFileId)
	{
		return detailsDone.Contains(publishedFileId);
	}

	public static bool TryGetPreviewUrl(ulong publishedFileId, out string url)
	{
		return previewUrls.TryGetValue(publishedFileId, out url);
	}

	public static bool TryGetStats(ulong publishedFileId, out ItemStats stats)
	{
		return itemStats.TryGetValue(publishedFileId, out stats);
	}

	private static void EnsureOwners()
	{
		if (owners != null)
		{
			return;
		}
		owners = new Dictionary<ulong, ulong>();
		try
		{
			if (!ES3.KeyExists("workshopOwners"))
			{
				return;
			}
			OwnerStore ownerStore = JsonUtility.FromJson<OwnerStore>(ES3.Load<string>("workshopOwners"));
			if (ownerStore?.entries == null)
			{
				return;
			}
			foreach (string entry in ownerStore.entries)
			{
				string[] array = entry.Split('|');
				if (array.Length == 2 && ulong.TryParse(array[0], out var result) && ulong.TryParse(array[1], out var result2))
				{
					owners[result] = result2;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[ModWorkshop] Could not read the owner cache: " + ex.Message);
		}
	}

	private static void SaveOwners()
	{
		try
		{
			OwnerStore ownerStore = new OwnerStore();
			foreach (KeyValuePair<ulong, ulong> owner in owners)
			{
				ownerStore.entries.Add(owner.Key + "|" + owner.Value);
			}
			ES3.Save("workshopOwners", JsonUtility.ToJson(ownerStore));
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[ModWorkshop] Could not save the owner cache: " + ex.Message);
		}
	}

	public static bool TryGetOwner(ulong publishedFileId, out ulong ownerSteamId)
	{
		EnsureOwners();
		return owners.TryGetValue(publishedFileId, out ownerSteamId);
	}

	private static void NotifyItemInstalled(ulong publishedFileId)
	{
		OnItemInstalled?.Invoke(publishedFileId);
	}

	private static void NotifyDownloadsChanged()
	{
		OnDownloadsChanged?.Invoke();
	}

	public static void OpenItemPage(ulong publishedFileId)
	{
		OpenUrl(ItemPageUrl(publishedFileId));
	}

	public static void OpenHub()
	{
		OpenUrl("https://steamcommunity.com/app/4348910/workshop/");
	}

	private static void OpenUrl(string url)
	{
		Application.OpenURL(url);
	}
}
