using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SmartInsertFeedback
{
	internal sealed class Attempt
	{
		internal readonly OpenInventories.Target Target;

		internal readonly long Lifecycle;

		internal ClosedInsertScope? Closed;

		internal FacilityDropNotice? Facility;

		internal bool Routing;

		internal bool NamedRoutingResult;

		internal InsertPhase Phase;

		internal long AcceptedUnits;

		internal long RequestedUnits;

		internal readonly long DisplayOrder = SmartInsertStatusGui.NewOrder();

		internal double Duration = 1.5;

		internal readonly double Started = Now;

		internal double FirstPaint = -1.0;

		internal double Finished = -1.0;

		internal string Result = "";

		internal Attempt(OpenInventories.Target target, long lifecycle)
		{
			Target = target;
			Lifecycle = lifecycle;
		}
	}

	private static (string Text, long Order, double Until)? _facilityFailure;

	internal static double Now => (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

	internal static Attempt? Completed { get; private set; }

	internal static Attempt? Current { get; private set; }

	internal static void NativeFacilityFailure(string text)
	{
		_facilityFailure = (text, SmartInsertStatusGui.NewOrder(), Now + 3.0);
	}

	internal static void ClearFacilityFailure()
	{
		_facilityFailure = null;
	}

	internal static (string Text, long Order)? FacilityFailureText(double now)
	{
		(string, long, double)? facilityFailure = _facilityFailure;
		if (facilityFailure.HasValue)
		{
			(string, long, double) valueOrDefault = facilityFailure.GetValueOrDefault();
			if (now >= valueOrDefault.Item3)
			{
				_facilityFailure = null;
				return null;
			}
			return (valueOrDefault.Item1, valueOrDefault.Item2);
		}
		return null;
	}

	internal static string StatusText(double now)
	{
		if (!SettingsRuntime.ShowSmartInsertStatus)
		{
			Completed = null;
			return "";
		}
		Attempt attempt = Current ?? Completed;
		if (attempt == null)
		{
			return "";
		}
		if (attempt.Finished >= 0.0 && now >= Math.Max(attempt.Finished + attempt.Duration, attempt.FirstPaint + 0.6))
		{
			Completed = null;
			return "";
		}
		if (!Visible(attempt))
		{
			return "";
		}
		if (attempt.Finished >= 0.0)
		{
			return attempt.Result;
		}
		if (now - attempt.Started < 0.15)
		{
			return "";
		}
		if (!attempt.Routing)
		{
			return StageText(attempt.Phase);
		}
		return RoutingStageText(attempt.Phase);
	}

	internal static void Painted(double now)
	{
		Attempt attempt = Current ?? Completed;
		if (attempt != null && attempt.FirstPaint < 0.0)
		{
			attempt.FirstPaint = now;
		}
	}

	internal static Attempt Queue(OpenInventories.Target target, long lifecycle, long requestedUnits = 0L, ClosedInsertScope? closed = null, FacilityDropNotice? facility = null, bool routing = false)
	{
		Completed = null;
		ClearFacilityFailure();
		Attempt obj = new Attempt(target, lifecycle)
		{
			RequestedUnits = requestedUnits,
			Closed = closed,
			Facility = facility,
			Routing = routing
		};
		Current = obj;
		return obj;
	}

	internal static void Advance(Attempt? attempt, InsertPhase phase)
	{
		if (attempt != null && Current == attempt)
		{
			attempt.Phase = phase;
		}
	}

	internal static void Cancel(Attempt? attempt = null)
	{
		if (attempt == null)
		{
			Current = null;
			Completed = null;
			ClearFacilityFailure();
			return;
		}
		if (Current == attempt)
		{
			Current = null;
		}
		if (Completed == attempt)
		{
			Completed = null;
		}
	}

	internal static bool Visible(Attempt attempt)
	{
		PixelWindow window = attempt.Target.Window;
		if (SmartArrangeMod.Lifecycle.IsCurrent(attempt.Lifecycle) && Application.isFocused)
		{
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if (gui == null || !gui.Model.IsOpen)
			{
				ClosedInsertScope? closed = attempt.Closed;
				if (closed == null || !closed.Current())
				{
					if (window != null && window.IsVisible() && (Object)(object)window.handler != (Object)null && ((Component)window.handler).gameObject.activeInHierarchy && window.childElement == attempt.Target.Root && (Object)(object)attempt.Target.Inventory.handler != (Object)null)
					{
						return ((Component)attempt.Target.Inventory.handler).gameObject.activeInHierarchy;
					}
					return false;
				}
				return true;
			}
		}
		return false;
	}

	internal static string? RunningText(bool chinese)
	{
		Attempt current = Current;
		if (current == null || !Visible(current))
		{
			return null;
		}
		if (current.Routing)
		{
			return RoutingStageText(current.Phase);
		}
		return current.Phase switch
		{
			InsertPhase.Queued => chinese ? "等待腾位…" : "Waiting to make room…", 
			InsertPhase.Commit => chinese ? "正在腾位并放入物品…" : "Making room and inserting items…", 
			_ => chinese ? "正在尝试腾位…" : "Trying to make room…", 
		};
	}

	private static string RoutingStageText(InsertPhase phase)
	{
		if (phase != InsertPhase.Commit)
		{
			if (!GameLanguage.Russian)
			{
				return GameLanguage.Text("正在选择仓库页…", "Choosing a storage page…");
			}
			return "Выбор вкладки хранилища…";
		}
		if (!GameLanguage.Russian)
		{
			return GameLanguage.Text("正在放入仓库…", "Placing items…");
		}
		return "Предметы помещаются…";
	}

	internal static string StageText(InsertPhase phase)
	{
		return phase switch
		{
			InsertPhase.Queued => GameLanguage.Text("等待腾位…", "Waiting…"), 
			InsertPhase.Capture => GameLanguage.Text("读取物品…", "Reading items…"), 
			InsertPhase.Solve => GameLanguage.Text("寻找布局…", "Finding layout…"), 
			_ => GameLanguage.Text("放入物品…", "Inserting items…"), 
		};
	}

	internal static void Stacked(Attempt? attempt, long accepted)
	{
		if (attempt != null && Current == attempt)
		{
			attempt.AcceptedUnits += accepted;
		}
	}

	internal static void Success(Attempt? attempt, bool partial)
	{
		if (attempt != null && attempt.RequestedUnits > 0)
		{
			long num = Math.Max(0L, attempt.RequestedUnits - attempt.AcceptedUnits);
			Finish(attempt, string.Format((num > 0) ? "已放入 {0} 个单位，剩余 {1} 个留在原处。" : "已放入 {0} 个单位。", attempt.AcceptedUnits, num), string.Format(GameLanguage.Russian ? RussianText.Translate((num > 0) ? "Inserted {0} units; {1} remain at the source." : "Inserted {0} units.") : ((num > 0) ? "Inserted {0} units; {1} remain at the source." : "Inserted {0} units."), attempt.AcceptedUnits, num), (num > 0) ? 3.0 : 1.5);
		}
		else
		{
			Finish(attempt, partial ? "已放入部分物品，其余留在原处。" : "已自动腾位放入物品。", partial ? "Some items were inserted; the rest remain at the source." : "Items inserted with automatic room-making.", partial ? 3.0 : 1.5);
		}
	}

	internal static void ClosedSuccess(Attempt? attempt, string name, string tabs, bool madeRoom, bool partial)
	{
		string text = (madeRoom ? ("已在「" + name + "」第 " + tabs + " 页腾出位置。") : ("已放入「" + name + "」第 " + tabs + " 页。"));
		string text2 = (madeRoom ? ("Made room in “" + name + "”, page " + tabs + ".") : ("Inserted into “" + name + "”, page " + tabs + "."));
		string text3 = (madeRoom ? ("Освобождено место в «" + name + "», стр. " + tabs + ".") : ("Предметы помещены в «" + name + "», стр. " + tabs + "."));
		if (partial)
		{
			text += "其余物品留在原处。";
			text2 += " The rest remain at the source.";
			text3 += " Остальные предметы остались на месте.";
		}
		Finish(attempt, text, GameLanguage.Russian ? text3 : text2, 3.0, alwaysShow: true);
	}

	internal static void RoutedSuccess(Attempt? attempt, string tabs, char layer, bool partial)
	{
		string text = layer switch
		{
			'C' => "品类相近", 
			'S' => "已有同种物品", 
			_ => "按仓库内容", 
		};
		string text2 = layer switch
		{
			'C' => "similar categories", 
			'S' => "same item already there", 
			_ => "matched by contents", 
		};
		string text3 = layer switch
		{
			'C' => "похожие категории", 
			'S' => "там уже есть такие предметы", 
			_ => "по содержимому", 
		};
		Finish(attempt, "已放入第 " + tabs + " 页（" + text + "）。" + (partial ? "其余物品留在原处。" : ""), GameLanguage.Russian ? ("Помещено на вкладку " + tabs + " (" + text3 + ").") : ("Placed on page " + tabs + " (" + text2 + ")."), 3.0, alwaysShow: true);
	}

	internal static void NamedRoutedSuccess(Attempt? attempt, List<(int Tab, char Layer)> pages, string[] captions, bool partial)
	{
		if (attempt != null)
		{
			attempt.NamedRoutingResult = true;
		}
		(int, char)[] source = (from x in pages.Distinct()
			orderby x.Tab, "STCFN".IndexOf(x.Layer)
			select x).ToArray();
		Finish(attempt, "已放入" + string.Join("、", source.Select(((int Tab, char Layer) x) => Line(x, 0))) + "。" + (partial ? "其余物品留在原处。" : ""), "Placed on " + string.Join("; ", source.Select(((int Tab, char Layer) x) => Line(x, 1))) + "." + (partial ? " The rest remain at the source." : ""), 3.0, alwaysShow: true, "Помещено: " + string.Join("; ", source.Select(((int Tab, char Layer) x) => Line(x, 2))) + "." + (partial ? " Остальные предметы остались на месте." : ""));
		string Line((int Tab, char Layer) choice, int language)
		{
			(int Tab, char Layer) tuple = choice;
			int item = tuple.Tab;
			char item2 = tuple.Layer;
			string text = captions[item - 1].Replace('<', '＜').Replace('>', '＞').Replace('\r', ' ')
				.Replace('\n', ' ');
			switch (language)
			{
			case 0:
			{
				string text2 = $"第 {item} 页（";
				return text2 + item2 switch
				{
					'S' => "已有同种物品", 
					'T' => "标签页名字「" + text + "」", 
					'C' => "品类相近", 
					'F' => "兜底页", 
					_ => "原版规则", 
				} + "）";
			}
			case 1:
			{
				string text3 = $"page {item} (";
				return text3 + item2 switch
				{
					'S' => "same item already there", 
					'T' => "tab name “" + text + "”", 
					'C' => "similar categories", 
					'F' => "fallback tab", 
					_ => "game rules", 
				} + ")";
			}
			default:
			{
				string text2 = $"вкладка {item} (";
				return text2 + item2 switch
				{
					'S' => "такие же предметы", 
					'T' => "название «" + text + "»", 
					'C' => "похожие категории", 
					'F' => "запасная вкладка", 
					_ => "правила игры", 
				} + ")";
			}
			}
		}
	}

	private static bool FacilityFailure(Attempt? attempt)
	{
		FacilityDropNotice facilityDropNotice = attempt?.Facility;
		if (facilityDropNotice == null || Current != attempt)
		{
			return false;
		}
		Cancel(attempt);
		facilityDropNotice.ShowFailure();
		return true;
	}

	internal static void NoLayout(Attempt? attempt)
	{
		if (!FacilityFailure(attempt))
		{
			if (attempt != null && attempt.AcceptedUnits > 0)
			{
				Success(attempt, partial: true);
			}
			else
			{
				Finish(attempt, "本次未找到可用布局，物品留在原处。", "No layout found in this attempt; items remain at the source.", 3.0);
			}
		}
	}

	internal static void Failed(Attempt? attempt, bool restored)
	{
		if (!FacilityFailure(attempt))
		{
			if (attempt != null && attempt.Routing)
			{
				Finish(attempt, "仓库放入未完成。", "Storage placement could not be completed.", 3.0, alwaysShow: true, "Не удалось завершить размещение в хранилище.");
			}
			else
			{
				Finish(attempt, restored ? "腾位失败，已恢复该步骤操作前状态；请在日志搜索 SIA_SORT_ERROR。" : "腾位失败，请在日志搜索 SIA_SORT_ERROR。", restored ? "Insertion failed; this step was rolled back. Search the log for SIA_SORT_ERROR." : "Insertion failed; search the log for SIA_SORT_ERROR.", 5.0);
			}
		}
	}

	internal static void Cancelled(Attempt? attempt, bool partial = false)
	{
		if (attempt != null && attempt.Routing)
		{
			Finish(attempt, partial ? "仓库状态有变化：已放入的物品保留，其余留在原处。" : "仓库或物品状态有变化，本次选页放入已取消。", partial ? "Storage changed: placed items were kept; the rest remain at the source." : "Storage or item state changed; page placement cancelled.", 3.0, alwaysShow: true, partial ? "Хранилище изменилось: размещённые предметы сохранены, остальные остались на месте." : "Хранилище или предметы изменились: размещение на вкладке отменено.");
		}
		else
		{
			Finish(attempt, "库存或状态发生变化，本次腾位已取消。", "Inventory or state changed; automatic insertion cancelled.", 3.0);
		}
	}

	private static void Finish(Attempt? attempt, string chinese, string english, double duration = 1.5, bool alwaysShow = false, string? russian = null)
	{
		if (attempt == null || Current != attempt)
		{
			return;
		}
		bool num = Visible(attempt);
		Current = null;
		if (num && SettingsRuntime.ShowSmartInsertStatus)
		{
			attempt.Finished = Now;
			attempt.Duration = duration;
			if (alwaysShow || !(attempt.Finished - attempt.Started < 0.15) || !(attempt.FirstPaint < 0.0) || attempt.RequestedUnits <= 0 || attempt.AcceptedUnits < attempt.RequestedUnits)
			{
				attempt.Result = (GameLanguage.Chinese ? chinese : (GameLanguage.Russian ? (russian ?? RussianText.Translate(english)) : english));
				Completed = attempt;
			}
		}
	}
}
