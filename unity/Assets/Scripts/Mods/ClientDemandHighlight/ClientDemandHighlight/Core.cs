using System;
using System.Collections.Generic;
using System.Reflection;
using ClientDemandHighlight.Extensions.DemandLine;
using HarmonyLib;
using UnityEngine;

namespace ClientDemandHighlight;

public sealed class Core : IMod
{
	public const string ModId = "hollow.clientdemandhighlight";

	private const string HarmonyId = "mod.hollow.clientdemandhighlight";

	private static Harmony? _harmony;

	private static GameObject? _tickerGo;

	private static bool _on = true;

	private static KeyCode _appliedKey = (KeyCode)0;

	private static readonly HashSet<string> SaidWarnings = new HashSet<string>();

	internal static bool IsOn => _on;

	public void Init(ModManifest manifest)
	{
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		string modId = ((manifest != null && !string.IsNullOrEmpty(manifest.ID)) ? manifest.ID : "hollow.clientdemandhighlight");
		Log.Bind(manifest);
		Config.Init(modId);
		int num = PatchAll();
		StartTicker();
		string text = ((manifest != null) ? manifest.ModVersion : "?");
		string text2 = "?";
		try
		{
			text2 = typeof(Core).Assembly.GetName().Version?.ToString(3) ?? "?";
		}
		catch
		{
		}
		Log.Msg("客户需求高亮 v" + text + "（DLL " + text2 + "）已加载，补丁 " + num + "/4 个，按 " + ((object)Config.ToggleKey/*cast due to constrained. prefix*/).ToString() + " 开关。");
	}

	public void OnEnable()
	{
		StartTicker();
	}

	public void OnDisable()
	{
		try
		{
			BorderPainter.Shutdown();
		}
		catch
		{
		}
		try
		{
			Harmony? harmony = _harmony;
			if (harmony != null)
			{
				harmony.UnpatchAll("mod.hollow.clientdemandhighlight");
			}
		}
		catch
		{
		}
		_harmony = null;
		try
		{
			if ((Object)(object)_tickerGo != (Object)null)
			{
				Object.Destroy((Object)(object)_tickerGo);
			}
		}
		catch
		{
		}
		_tickerGo = null;
	}

	private static int PatchAll()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Expected O, but got Unknown
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected O, but got Unknown
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Expected O, but got Unknown
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Expected O, but got Unknown
		int num = 0;
		try
		{
			_harmony = new Harmony("mod.hollow.clientdemandhighlight");
			try
			{
				_harmony.UnpatchAll("mod.hollow.clientdemandhighlight");
			}
			catch
			{
			}
			MethodInfo methodInfo = AccessTools.Method(typeof(ItemOutlinePatch), "Postfix", (Type[])null, (Type[])null);
			if (methodInfo == null)
			{
				Log.Error("找不到补丁体 ItemOutlinePatch.Postfix，框线不会工作。");
				return 0;
			}
			num += PatchOne(AccessTools.Method(typeof(GameItemElement), "Validate", (Type[])null, (Type[])null), "Validate", new HarmonyMethod(methodInfo));
			num += PatchOne(AccessTools.Method(typeof(GameItemElement), "UpdateRectTransform", (Type[])null, (Type[])null), "UpdateRectTransform", new HarmonyMethod(methodInfo));
			num += PatchOne(AccessTools.Method(typeof(GameItemElement), "RotCW", (Type[])null, (Type[])null), "RotCW", new HarmonyMethod(methodInfo));
			num += PatchOne(AccessTools.Method(typeof(GameItemElement), "RotCCW", (Type[])null, (Type[])null), "RotCCW", new HarmonyMethod(methodInfo));
		}
		catch (Exception ex)
		{
			Log.Error("初始化 Harmony 失败，框线不会工作：" + ex.GetType().Name + " - " + ex.Message);
		}
		return num;
	}

	private static int PatchOne(MethodInfo? target, string name, HarmonyMethod postfix)
	{
		if (target == null)
		{
			Log.Warn("找不到 GameItemElement." + name + "，该挂钩点跳过（其余照常）。");
			return 0;
		}
		try
		{
			_harmony.Patch((MethodBase)target, (HarmonyMethod)null, postfix, (HarmonyMethod)null, (HarmonyMethod)null);
			return 1;
		}
		catch (Exception ex)
		{
			Log.Error("挂钩 GameItemElement." + name + " 失败（已隔离，其余照常）：" + ex.GetType().Name + " - " + ex.Message);
			return 0;
		}
	}

	private static void StartTicker()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		if ((Object)(object)_tickerGo != (Object)null)
		{
			return;
		}
		try
		{
			_tickerGo = new GameObject("ClientDemandHighlight.Ticker");
			_tickerGo.AddComponent<Ticker>();
		}
		catch (Exception ex)
		{
			Log.Error("创建每帧驱动器失败，热键与框线刷新都不可用：" + ex.GetType().Name + " - " + ex.Message);
		}
	}

	internal static void Tick()
	{
		try
		{
			PollHotkey();
		}
		catch (Exception ex)
		{
			WarnOnce("处理热键异常", ex);
		}
		try
		{
			BorderPainter.Tick();
		}
		catch (Exception ex2)
		{
			WarnOnce("刷新节拍异常", ex2);
		}
	}

	private unsafe static void PollHotkey()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		if (KeyBindHelper.SuppressHotkeys)
		{
			return;
		}
		KeyCode toggleKey = Config.ToggleKey;
		if (toggleKey != _appliedKey)
		{
			if ((int)_appliedKey != 0)
			{
				Log.Msg("热键已改为 " + ((object)(*(KeyCode*)(&toggleKey))/*cast due to constrained. prefix*/).ToString() + "。");
			}
			_appliedKey = toggleKey;
		}
		if (MInput.GetKeyDown(toggleKey))
		{
			Toggle();
		}
	}

	private static void Toggle()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		_on = !_on;
		Log.Msg("需求高亮已" + (_on ? "开启" : "关闭") + "（" + ((object)Config.ToggleKey/*cast due to constrained. prefix*/).ToString() + "）。");
		BorderPainter.ForceRefresh(_on);
		NotifyToggle();
	}

	private static void NotifyToggle()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ReputationUIManager instance = ReputationUIManager.Instance;
			if (!((Object)(object)instance == (Object)null))
			{
				string text = KeyBindHelper.KeyName(Config.ToggleKey);
				instance.Notify(_on ? Lang.T("需求高亮(" + text + ")：已开启", "Demand Highlight(" + text + "): ON") : Lang.T("需求高亮(" + text + ")：已关闭", "Demand Highlight(" + text + "): OFF"), "default");
			}
		}
		catch (Exception ex)
		{
			Problem("弹出热键提示失败", ex);
		}
	}

	internal static void Problem(string message)
	{
		WarnOnce(message, null);
	}

	internal static void Problem(string message, Exception ex)
	{
		WarnOnce(message, ex);
	}

	internal static void WarnOnce(string head, Exception? ex)
	{
		lock (SaidWarnings)
		{
			if (!SaidWarnings.Add(head))
			{
				return;
			}
		}
		string text = ((ex == null) ? string.Empty : ("：" + ex.GetType().Name + " - " + ex.Message));
		Log.Warn(head + text + "（本条只报一次，不影响游戏本体）。");
	}
}
