using System;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class ModManagerSettings
{
	public const string SectionList = "list";

	private const string HotkeyFile = "settings.txt";

	private const string HotkeyPrefix = "hotkey=";

	private static ModConfig config;

	private static ConfigEntry<bool> showDisabled;

	private static ConfigEntry<bool> showWorkshop;

	private static ConfigEntry<bool> verbose;

	private static ConfigEntry<int> maxFindings;

	private static KeyCode hotkey = (KeyCode)291;

	private static bool hotkeyLoaded;

	public static KeyCode Hotkey
	{
		get
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			EnsureHotkey();
			return hotkey;
		}
		set
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			hotkey = value;
			hotkeyLoaded = true;
			WriteHotkey();
		}
	}

	public static bool ShowDisabled
	{
		get
		{
			if (showDisabled != null)
			{
				return showDisabled.Value;
			}
			return true;
		}
	}

	public static bool ShowWorkshop
	{
		get
		{
			if (showWorkshop != null)
			{
				return showWorkshop.Value;
			}
			return true;
		}
	}

	public static int MaxFindings
	{
		get
		{
			if (maxFindings == null)
			{
				return 6;
			}
			return maxFindings.Value;
		}
	}

	public static bool VerboseDetail
	{
		get
		{
			if (verbose != null)
			{
				return verbose.Value;
			}
			return true;
		}
	}

	public static ModConfig Config => config;

	public static void Load(ModLog log)
	{
		try
		{
			config = ModConfig.For("modmanager");
			showDisabled = config.Define("show_disabled", true, "list", (Func<string>)(() => ModManagerPanel.L("option_show_disabled")), (Func<string>)(() => ModManagerPanel.L("option_show_disabled_tip")), false);
			showWorkshop = config.Define("show_workshop", true, "list", (Func<string>)(() => ModManagerPanel.L("option_show_workshop")), (Func<string>)(() => ModManagerPanel.L("option_show_workshop_tip")), false);
			verbose = config.Define("verbose_detail", true, "list", (Func<string>)(() => ModManagerPanel.L("option_verbose")), (Func<string>)(() => ModManagerPanel.L("option_verbose_tip")), false);
			maxFindings = config.Define("max_findings", 6, "list", (Func<string>)(() => ModManagerPanel.L("option_max_findings")), (int?)1, (int?)40, (Func<string>)(() => ModManagerPanel.L("option_max_findings_tip")), false);
		}
		catch (Exception ex)
		{
			if (log != null)
			{
				log.Error((object)("could not load settings: " + ex.Message));
			}
		}
		EnsureHotkey();
	}

	public static void Save(ModLog log)
	{
		if (config == null)
		{
			return;
		}
		try
		{
			config.Save();
		}
		catch (Exception ex)
		{
			if (log != null)
			{
				log.Error((object)("could not save settings: " + ex.Message));
			}
		}
	}

	private static void EnsureHotkey()
	{
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		if (hotkeyLoaded)
		{
			return;
		}
		hotkeyLoaded = true;
		string text = HotkeyPath();
		if (text == null || !File.Exists(text))
		{
			return;
		}
		try
		{
			string[] array = File.ReadAllLines(text);
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = array[i].Trim();
				if (text2.Length > "hotkey=".Length && text2.StartsWith("hotkey=", StringComparison.OrdinalIgnoreCase))
				{
					if (int.TryParse(text2.Substring("hotkey=".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && Enum.IsDefined(typeof(KeyCode), result))
					{
						hotkey = (KeyCode)result;
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[ModManager] could not read the hotkey: " + ex.Message));
		}
	}

	private static void WriteHotkey()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected I4, but got Unknown
		string text = HotkeyPath();
		if (text == null)
		{
			return;
		}
		try
		{
			File.WriteAllText(text, "hotkey=" + ((int)hotkey).ToString(CultureInfo.InvariantCulture) + Environment.NewLine);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[ModManager] could not write the hotkey: " + ex.Message));
		}
	}

	private static string HotkeyPath()
	{
		try
		{
			string modDataFolder = ModHelper.GetModDataFolder("modmanager");
			if (string.IsNullOrEmpty(modDataFolder))
			{
				return null;
			}
			System.IO.Directory.CreateDirectory(modDataFolder);
			return Path.Combine(modDataFolder, "settings.txt");
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[ModManager] no data folder for settings: " + ex.Message));
			return null;
		}
	}
}
