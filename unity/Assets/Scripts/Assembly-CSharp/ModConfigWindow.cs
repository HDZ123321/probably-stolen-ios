using System;
using System.Globalization;
using UnityEngine;

public static class ModConfigWindow
{
	public const string WINDOW_ID_PREFIX = "mod_config:";

	private const float SLIDER_WIDTH = 224f;

	private const float FIELD_WIDTH = 245f;

	private const float BUTTON_WIDTH = 220f;

	private const float SECTION_GAP = 12f;

	private const int SEPARATOR_PADDING = 2;

	private const string TOOLTIP_LINK_PREFIX = "modcfg:";

	public static CustomUIWindow Open_Orig(LoadedMod mod)
	{
		if (mod == null)
		{
			return null;
		}
		ModConfig config = ModConfig.Find(mod.Manifest.ID);
		if (config == null || !config.HasEntries)
		{
			UnityEngine.Debug.Log("[ModConfig] '" + mod.Manifest.ID + "' has no configuration entries");
			return null;
		}
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null)
		{
			Debug.LogError("[ModConfig] No CustomUIManager in the scene, cannot open the configuration panel");
			return null;
		}
		bool flag = StoreUIManager.Instance != null;
		string layerId = (flag ? "meta" : "menu");
		CustomUIWindow window = null;
		CustomUIBuilder customUIBuilder = instance.CreateWindow("mod_config:" + mod.Manifest.ID, RandomPortraitLibrary.PortraitText.ModTitle(mod.Manifest), layerId, instance.optionUIPrefab).SetCloseOnEscape(!flag);
		customUIBuilder.BeginScrollFlexible();
		foreach (string section in config.Sections)
		{
			customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
			customUIBuilder.AddHeader(section, "section_" + section);
			customUIBuilder.End();
			customUIBuilder.AddSeparator(null, 2);
			foreach (ConfigEntry entry in config.Entries)
			{
				if (entry.Section == section)
				{
					BuildEntry(customUIBuilder, config, entry);
				}
			}
			customUIBuilder.AddSpace(12f);
		}
		customUIBuilder.End();
		customUIBuilder.AddSeparator(null, 2);
		customUIBuilder.BeginRow(12f, TextAnchor.MiddleCenter);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.AddButton(LocHelper.GetLocalizedUI("ui_modcfg_reset"), () =>
		{
			ResetWidgets(window, config);
		}, "reset");
		customUIBuilder.Last.SetFixedWidth(220f);
		customUIBuilder.AddButton(LocHelper.GetLocalizedMainMenu("option_apply"), () =>
		{
			Apply(window, config);
		}, "apply");
		customUIBuilder.Last.SetFixedWidth(220f);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.End();
		customUIBuilder.BeginRow(0f, TextAnchor.MiddleCenter);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.AddWarning(LocHelper.GetLocalizedUI("ui_mods_restart_note"), "restart_note");
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.End();
		window = customUIBuilder.Show();
		window.Get("restart_note")?.SetVisible(visible: false);
		return window;
	}

	public static CustomUIWindow Open(LoadedMod mod)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[1];
		__args[0] = mod;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(ModConfigWindow), "Open", 1, new System.Type[] { typeof(LoadedMod) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, null, __args, ref __result, true, ref __state))
		{
			try
			{
				__result = Open_Orig((LoadedMod)__args[0]);
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, null, __args, ref __result, true, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, null);
		return (CustomUIWindow)__result;
	}

	private static void BuildEntry_Orig(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
	{
		string text = Safe(entry.Label, entry.Key);
		if (entry.Tooltip != null)
		{
			string text2 = "modcfg:" + config.ModId + ":" + entry.Key;
			TMPIconHover.CustomLinks[text2] = entry.Tooltip;
			text = text + " <link=\"" + text2 + "\"><sprite name=\"info\" tint=1></link>";
		}
		b.BeginRow(4f, TextAnchor.MiddleLeft);
		b.AddLabel(text, "label_" + entry.Key);
		b.AddFlexibleSpace();
		Type valueType = entry.ValueType;
		object boxedValue = entry.BoxedValue;
		if (valueType == typeof(bool))
		{
			b.AddToggle("", (bool)boxedValue, null, entry.Key);
		}
		else if (IsNumber(valueType) && entry.HasRange)
		{
			b.AddSlider(entry.Min, entry.Max, Convert.ToSingle(boxedValue, CultureInfo.InvariantCulture), null, valueType == typeof(int), entry.Key);
			b.Last.SetFixedWidth(224f);
		}
		else if (entry.Choices != null && entry.Choices.Length != 0)
		{
			b.AddDropdown(entry.Choices, Mathf.Max(0, Array.IndexOf(entry.Choices, ConfigEntry.Format(boxedValue))), null, entry.Key);
			b.Last.SetFixedWidth(245f);
		}
		else
		{
			b.AddInput("", ConfigEntry.Format(boxedValue), null, entry.Key);
			b.Last.SetFixedWidth(245f);
		}
		b.End();
	}

	private static void BuildEntry(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[3];
		__args[0] = b;
		__args[1] = config;
		__args[2] = entry;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(ModConfigWindow), "BuildEntry", 3, new System.Type[] { typeof(CustomUIBuilder), typeof(ModConfig), typeof(ConfigEntry) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, null, __args, ref __result, false, ref __state))
		{
			try
			{
				BuildEntry_Orig((CustomUIBuilder)__args[0], (ModConfig)__args[1], (ConfigEntry)__args[2]);
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, false, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, null, __args, ref __result, false, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, false, ref __state, null);
	}

	private static bool IsNumber(Type type)
	{
		if (!(type == typeof(int)))
		{
			return type == typeof(float);
		}
		return true;
	}

	private static object ReadWidget_Orig(ConfigEntry entry, CustomUIElement element)
	{
		Type valueType = entry.ValueType;
		if (valueType == typeof(bool))
		{
			return element.GetBool();
		}
		if (IsNumber(valueType) && entry.HasRange)
		{
			float num = element.GetFloat();
			if (!(valueType == typeof(int)))
			{
				return num;
			}
			return Mathf.RoundToInt(num);
		}
		if (entry.Choices != null && entry.Choices.Length != 0)
		{
			int index = element.GetIndex();
			if (index < 0 || index >= entry.Choices.Length)
			{
				return null;
			}
			if (!valueType.IsEnum)
			{
				return entry.Choices[index];
			}
			return Enum.Parse(valueType, entry.Choices[index]);
		}
		string text = element.GetString();
		if (valueType == typeof(int))
		{
			if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				return null;
			}
			return result;
		}
		if (valueType == typeof(float))
		{
			if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
			{
				return null;
			}
			return result2;
		}
		return text;
	}

	private static object ReadWidget(ConfigEntry entry, CustomUIElement element)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[2];
		__args[0] = entry;
		__args[1] = element;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(ModConfigWindow), "ReadWidget", 2, new System.Type[] { typeof(ConfigEntry), typeof(CustomUIElement) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, null, __args, ref __result, true, ref __state))
		{
			try
			{
				__result = ReadWidget_Orig((ConfigEntry)__args[0], (CustomUIElement)__args[1]);
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, null, __args, ref __result, true, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, null);
		return (object)__result;
	}

	private static void WriteWidget_Orig(ConfigEntry entry, CustomUIElement element, object value)
	{
		Type valueType = entry.ValueType;
		if (valueType == typeof(bool))
		{
			element.SetBool((bool)value);
		}
		else if (IsNumber(valueType) && entry.HasRange)
		{
			element.SetFloat(Convert.ToSingle(value, CultureInfo.InvariantCulture));
		}
		else if (entry.Choices != null && entry.Choices.Length != 0)
		{
			element.SetIndex(Mathf.Max(0, Array.IndexOf(entry.Choices, ConfigEntry.Format(value))));
		}
		else
		{
			element.SetString(ConfigEntry.Format(value));
		}
	}

	private static void WriteWidget(ConfigEntry entry, CustomUIElement element, object value)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[3];
		__args[0] = entry;
		__args[1] = element;
		__args[2] = value;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(ModConfigWindow), "WriteWidget", 3, new System.Type[] { typeof(ConfigEntry), typeof(CustomUIElement), typeof(object) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, null, __args, ref __result, false, ref __state))
		{
			try
			{
				WriteWidget_Orig((ConfigEntry)__args[0], (CustomUIElement)__args[1], (object)__args[2]);
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, false, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, null, __args, ref __result, false, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, false, ref __state, null);
	}

	private static void Apply(CustomUIWindow window, ModConfig config)
	{
		if (window == null || !window.IsAlive)
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		foreach (ConfigEntry entry in config.Entries)
		{
			CustomUIElement customUIElement = window.Get(entry.Key);
			if (customUIElement == null || !customUIElement.IsAlive)
			{
				continue;
			}
			object obj = ReadWidget(entry, customUIElement);
			if (obj == null)
			{
				WriteWidget(entry, customUIElement, entry.BoxedValue);
			}
			else if (entry.ApplyBoxed(obj))
			{
				flag = true;
				if (entry.RequiresRestart)
				{
					flag2 = true;
				}
				WriteWidget(entry, customUIElement, entry.BoxedValue);
			}
		}
		if (flag)
		{
			config.Save();
			ModHook.FireOnModConfigApplied(config.ModId);
		}
		if (flag2)
		{
			window.Get("restart_note")?.SetVisible(visible: true);
		}
	}

	private static void ResetWidgets(CustomUIWindow window, ModConfig config)
	{
		if (window == null || !window.IsAlive)
		{
			return;
		}
		foreach (ConfigEntry entry in config.Entries)
		{
			CustomUIElement customUIElement = window.Get(entry.Key);
			if (customUIElement != null && customUIElement.IsAlive)
			{
				WriteWidget(entry, customUIElement, entry.BoxedDefault);
			}
		}
	}

	private static T Safe<T>(Func<T> getter, T fallback)
	{
		if (getter == null)
		{
			return fallback;
		}
		try
		{
			return getter();
		}
		catch (Exception arg)
		{
			Debug.LogError($"[ModConfig] Label or tooltip callback threw: {arg}");
			return fallback;
		}
	}
}
