using System;
using System.Linq;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SettingsRuntime
{
	private static ConfigEntry<bool>? _batch;

	private static ConfigEntry<bool>? _preserve;

	private static ConfigEntry<bool>? _menuTop;

	private static ConfigEntry<bool>? _notifications;

	private static ConfigEntry<bool>? _defaultOrientation;

	private static ConfigEntry<bool>? _autoInsert;

	private static ConfigEntry<bool>? _insertStatus;

	private static ConfigEntry<bool>? _afterInsert;

	private static ConfigEntry<bool>? _afterInsertContainers;

	private static ConfigEntry<bool>? _afterInsertInventory;

	private static ConfigEntry<bool>? _releaseNotices;

	private static ConfigEntry<bool>? _fixedPlacement;

	private static ConfigEntry<string>? _scope;

	private static ConfigEntry<string>? _mode;

	private static ConfigEntry<bool>? _closedAutoInsert;

	private static ConfigEntry<bool>? _contentRouting;

	private static ConfigEntry<bool>? _referenceTabNames;

	internal const string AutoInsertMigrationFile = "settings-auto-insert-opt-in-v1.txt";

	internal const string TabNamesOptInMigrationFile = "settings-tab-names-opt-in-v1.txt";

	internal static UnifiedSettingsGui? Gui { get; private set; }

	internal static ModConfig? Config { get; private set; }

	internal static bool ShortcutPreserve => _mode?.Value == "Preserve";

	internal static ArrangeShortcutScope ShortcutScope
	{
		get
		{
			if (!(_scope?.Value == "UnderMouse"))
			{
				return ArrangeShortcutScope.AllOpen;
			}
			return ArrangeShortcutScope.UnderMouse;
		}
	}

	internal static bool ShowSmartInsertStatus => _insertStatus?.Value ?? true;

	internal static bool ArrangeAfterInsert
	{
		get
		{
			ConfigEntry<bool>? afterInsert = _afterInsert;
			if (afterInsert != null && afterInsert.Value)
			{
				return StartupCompatibility.Available(CompatFeature.AfterInsert);
			}
			return false;
		}
	}

	internal static bool AfterInsertContainers => PostInsertScopes.Definitions.Any(delegate(PostInsertScopes.Definition d)
	{
		string key = d.Key;
		return ((!(key == "inventory") && !(key == "showcase")) || 1 == 0) && PostInsertScopes.Enabled(d.Key);
	});

	internal static bool AfterInsertInventory => PostInsertScopes.Enabled("inventory");

	internal static bool FixedPlacement
	{
		get
		{
			ConfigEntry<bool>? fixedPlacement = _fixedPlacement;
			if (fixedPlacement != null && fixedPlacement.Value)
			{
				return StartupCompatibility.Available(CompatFeature.AltPlacement);
			}
			return false;
		}
	}

	internal static bool ContentRoutingAvailable => StartupCompatibility.Available(CompatFeature.ContentRouting);

	internal static bool RouteByContents
	{
		get
		{
			ConfigEntry<bool>? contentRouting = _contentRouting;
			if (contentRouting != null && contentRouting.Value)
			{
				return ContentRoutingAvailable;
			}
			return false;
		}
	}

	internal static string ContentRoutingCaption
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Choose storage tabs by contents";
				}
				return "放入仓库时按内容选页";
			}
			return "Выбирать вкладку по содержимому";
		}
	}

	internal static string ContentRoutingHint
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Prefer tabs with the same item, then similar categories; otherwise follow the game's rules.";
				}
				return "优先放到已经有同种物品的页，其次放到品类最接近的页；都不合适时按原版规则。";
			}
			return "Сначала вкладки с тем же предметом, затем с похожими категориями. Иначе — по правилам игры.";
		}
	}

	internal static bool ReferenceTabNames => _referenceTabNames?.Value ?? false;

	internal static string ReferenceTabNamesCaption
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Use tab names";
				}
				return "参考标签页名字";
			}
			return "Учитывать названия вкладок";
		}
	}

	internal static string ReferenceTabNamesHint
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Use tab names as a guide: for example, food goes to a tab named “Food” first.";
				}
				return "会参考标签页名字，例如命名为“食物”的页会优先放食物。";
			}
			return "Названия вкладок учитываются: например, во вкладку «Еда» в первую очередь попадёт еда.";
		}
	}

	internal static bool IncludeHiddenPages => _closedAutoInsert?.Value ?? false;

	internal static string HiddenInsertCaption
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Also closed containers and other tabs";
				}
				return "关着的容器也腾位";
			}
			return "Также закрытые контейнеры и другие вкладки";
		}
	}

	internal static string HiddenInsertHint
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return "Also makes room when items are dropped on a container icon or another tab.";
				}
				return "拖到容器图标或其他标签上放不下时，也会腾位。";
			}
			return "Освобождает место и при перетаскивании на значок контейнера или другую вкладку.";
		}
	}

	internal static bool AutoInsert
	{
		get
		{
			ConfigEntry<bool>? autoInsert = _autoInsert;
			if (autoInsert != null && autoInsert.Value)
			{
				return StartupCompatibility.Available(CompatFeature.MakeRoom);
			}
			return false;
		}
	}

	internal static bool DefaultOrientation => _defaultOrientation?.Value ?? false;

	internal static bool MenuOnTop => _menuTop?.Value ?? false;

	internal static bool ArrangeHotkeyEnabled => _batch?.Value ?? false;

	internal static bool PreserveMenuEnabled => _preserve?.Value ?? true;

	internal static bool ShowReleaseNotices => _releaseNotices?.Value ?? false;

	internal static bool ShowArrangeNotifications => _notifications?.Value ?? false;

	internal static void SetInsertStatus(bool value)
	{
		_insertStatus.Set(value);
	}

	internal static void SetAfterInsertContainers(bool value)
	{
		PostInsertScopes.SetLegacyContainers(value);
	}

	internal static void SetAfterInsertInventory(bool value)
	{
		PostInsertScopes.Set("inventory", value);
	}

	internal static void SetArrangeAfterInsert(bool value)
	{
		try
		{
			_afterInsert.Set(value);
		}
		finally
		{
			if (!value)
			{
				PostInsertArrange.Clear();
			}
		}
	}

	internal static void SetFixedPlacement(bool value)
	{
		_fixedPlacement.Set(value);
		if (!value)
		{
			FixedPlacementController.Cancel();
		}
	}

	internal static void SetRouteByContents(bool value)
	{
		try
		{
			_contentRouting.Set(value);
		}
		finally
		{
			SmartInsertController.Cancel("page-routing-option-changed");
		}
	}

	internal static void SetReferenceTabNames(bool value)
	{
		bool flag = ReferenceTabNames != value;
		try
		{
			_referenceTabNames.Set(value);
		}
		finally
		{
			if (flag && RouteByContents)
			{
				SmartInsertController.Cancel("page-name-option-changed");
			}
		}
	}

	internal static void SetIncludeHiddenPages(bool value)
	{
		try
		{
			_closedAutoInsert.Set(value);
		}
		finally
		{
			SmartInsertController.Cancel("closed-auto-insert-option-changed");
		}
	}

	internal static void SetAutoInsert(bool value)
	{
		try
		{
			_autoInsert.Set(value);
		}
		finally
		{
			SmartInsertController.Cancel("auto-insert-option-changed");
		}
	}

	internal static void SetReleaseNotices(bool value)
	{
		try
		{
			_releaseNotices.Set(value);
		}
		finally
		{
			if (!value)
			{
				ReleaseNotice.Cancel();
			}
		}
	}

	internal static bool FirstProfile(ModConfig config)
	{
		try
		{
			if (ModHelper.ModDataFileExists("smart_inventory_arrange", "settings-auto-insert-opt-in-v1.txt") || ModHelper.ModDataFileExists("smart_inventory_arrange", "default-orientation-intro-seen.txt"))
			{
				return false;
			}
			return config.Define("KeepContainers", "__SIA_UNCONFIGURED_PROFILE__", "Arrangement", (Func<string>)(() => "KeepContainers"), (string[])null, (Func<string>)null, false).Value == "__SIA_UNCONFIGURED_PROFILE__";
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Orientation initial-default detection failed; retaining legacy default: " + ex.GetType().Name);
			return false;
		}
	}

	internal static void Initialize(ModConfig config, bool firstProfile = false)
	{
		Config = config;
		FixedRules.Initialize(config);
		_releaseNotices = config.Define("ShowReleaseNotices", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("接收版本更新提示", "Show version update notices")), (Func<string>)(() => GameLanguage.Text("有新功能或重大更新时，会在屏幕顶部短暂提示，每条只显示一次。", "New features or major updates are briefly shown at the top of the screen. Each notice appears only once.")), false);
		_fixedPlacement = config.Define("ExperimentalAltPlacement", false, "Arrangement", (Func<string>)(() => GameLanguage.Text("按住 Alt 强制放置", "Hold Alt to force placement")), (Func<string>)null, false);
		_afterInsert = config.Define("ArrangeAfterSuccessfulInsert", false, "Arrangement", (Func<string>)(() => GameLanguage.Text("放入后自动整理", "Arrange after putting items in")), (Func<string>)(() => GameLanguage.Text("只整理实际收到物品的容器或页面，已关闭但仍加载的容器也可整理。", "Only arranges the receiving container or page, including closed containers that are still loaded.")), false);
		_afterInsertContainers = config.Define("ArrangeAfterInsertContainers", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("放入容器时", "Containers")), (Func<string>)null, false);
		_afterInsertInventory = config.Define("ArrangeAfterInsertInventory", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("放入物品栏时", "Inventory")), (Func<string>)null, false);
		_insertStatus = config.Define("ShowSmartInsertStatus", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("腾位时显示提示", "Show prompts when making room")), (Func<string>)(() => GameLanguage.Text("显示腾位过程及结果提示，独立于整理提示。", "Shows room-making progress and results, independently of arrange prompts.")), false);
		_autoInsert = config.Define("ExperimentalSmartInsert", false, "Arrangement", (Func<string>)(() => GameLanguage.Text("实验性：拖入放不下时自动腾位", "Experimental: Make room if dropped items don't fit")), (Func<string>)(() => GameLanguage.Text("仅处理明确拖入的已打开容器；尽量装入，剩余留在原处。可用撤销整理撤回上一次成功的自动腾位。", "Open grid containers only. Makes room on demand; leftovers stay at the source. Use Undo Arrange to undo the last successful room-making operation.")), false);
		_mode = config.Define("ArrangeShortcutMode", "Smart", "Shortcuts", (Func<string>)(() => GameLanguage.Text("整理方式", "Arrange mode")), new string[2] { "Smart", "Preserve" }, (Func<string>)null, false);
		_defaultOrientation = config.Define("ExperimentalDefaultOrientation", firstProfile, "Arrangement", (Func<string>)(() => GameLanguage.Text("实验性：整理时物品不旋转（保持原版摆放方向）", "Experimental: Do not rotate items when arranging (vanilla orientation)")), (Func<string>)(() => GameLanguage.Text("仅影响可移动物品；枪械可旋转以竖向互锁，其他物品使用默认朝向。无可用布局时保持原样。", "Movable items only. Firearms may rotate for vertical interlocking; other items use their default orientation. Preserves layout if no candidate fits.")), false);
		_notifications = config.Define("ShowArrangeNotifications", false, "Arrangement", (Func<string>)(() => GameLanguage.Text("整理时显示提示", "Show arrange prompts")), (Func<string>)(() => GameLanguage.Text("默认关闭。控制进行中、忙碌、队列和全部结果通知；错误日志不受影响。", "Default off. Controls all arrangement notifications; errors remain logged.")), false);
		ArrangeFeedback.ClearOverlay();
		_scope = config.Define("ArrangeShortcutScope", "AllOpen", "Shortcuts", (Func<string>)(() => GameLanguage.Text("整理快捷键作用范围", "Arrangement shortcut scope")), new string[2] { "AllOpen", "UnderMouse" }, (Func<string>)(() => GameLanguage.Text("所有打开的容器 / 鼠标所在容器；默认保持批量行为。", "All open / under mouse; default keeps batch behavior.")), false);
		string value = _scope.Value;
		if ((!(value == "AllOpen") && !(value == "UnderMouse")) || 1 == 0)
		{
			MonoLog.Warning("Unknown arrangement shortcut scope; using AllOpen until explicitly changed.");
		}
		_menuTop = config.Define("ArrangeMenuOnTop", false, "Arrangement", (Func<string>)(() => GameLanguage.Text("将模组排列功能放在菜单顶部", "Place mod actions at the top")), (Func<string>)(() => GameLanguage.Text("关闭时保留原有菜单顺序。", "Off preserves the original menu order.")), false);
		_batch = config.Define("ArrangeHotkeyEnabled", false, "Shortcuts", (Func<string>)(() => GameLanguage.Text("启用批量智能整理快捷键", "Enable arrangement shortcut")), (Func<string>)(() => GameLanguage.Text("整理所有当前打开且可整理的网格容器。", "Arranges currently open eligible grid inventories.")), false);
		_preserve = config.Define("PreserveContainersMenuEnabled", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("显示“保留原位排列”", "Show “Keep-in-Place Arrange”")), (Func<string>)(() => GameLanguage.Text("关闭后右键只增加智能排列。", "Off adds only Smart Arrange to the context menu.")), false);
		PostInsertScopes.Initialize(config, _afterInsertContainers.Value, _afterInsertInventory.Value);
		_closedAutoInsert = config.Define("SmartInsertHiddenPagesOptIn", false, "Arrangement", (Func<string>)(() => HiddenInsertCaption), (Func<string>)(() => HiddenInsertHint), false);
		_contentRouting = config.Define("StoragePageRoutingByContents", false, "Arrangement", (Func<string>)(() => ContentRoutingCaption), (Func<string>)(() => ContentRoutingHint), false);
		_referenceTabNames = config.Define("StoragePageRoutingTabNames", false, "Arrangement", (Func<string>)(() => ReferenceTabNamesCaption), (Func<string>)(() => ReferenceTabNamesHint), false);
		MigrateAutoInsertOptIn(config);
		MigrateTabNamesOptIn(config);
	}

	private static void MigrateAutoInsertOptIn(ModConfig config)
	{
		bool flag = false;
		try
		{
			flag = ModHelper.ModDataFileExists("smart_inventory_arrange", "settings-auto-insert-opt-in-v1.txt") && ModHelper.ReadModDataFileText("smart_inventory_arrange", "settings-auto-insert-opt-in-v1.txt") == "completed";
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Auto-insert migration marker read failed: " + ex.Message);
		}
		if (flag)
		{
			return;
		}
		try
		{
			SetAutoInsert(value: false);
			config.Save();
			ModHelper.WriteModDataFileText("smart_inventory_arrange", "settings-auto-insert-opt-in-v1.txt", "completed");
			MonoLog.Msg("Auto-insert opt-in migration completed; automatic insertion disabled once.");
		}
		catch (Exception ex2)
		{
			MonoLog.Warning("Auto-insert opt-in migration could not be persisted; retry on next initialization: " + ex2.Message);
		}
	}

	private static void MigrateTabNamesOptIn(ModConfig config)
	{
		try
		{
			if (ModHelper.ModDataFileExists("smart_inventory_arrange", "settings-tab-names-opt-in-v1.txt") && ModHelper.ReadModDataFileText("smart_inventory_arrange", "settings-tab-names-opt-in-v1.txt") == "completed")
			{
				return;
			}
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Tab names opt-in migration marker read failed: " + ex.GetType().Name);
		}
		try
		{
			if (ReferenceTabNames)
			{
				SetReferenceTabNames(value: false);
				config.Save();
			}
			ModHelper.WriteModDataFileText("smart_inventory_arrange", "settings-tab-names-opt-in-v1.txt", "completed");
		}
		catch (Exception ex2)
		{
			MonoLog.Warning("Tab names opt-in migration will retry: " + ex2.GetType().Name);
		}
	}

	internal static void Enable()
	{
		InputRecovery.FocusChanged();
		if (Config == null)
		{
			throw new InvalidOperationException("Settings config missing.");
		}
		GameLanguage.Reset();
		Gui = new UnifiedSettingsGui(Config);
		FixedRules.SaveInitial();
		OrientationIntro.Initialize();
		SettingsIntro.Initialize(Gui.Model);
		ReleaseNotice.Initialize();
	}

	internal static void Disable()
	{
		InputRecovery.FocusChanged();
		DropGestureLifetime.Clear();
		CaptureFrameClock.Reset();
		ReleaseNotice.SceneChanged();
		PostInsertArrange.Clear();
		OrientationIntro.ResetTransient();
		SettingsIntro.ResetTransient();
		SmartInsertController.Cancel("mod-disabled");
		InsertFailureMemo.Cache.Clear();
		Gui?.Dispose();
		Gui = null;
		GameLanguage.Reset();
		OpenInventoryBatch.Clear();
		ArrangeUndo.Clear();
		ArrangeFeedback.ResetTransient();
		SmartInsertFeedback.Cancel();
		SmartInsertStatusGui.Reset();
	}

	internal static void SceneChanged()
	{
		InputRecovery.FocusChanged();
		DropGestureLifetime.Clear();
		CaptureFrameClock.Reset();
		ReleaseNotice.SceneChanged();
		PostInsertArrange.Clear();
		OrientationIntro.ResetTransient();
		SettingsIntro.ResetTransient();
		SmartInsertController.Cancel("scene-changed");
		InsertFailureMemo.Cache.Clear();
		Gui?.SceneChanged();
		OpenInventoryBatch.Clear();
		ArrangeUndo.Clear();
		ArrangeFeedback.ResetTransient();
		SmartInsertFeedback.Cancel();
		SmartInsertStatusGui.Reset();
	}

	internal static void SetDefaultOrientation(bool value)
	{
		bool flag = DefaultOrientation != value;
		try
		{
			_defaultOrientation.Set(value);
		}
		finally
		{
			if (value)
			{
				OrientationIntro.Acknowledge();
			}
			if (flag)
			{
				OpenInventoryBatch.Clear();
				SmartArrangeMod.Invalidate();
			}
		}
	}

	internal static void SetMenuTop(bool value)
	{
		try
		{
			_menuTop.Set(value);
		}
		finally
		{
			RefreshMenu();
		}
	}

	internal static void SetNotifications(bool value)
	{
		try
		{
			_notifications.Set(value);
		}
		finally
		{
			if (!value)
			{
				ArrangeFeedback.ClearOverlay();
				Gui?.ClearArrangeStatus();
			}
		}
	}

	internal static void SetShortcutPreserve(bool value)
	{
		bool flag = ShortcutPreserve != value;
		try
		{
			_mode.Set(value ? "Preserve" : "Smart");
		}
		finally
		{
			if (flag)
			{
				OpenInventoryBatch.Clear();
			}
		}
	}

	internal static void SetScope(ArrangeShortcutScope value)
	{
		if ((uint)value > 1u)
		{
			throw new ArgumentOutOfRangeException("value");
		}
		bool flag = ShortcutScope != value;
		try
		{
			_scope.Set((value == ArrangeShortcutScope.UnderMouse) ? "UnderMouse" : "AllOpen");
		}
		finally
		{
			if (flag)
			{
				OpenInventoryBatch.Clear();
			}
		}
	}

	internal static void Status(string text)
	{
		if (ShowArrangeNotifications)
		{
			Gui?.SetStatus(text);
		}
	}

	internal static void SetBatch(bool value)
	{
		try
		{
			_batch.Set(value);
		}
		finally
		{
			if (!value)
			{
				OpenInventoryBatch.Clear();
			}
		}
	}

	internal static void SetPreserve(bool value)
	{
		try
		{
			_preserve.Set(value);
		}
		finally
		{
			RefreshMenu();
		}
	}

	internal static void RefreshMenu()
	{
		NativeSmartMenu.Restore();
		if ((Object)(object)ItemContextHandler.current != (Object)null)
		{
			NativeSmartMenu.TryOpen(ItemContextHandler.current);
		}
	}
}
