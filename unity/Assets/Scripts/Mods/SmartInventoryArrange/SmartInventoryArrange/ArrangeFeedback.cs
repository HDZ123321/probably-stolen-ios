using System.Diagnostics;

namespace SmartInventoryArrange;

internal static class ArrangeFeedback
{
	private static long _serial;

	private static string _noticeCn = "";

	private static string _noticeEn = "";

	private static string _noticeRu = "";

	private static long _until;

	private static long _noticeOrder;

	private static bool _undoRejected;

	private static bool _placementNotice;

	internal static ArrangeNotice? CurrentNotice { get; private set; }

	internal static bool ExplicitUndoNotice
	{
		get
		{
			if (_undoRejected)
			{
				return HasNotice;
			}
			return false;
		}
	}

	internal static bool ExplicitPlacementNotice
	{
		get
		{
			if (_placementNotice)
			{
				return HasNotice;
			}
			return false;
		}
	}

	private static bool HasNotice
	{
		get
		{
			if (_noticeCn.Length > 0)
			{
				return Stopwatch.GetTimestamp() < _until;
			}
			return false;
		}
	}

	internal static long DisplayOrder
	{
		get
		{
			if (!HasNotice)
			{
				return CurrentNotice?.DisplayOrder ?? 0;
			}
			return _noticeOrder;
		}
	}

	internal static bool Running
	{
		get
		{
			if (!HasNotice)
			{
				ArrangeNotice? currentNotice = CurrentNotice;
				if (currentNotice == null)
				{
					return false;
				}
				return currentNotice.Outcome == ArrangeOutcome.Running;
			}
			return false;
		}
	}

	internal static double Started => CurrentNotice?.Started ?? 0.0;

	private static bool Chinese => GameLanguage.Chinese;

	internal static ArrangeNotice Begin(int index = 0, int total = 0, bool silent = false)
	{
		NativeIdentity.AssertMainThread();
		if (silent)
		{
			return new ArrangeNotice
			{
				Silent = true
			};
		}
		ArrangeNotice obj = new ArrangeNotice
		{
			Id = ++_serial,
			DisplayOrder = SmartInsertStatusGui.NewOrder(),
			Started = SmartInsertFeedback.Now,
			BatchIndex = index,
			BatchTotal = total
		};
		CurrentNotice = obj;
		_noticeCn = (_noticeEn = (_noticeRu = ""));
		_undoRejected = (_placementNotice = false);
		return obj;
	}

	internal static bool Current(ArrangeNotice r)
	{
		if (CurrentNotice == r)
		{
			return r.Id == _serial;
		}
		return false;
	}

	internal static void Finish(ArrangeNotice r, ArrangeOutcome outcome)
	{
		NativeIdentity.AssertMainThread();
		if (r.Outcome == ArrangeOutcome.Running)
		{
			if (r.Silent)
			{
				r.Outcome = outcome;
			}
			else if (Current(r))
			{
				r.Outcome = outcome;
				_noticeCn = (_noticeEn = (_noticeRu = ""));
				_undoRejected = (_placementNotice = false);
				_until = (SettingsRuntime.ShowArrangeNotifications ? (Stopwatch.GetTimestamp() + (long)(((outcome == ArrangeOutcome.Applied) ? 1.5 : ((double)((outcome == ArrangeOutcome.Failed) ? 5 : 3))) * (double)Stopwatch.Frequency)) : 0);
			}
		}
	}

	internal static void Notice(string cn, string en)
	{
		if (!SettingsRuntime.ShowArrangeNotifications)
		{
			ClearOverlay();
		}
		else
		{
			SetNotice(cn, en, undoRejected: false);
		}
	}

	internal static void UndoRejected(string cn, string en)
	{
		SetNotice(cn, en, undoRejected: true);
	}

	internal static void PlacementNotice(string cn, string en)
	{
		SetNotice(cn, en, undoRejected: false);
		_placementNotice = true;
	}

	internal static void CompatibilityNotice(string cn, string en, string ru)
	{
		SetNotice(cn, en, undoRejected: false);
		_noticeRu = ru;
		_placementNotice = true;
		_until = Stopwatch.GetTimestamp() + 6 * Stopwatch.Frequency;
	}

	private static void SetNotice(string cn, string en, bool undoRejected)
	{
		_undoRejected = undoRejected;
		_placementNotice = false;
		ArrangeNotice? currentNotice = CurrentNotice;
		_noticeOrder = ((currentNotice != null && currentNotice.Outcome == ArrangeOutcome.Running) ? CurrentNotice.DisplayOrder : SmartInsertStatusGui.NewOrder());
		_noticeCn = cn;
		_noticeEn = en;
		_noticeRu = "";
		_until = Stopwatch.GetTimestamp() + 3 * Stopwatch.Frequency;
	}

