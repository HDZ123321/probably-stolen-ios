using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange;

internal static class OpenInventoryBatch
{
	private static readonly Queue<OpenInventories.Target> Pending = new Queue<OpenInventories.Target>();

	private static long _generation;

	private static int _index;

	private static int _total;

	private static bool _underMouse;

	private static bool _preserve;

	private static ArrangeUndo.Group? _undoGroup;

	internal static int PendingCount => Pending.Count;

	internal static bool AlreadyRunning
	{
		get
		{
			if (!SmartArrangeMod.Busy && !ArrangeUndo.Running && !ArrangeUndo.NativeSorting)
			{
				return PendingCount > 0;
			}
			return true;
		}
	}

	internal static void Clear()
	{
		Pending.Clear();
		_generation++;
		_index = (_total = 0);
		_undoGroup = null;
	}

	internal static void Start()
	{
		NativeIdentity.AssertMainThread();
		if (!SmartArrangeMod.Lifecycle.Enabled || !SettingsRuntime.ArrangeHotkeyEnabled)
		{
			return;
		}
		if (!StartupCompatibility.Use(CompatFeature.Scheduling))
		{
			CompatibilityMessages.Show(CompatFeature.Scheduling);
			return;
		}
		if (AlreadyRunning)
		{
			ArrangeFeedback.Notice("已有整理任务正在执行。", "An arrangement is already running.");
			SettingsRuntime.Status(GameLanguage.Text("已有整理任务正在执行。", "An arrangement is already running."));
			return;
		}
		_preserve = SettingsRuntime.ShortcutPreserve;
		_underMouse = SettingsRuntime.ShortcutScope == ArrangeShortcutScope.UnderMouse;
		IReadOnlyList<OpenInventories.Target> readOnlyList;
		if (_underMouse)
		{
			OpenInventories.Target target;
			try
			{
				target = HoveredInventory.Capture();
			}
			catch (Exception exception)
			{
				SortErrorRecord.External("mouse-target-selection", exception, warning: true);
				target = null;
			}
			readOnlyList = ((target == null) ? ((IReadOnlyList<OpenInventories.Target>)Array.Empty<OpenInventories.Target>()) : ((IReadOnlyList<OpenInventories.Target>)new OpenInventories.Target[1] { target }));
		}
		else
		{
			readOnlyList = (from t in OpenInventories.Snapshot()
				where BatchInventoryPolicy.Allows(t.Inventory)
				select t).ToArray();
		}
		_undoGroup = new ArrangeUndo.Group();
		foreach (OpenInventories.Target item in readOnlyList)
		{
			Pending.Enqueue(item);
		}
		_generation++;
		_index = 0;
		_total = readOnlyList.Count;
		string obj = ((readOnlyList.Count != 0) ? $"已加入 {readOnlyList.Count} 个容器，依次整理。" : (_underMouse ? "鼠标下没有可整理的容器，本次未执行。" : "当前没有打开且可整理的网格容器。"));
		string text = ((readOnlyList.Count != 0) ? $"Queued {readOnlyList.Count} containers." : (_underMouse ? "No sortable container under the mouse; nothing arranged." : "No open sortable grid inventories."));
		ArrangeFeedback.Notice(obj, text);
		SettingsRuntime.Status(GameLanguage.Text(obj, text));
		MonoLog.Msg(string.Format("Open-container batch: queued={0}, scope={1}, mode={2}, includesEmpty=True, skipsShowcase={3}, skipsMachineModules={4}, noHiddenTraversal=True.", readOnlyList.Count, _underMouse ? "under-mouse" : "all-open", _preserve ? "preserve" : "smart", !_underMouse, !_underMouse));
	}

	internal static void Tick()
	{
		NativeIdentity.AssertMainThread();
		OpenInventories.Target target;
		long generation;
		bool underMouse;
		if (!SmartArrangeMod.Lifecycle.Enabled || !SettingsRuntime.ArrangeHotkeyEnabled)
		{
			if (Pending.Count > 0)
			{
				Clear();
			}
		}
		else if (!SmartArrangeMod.Busy && !ArrangeUndo.Running && !ArrangeUndo.NativeSorting && Pending.Count != 0)
		{
			target = Pending.Dequeue();
			generation = _generation;
			_index++;
			underMouse = _underMouse;
			if (!Eligible())
			{
				ArrangeFeedback.Notice($"容器 {_index}/{_total} 已关闭或失效，已跳过。", $"Container {_index}/{_total} closed or invalid; skipped.");
				MonoLog.Msg("Open-container batch skipped closed/rebound/ineligible inventory.");
			}
			else
			{
				MonoLog.Msg($"Open-container batch dispatch: title={target.WindowTitle}, remaining={Pending.Count}.");
				SmartArrangeMod.Run(target.Inventory, _preserve, Eligible, _index, _total, _undoGroup);
			}
		}
		bool Eligible()
		{
			if (generation == _generation && SettingsRuntime.ArrangeHotkeyEnabled && (underMouse || BatchInventoryPolicy.Allows(target.Inventory)))
			{
				if (!underMouse)
				{
					return OpenInventories.Contains(target.Inventory);
				}
				return OpenInventories.Contains(target);
			}
			return false;
		}
	}
}
