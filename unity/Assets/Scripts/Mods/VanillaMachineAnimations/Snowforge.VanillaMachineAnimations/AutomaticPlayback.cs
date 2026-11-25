using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal static class AutomaticPlayback
{
	private const string SettingKey = "automatic_playback";

	private const string IgnoreModuleOnlyKey = "ignore_module_only";

	private const string CheckPowerKey = "check_power";

	private const string LowFrameRateKey = "low_frame_rate";

	private const string IgnoreCageDurabilityKey = "ignore_cage_durability";

	internal const string Section = "Playback";

	private const string Contents = "contents";

	private const string Vanilla = "vanilla";

	private const string NativeSprite = "native_sprite";

	private static ConfigEntry<string> setting;

	private static ConfigEntry<bool> ignoreModuleOnly;

	private static ConfigEntry<bool> checkPower;

	private static ConfigEntry<bool> lowFrameRate;

	private static ConfigEntry<bool> ignoreCageDurability;

	internal static AutomaticRule Rule
	{
		get
		{
			string text = setting?.Value;
			if (!(text == "vanilla"))
			{
				if (text == "native_sprite")
				{
					return AutomaticRule.NativeSprite;
				}
				return AutomaticRule.Contents;
			}
			return AutomaticRule.Vanilla;
		}
	}

	internal static bool IgnoreModuleOnly => ignoreModuleOnly?.Value ?? true;

	internal static bool CheckPower => checkPower?.Value ?? true;

	internal static bool LowFrameRate => lowFrameRate?.Value ?? false;

	internal static bool IgnoreCageDurability => ignoreCageDurability?.Value ?? true;

	internal static bool ObserveGameActivity
	{
		get
		{
			if (VanillaMachineAnimationsMod.Active)
			{
				return Rule == AutomaticRule.Vanilla;
			}
			return false;
		}
	}

	internal static void RegisterSettings()
	{
		if (setting == null)
		{
			ModConfig config = ModHelper.GetConfig("sfi.vanillamachineanimations");
			setting = config.Define("automatic_playback", "contents", "Playback", (Func<string>)(() => Text("automatic_rule", "Automatic mode")), new string[3] { "contents", "vanilla", "native_sprite" }, (Func<string>)null, false);
			setting.OnChanged += delegate
			{
				MachinePlayback.ResetAutomaticState();
			};
			ignoreModuleOnly = config.Define("ignore_module_only", true, "Playback", (Func<string>)(() => Text("ignore_module_only", "Ignore modules alone")), (Func<string>)(() => Text("ignore_module_only_help", "An installed module alone does not count as running in Automatic mode.")), false);
			ignoreModuleOnly.OnChanged += delegate
			{
				MachinePlayback.RefreshAutomaticEligibility();
			};
			checkPower = config.Define("check_power", true, "Playback", (Func<string>)(() => Text("check_power", "Check power and battery charge")), (Func<string>)(() => Text("check_power_help", "In Automatic mode, machines that need power show the game sprite when power is unavailable or insufficient.")), false);
			checkPower.OnChanged += delegate
			{
				MachinePlayback.RefreshAutomaticEligibility();
			};
			lowFrameRate = config.Define("low_frame_rate", false, "Playback", (Func<string>)(() => Text("low_frame_rate", "Low frame rate mode")), (Func<string>)(() => Text("low_frame_rate_help", "Plays every other animation frame at the original cycle speed and limits animation refresh to 30 updates per second.")), false);
			lowFrameRate.OnChanged += delegate
			{
				MachinePlayback.RefreshAnimationRate();
			};
			ignoreCageDurability = config.Define("ignore_cage_durability", true, "Playback", (Func<string>)(() => Text("ignore_cage_durability", "Cage durability does not affect animation")), (Func<string>)(() => Text("ignore_cage_durability_help", "Allows Automatic playback at zero cage durability. Does not change durability or husbandry mechanics.")), false);
			ignoreCageDurability.OnChanged += delegate
			{
				MachinePlayback.RefreshAutomaticEligibility();
			};
		}
	}

	internal static void LocalizeSettings(CustomUIWindow window)
	{
		ScriptFontSwap.Apply(window.Get("section_Playback")?.text, Text("playback_section", "Playback"));
		CustomUIElement val = window.Get("label_automatic_playback");
		if ((Object)(object)val?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val.text, val.GetText());
		}
		CustomUIElement val2 = window.Get("label_ignore_module_only");
		if ((Object)(object)val2?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val2.text, val2.GetText());
		}
		CustomUIElement val3 = window.Get("label_check_power");
		if ((Object)(object)val3?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val3.text, val3.GetText());
		}
		CustomUIElement val4 = window.Get("label_low_frame_rate");
		if ((Object)(object)val4?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val4.text, val4.GetText());
		}
		CustomUIElement val5 = window.Get("label_ignore_cage_durability");
		if ((Object)(object)val5?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val5.text, val5.GetText());
		}
		CustomUIElement val6 = window.Get("automatic_playback");
		if (val6 != null)
		{
			int index = val6.GetIndex();
			val6.SetOptions((IList<string>)new string[3]
			{
				Text("automatic_contents", "Items in work slots"),
				Text("automatic_vanilla", "Vanilla operating logic"),
				Text("automatic_sprite", "Follow vanilla sprite changes")
			});
			val6.SetIndex(index, false);
		}
	}

	internal static string HintFor(string machineId)
	{
		if (Rule == AutomaticRule.NativeSprite)
		{
			return Text("automatic_sprite_help", "Follows vanilla sprite states; otherwise uses default automatic rules");
		}
		bool flag;
		switch (machineId)
		{
		case "wine_rack":
			return Text("mode_auto_wine_rack", "Animates when the bottle rack is full");
		case "recharger":
			return Text("mode_auto_recharger", "Animates when all bays hold fully charged batteries");
		case "powerblock":
		case "security_alarm":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag || Rule == AutomaticRule.Vanilla)
		{
			return Text("automatic_vanilla_help", "Follows the machine's operating state");
		}
		if (!IgnoreModuleOnly)
		{
			return Text("mode_auto_modules_help", "Items or modules trigger animation");
		}
		return Text("mode_auto_help", "Animates when work slots contain items");
	}

	private static string Text(string key, string fallback)
	{
		return VanillaMachineAnimationsMod.Text(key, fallback);
	}
}