	internal static void ClearOverlay()
	{
		_noticeCn = (_noticeEn = (_noticeRu = ""));
		_until = 0L;
		_undoRejected = (_placementNotice = false);
	}

	internal static void ResetTransient()
	{
		ArrangeNotice currentNotice = CurrentNotice;
		if (currentNotice != null && currentNotice.Outcome == ArrangeOutcome.Running)
		{
			currentNotice.Outcome = ArrangeOutcome.Cancelled;
		}
		SmartInsertStatusGui.Reset();
		_serial++;
		CurrentNotice = null;
		ClearOverlay();
	}

	internal static string OutcomeText(ArrangeNotice r, bool cn)
	{
		return r.Outcome switch
		{
			ArrangeOutcome.Running => cn ? "正在整理…" : "Arranging…", 
			ArrangeOutcome.Applied => cn ? "排列完成" : "Arrangement applied", 
			ArrangeOutcome.Unchanged => (!r.CanContinue) ? (cn ? "本轮布局未变化，当前搜索已结束" : "Layout unchanged; current search finished") : (cn ? "本轮布局未变化，可继续搜索" : "Layout unchanged; more search is available"), 
			ArrangeOutcome.NoCandidate => cn ? "本轮未找到新的完整布局，已保留原布局" : "No fresh complete layout; original retained", 
			ArrangeOutcome.Empty => cn ? "没有可移动物品，布局保持不变" : "No movable items; layout unchanged", 
			ArrangeOutcome.InventoryChanged => cn ? "库存或状态发生变化，本次已取消" : "Inventory/state changed; operation cancelled", 
			ArrangeOutcome.Cancelled => cn ? "目标关闭或操作已失效，本次已取消" : "Target closed or operation invalidated; cancelled", 
			ArrangeOutcome.NotSortable => cn ? "当前容器不允许整理" : "This inventory cannot be sorted", 
			_ => cn ? "排列执行失败，请在游戏日志搜索 SIA_SORT_ERROR" : "Arrangement failed; search game log for SIA_SORT_ERROR", 
		};
	}

	internal static string ToastText(bool cn)
	{
		if (!SettingsRuntime.ShowArrangeNotifications && !ExplicitUndoNotice && !ExplicitPlacementNotice)
		{
			return "";
		}
		if (_noticeCn.Length > 0 && Stopwatch.GetTimestamp() < _until)
		{
			if (!cn)
			{
				return _noticeEn;
			}
			return _noticeCn;
		}
		ArrangeNotice currentNotice = CurrentNotice;
		if (currentNotice == null)
		{
			return "";
		}
		if (currentNotice.Outcome != ArrangeOutcome.Running && Stopwatch.GetTimestamp() >= _until)
		{
			return "";
		}
		return ((currentNotice.BatchTotal <= 0) ? "" : (cn ? $"容器 {currentNotice.BatchIndex}/{currentNotice.BatchTotal}：" : $"Container {currentNotice.BatchIndex}/{currentNotice.BatchTotal}: ")) + OutcomeText(currentNotice, cn);
	}

	internal static string OverlayText(double now)
	{
		if (Running && now - Started < 0.15)
		{
			return "";
		}
		if (SettingsRuntime.ShowArrangeNotifications && !HasNotice)
		{
			ArrangeNotice currentNotice = CurrentNotice;
			if (currentNotice != null)
			{
				if (currentNotice.Outcome == ArrangeOutcome.Running && currentNotice.BatchTotal > 0)
				{
					return string.Format(GameLanguage.Text("正在整理容器 {0}/{1}…", "Arranging container {0}/{1}…"), currentNotice.BatchIndex, currentNotice.BatchTotal);
				}
				if (currentNotice.Outcome == ArrangeOutcome.Applied && Stopwatch.GetTimestamp() < _until)
				{
					return GameLanguage.Text("已完成", "Completed");
				}
			}
		}
		if (!GameLanguage.Russian)
		{
			return ToastText(Chinese);
		}
		if (!HasNotice || _noticeRu.Length <= 0)
		{
			return RussianText.Translate(ToastText(cn: false));
		}
		return _noticeRu;
	}

	internal static void Draw()
	{
		SmartInsertStatusGui.Draw();
	}
}
