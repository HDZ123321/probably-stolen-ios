using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;

public static class ClockSettings
{
	private const string Section = "clock";

	private const string FileName = "settings.txt";

	public const int DateOff = 0;

	public const int DateAlternate = 1;

	public const int DateFixed = 2;

	public static bool Hour12;

	public static bool SecondsBar = true;

	public static int Language;

	public static readonly int[] DateMode = new int[ClockSpot.All.Length];

	public static readonly bool[] Spots = new bool[ClockSpot.All.Length];

	private static string _modId;

	private static bool _reopenOptions;

	public static void Load(string modId)
	{
		_modId = modId;
		Spots[0] = true;
		ClockSpot[] all = ClockSpot.All;
		foreach (ClockSpot clockSpot in all)
		{
			if (clockSpot.Custom)
			{
				clockSpot.ResetColor();
			}
		}
		try
		{
			if (!ModHelper.ModDataFileExists(modId, "settings.txt"))
			{
				return;
			}
			string text = ModHelper.ReadModDataFileText(modId, "settings.txt");
			string[] array = text.Split('\n');
			foreach (string text2 in array)
			{
				string[] array2 = text2.Trim().Split('=');
				if (array2.Length != 2)
				{
					continue;
				}
				bool flag = array2[1] == "1";
				int result;
				if (array2[0] == "hour12")
				{
					Hour12 = flag;
				}
				else if (array2[0] == "seconds")
				{
					SecondsBar = flag;
				}
				else if (array2[0] == "lang")
				{
					if (int.TryParse(array2[1], out result) && result >= 0 && result <= 3)
					{
						Language = result;
					}
				}
				else if (array2[0] == "date")
				{
					for (int j = 0; j < DateMode.Length; j++)
					{
						DateMode[j] = (flag ? 1 : 0);
					}
				}
				else if (array2[0] == "dates")
				{
					string[] array3 = array2[1].Split(',');
					for (int j = 0; j < DateMode.Length && j < array3.Length; j++)
					{
						if (int.TryParse(array3[j], out result) && result >= 0 && result <= 2)
						{
							DateMode[j] = result;
						}
					}
				}
				else if (array2[0] == "frames")
				{
					string[] array4 = array2[1].Split(',');
					foreach (string text3 in array4)
					{
						string[] array5 = text3.Split(':');
						if (array5.Length != 2 || !uint.TryParse(array5[1], NumberStyles.HexNumber, null, out var result2) || result2 > 16777215)
						{
							continue;
						}
						for (int j = 0; j < ClockSpot.All.Length; j++)
						{
							if (ClockSpot.All[j].Id == array5[0])
							{
								ClockSpot.All[j].SetColor(0xFF000000u | result2);
							}
						}
					}
				}
				else if (array2[0] == "spots" || array2[0] == "spot")
				{
					string[] array6 = array2[1].Split(',');
					for (int j = 0; j < Spots.Length; j++)
					{
						Spots[j] = Array.IndexOf(array6, ClockSpot.All[j].Id) >= 0;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 讀取設定失敗：" + ex.Message));
		}
	}

	private static void Save(string modId)
	{
		try
		{
			string text = "";
			for (int i = 0; i < Spots.Length; i++)
			{
				if (Spots[i])
				{
					text = text + ((text.Length > 0) ? "," : "") + ClockSpot.All[i].Id;
				}
			}
			string text2 = "hour12=" + (Hour12 ? 1 : 0) + "\nseconds=" + (SecondsBar ? 1 : 0) + "\nlang=" + Language + "\ndates=" + string.Join(",", Array.ConvertAll(DateMode, (int m) => m.ToString())) + "\nspots=" + text + "\nframes=" + FrameList() + "\n";
			ModHelper.WriteModDataFileText(modId, "settings.txt", text2);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 儲存設定失敗：" + ex.Message));
		}
	}

	private static string FrameList()
	{
		string text = "";
		ClockSpot[] all = ClockSpot.All;
		foreach (ClockSpot clockSpot in all)
		{
			if (clockSpot.Custom)
			{
				string text2 = text;
				text = text2 + ((text.Length > 0) ? "," : "") + clockSpot.Id + ":" + (clockSpot.Color & 0xFFFFFF).ToString("X6");
			}
		}
		return text;
	}

	public static void SetFrameColor(int index, uint? color)
	{
		if (index >= 0 && index < ClockSpot.All.Length)
		{
			if (color.HasValue)
			{
				ClockSpot.All[index].SetColor(color.Value);
			}
			else
			{
				ClockSpot.All[index].ResetColor();
			}
			if (_modId != null)
			{
				Save(_modId);
			}
		}
	}

	public static void RegisterOptions(string modId)
	{
		try
		{
			ModHelper.AddGameOptionSection(modId, "clock", (Func<string>)(() => T("現實時鐘", "现实时钟", "Real Time Clock")));
			ShowTitleNote(modId);
			ModHelper.AddGameOptionDropdown(modId, "clock", "language", (Func<string>)(() => "語言 / Language"), (Func<IList<string>>)(() => new string[4]
			{
				T("跟遊戲一樣", "跟游戏一样", "Same as game"),
				"繁體中文",
				"简体中文",
				"English"
			}), (Func<int>)(() => Language), (Action<int>)delegate(int v)
			{
				if (v >= 0 && v <= 3 && Language != v)
				{
					Language = v;
					Save(modId);
					_reopenOptions = true;
				}
			}, (Func<string>)(() => T("時鐘選項和鬧鐘視窗的文字語言。", "时钟选项和闹钟窗口的文字语言。", "Language for the clock options and alarm window.")));
			for (int num = 0; num < Spots.Length; num++)
			{
				int index = num;
				ModHelper.AddGameOptionDropdown(modId, "clock", SpotOptionId(num), (Func<string>)(() => SpotName(index)), (Func<IList<string>>)ClockChoices, (Func<int>)(() => Spots[index] ? (DateMode[index] + 1) : 0), (Action<int>)delegate(int v)
				{
					SetClock(modId, index, v);
				}, (Func<string>)SpotTooltip);
			}
			ModHelper.AddGameOptionToggle(modId, "clock", "hour12", (Func<string>)(() => T("12 小時制", "12 小时制", "12-hour clock")), (Func<bool>)(() => Hour12), (Action<bool>)delegate(bool v)
			{
				if (Hour12 != v)
				{
					Hour12 = v;
					Save(modId);
				}
			}, (Func<string>)null);
			ModHelper.AddGameOptionToggle(modId, "clock", "seconds", (Func<string>)(() => T("顯示秒數進度條", "显示秒数进度条", "Seconds progress bar")), (Func<bool>)(() => SecondsBar), (Action<bool>)delegate(bool v)
			{
				if (SecondsBar != v)
				{
					SecondsBar = v;
					Save(modId);
				}
			}, (Func<string>)null);
			ClockAlarm.RegisterOptions(modId, "clock");
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 加入設定選項失敗：" + ex.Message));
		}
	}

	public static void ReopenOptionsIfNeeded()
	{
		if (!_reopenOptions)
		{
			return;
		}
		_reopenOptions = false;
		try
		{
			GameOptionUIManager instance = GameOptionUIManager.Instance;
			if (!((Object)(object)instance == (Object)null) && instance.IsOpen)
			{
				instance.CloseUI();
				instance.OpenUI();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 重開設定視窗失敗：" + ex.Message));
		}
	}

	public static void RemoveOptions(string modId)
	{
		try
		{
			ModHelper.RemoveGameOptions(modId);
		}
		catch (Exception)
		{
		}
	}

	private static string SpotOptionId(int index)
	{
		return "clock_" + ClockSpot.All[index].Id;
	}

	private static void SetClock(string modId, int index, int v)
	{
		if (v >= 0 && v <= 3)
		{
			bool flag = v > 0;
			int num = (flag ? (v - 1) : DateMode[index]);
			if (Spots[index] != flag || DateMode[index] != num)
			{
				Spots[index] = flag;
				DateMode[index] = num;
				Save(modId);
			}
		}
	}

	internal static string SpotName(int index)
	{
		return ClockSpot.All[index].Id switch
		{
			"tv" => T("電視下方", "电视下方", "Under the TV"), 
			"monitor" => T("左上螢幕下方", "左上屏幕下方", "Under the top-left screen"), 
			"desk" => T("桌上（平板前）", "桌上（平板前）", "On the desk (by the tablet)"), 
			"panel" => T("桌子按鈕旁", "桌子按钮旁", "Next to the desk buttons"), 
			_ => ClockSpot.All[index].Id, 
		};
	}

	private static IList<string> ClockChoices()
	{
		return new string[4]
		{
			T("不裝", "不装", "None"),
			T("只有時間", "只有时间", "Time only"),
			T("輪流顯示日期", "轮流显示日期", "Alternate with date"),
			T("固定顯示日期", "固定显示日期", "Always date")
		};
	}

	private static void ShowTitleNote(string modId)
	{
		foreach (Section section in GameOptionRegistry.Sections)
		{
			if (!(section.source != modId))
			{
				section.note = () => Title(SpotCount(modId));
				section.noteVisible = (IPendingValues pending) => SpotCount(modId) > 0;
			}
		}
	}

	private static int SpotCount(string modId)
	{
		GameOptionUIManager val = null;
		try
		{
			val = GameOptionUIManager.Instance;
		}
		catch (Exception)
		{
		}
		int num = 0;
		for (int i = 0; i < Spots.Length; i++)
		{
			bool flag = Spots[i];
			try
			{
				if ((Object)(object)val != (Object)null && val.IsOpen)
				{
					flag = val.GetIndex(ModHelper.GameOptionId(modId, SpotOptionId(i))) > 0;
				}
			}
			catch (Exception)
			{
			}
			if (flag)
			{
				num++;
			}
		}
		return num;
	}

	private static string Title(int count)
	{
		if (count <= 0)
		{
			return "";
		}
		string text = ((count >= 4) ? T("時間管理大師", "时间管理大师", "Time Management Master") : (count switch
		{
			2 => T("時間管理好手", "时间管理好手", "Time Management Adept"), 
			3 => T("時間管理達人", "时间管理达人", "Time Management Expert"), 
			_ => T("時間管理學徒", "时间管理学徒", "Time Management Apprentice"), 
		}));
		return text + T("（裝了 " + count + " 個時鐘）", "（装了 " + count + " 个时钟）", " (" + count + ((count == 1) ? " clock)" : " clocks)"));
	}

	private static string SpotTooltip()
	{
		return T("輪流：每 20 秒有 5 秒顯示「月/日」。固定：一直顯示「月/日」。", "轮流：每 20 秒有 5 秒显示「月/日」。固定：一直显示「月/日」。", "Alternate: month/day for 5 of every 20 seconds. Always: month/day all the time.");
	}

	public static string T(string zhHant, string zhHans, string en)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (Language == 1)
		{
			return zhHant;
		}
		if (Language == 2)
		{
			return zhHans;
		}
		if (Language == 3)
		{
			return en;
		}
		string text = "";
		try
		{
			Locale currentLocale = ModHelper.GetCurrentLocale();
			if ((Object)(object)currentLocale != (Object)null)
			{
				LocaleIdentifier identifier = currentLocale.Identifier;
				text = identifier.Code ?? "";
			}
		}
		catch (Exception)
		{
		}
		text = text.ToLowerInvariant();
		if (text.StartsWith("zh"))
		{
			return (text.Contains("hans") || text.Contains("cn") || text.Contains("sg")) ? zhHans : zhHant;
		}
		return (text.Length == 0) ? zhHant : en;
	}
}
