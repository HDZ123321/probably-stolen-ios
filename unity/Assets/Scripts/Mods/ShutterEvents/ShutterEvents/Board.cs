using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ShutterEvents;

public static class Board
{
	private const float W = 250f;

	private const float H = 184f;

	private const int EventsPerPage = 3;

	private const float PageFooterY = 159f;

	private const float PageFooterH = 18f;

	private static readonly Color Amber = new Color(1f, 0.78f, 0.28f, 1f);

	private static readonly Color Dark = new Color(0.07f, 0.06f, 0.09f, 0.92f);

	private static readonly Color Strip = new Color(0.17f, 0.12f, 0.08f, 1f);

	private static GameObject root;

	private static List<StoreEvent> eventItems;

	private static int eventPageIndex;

	private static TextMeshProUGUI eventBody;

	private static TextMeshProUGUI eventPageLabel;

	private static Button eventPrevious;

	private static Button eventNext;

	private static bool enabled;

	private static int revision;

	private static Coroutine delayed;

	public static void Enable()
	{
		enabled = true;
	}

	public static void Disable()
	{
		enabled = false;
		Remove();
	}

	public static void OnMorning()
	{
		Remove();
		Later(0.2f, Build);
	}

	public static void OnLoaded()
	{
		Remove();
		Later(0.8f, Build);
	}

	public static void OnClosed()
	{
		Build();
	}

	public static void OnOpened()
	{
		revision++;
		Later(4f, Remove);
	}

	public static void Remove()
	{
		revision++;
		CancelDelayed();
		try
		{
			if ((Object)(object)root != (Object)null)
			{
				Object.Destroy((Object)(object)root);
			}
		}
		catch (Exception)
		{
		}
		root = null;
		eventItems = null;
		eventPageIndex = 0;
		eventBody = null;
		eventPageLabel = null;
		eventPrevious = null;
		eventNext = null;
	}

	private static void Later(float seconds, Action a)
	{
		try
		{
			CancelDelayed();
			StoreShutterButton instance = StoreShutterButton.Instance;
			int scheduledRevision = revision;
			if (!enabled || !((Object)(object)instance != (Object)null))
			{
				return;
			}
			delayed = ModHelper.Delay("shutter_events", seconds, (Action)delegate
			{
				delayed = null;
				if (enabled && scheduledRevision == revision)
				{
					a();
				}
			});
		}
		catch (Exception ex)
		{
			if (ModEntry.Log != null)
			{
				ModEntry.Log.Warning((object)("delayed call failed: " + ex.Message));
			}
		}
	}

	private static void CancelDelayed()
	{
		if (delayed != null)
		{
			ModHelper.StopCoroutine("shutter_events", delayed);
		}
		delayed = null;
	}

	private static Image Box(Transform p, string n, float x, float y, float w, float h, Color c)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(n, new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val.transform.SetParent(p, false);
		RectTransform val2 = (RectTransform)val.transform;
		val2.anchorMin = new Vector2(0f, 1f);
		val2.anchorMax = new Vector2(0f, 1f);
		val2.pivot = new Vector2(0f, 1f);
		val2.sizeDelta = new Vector2(w, h);
		val2.anchoredPosition = new Vector2(x, 0f - y);
		Image component = val.GetComponent<Image>();
		((Graphic)component).color = c;
		((Graphic)component).raycastTarget = false;
		return component;
	}

	private static TextMeshProUGUI Txt(Transform p, string n, float x, float y, float w, float h, float min, float max, TextAlignmentOptions al)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(n, new Type[2]
		{
			typeof(RectTransform),
			typeof(TextMeshProUGUI)
		});
		val.transform.SetParent(p, false);
		RectTransform val2 = (RectTransform)val.transform;
		val2.anchorMin = new Vector2(0f, 1f);
		val2.anchorMax = new Vector2(0f, 1f);
		val2.pivot = new Vector2(0f, 1f);
		val2.sizeDelta = new Vector2(w, h);
		val2.anchoredPosition = new Vector2(x, 0f - y);
		TextMeshProUGUI component = val.GetComponent<TextMeshProUGUI>();
		try
		{
			if ((Object)(object)FontLoader.Instance != (Object)null && (Object)(object)LocalizationSettings.SelectedLocale != (Object)null)
			{
				TMP_FontAsset fontByRole = FontLoader.Instance.GetFontByRole((FontRole)0, LocalizationSettings.SelectedLocale);
				if ((Object)(object)fontByRole != (Object)null)
				{
					((TMP_Text)component).font = fontByRole;
				}
			}
		}
		catch (Exception)
		{
		}
		((TMP_Text)component).richText = true;
		((Graphic)component).raycastTarget = false;
		((TMP_Text)component).alignment = al;
		((TMP_Text)component).enableAutoSizing = true;
		float fontScale = BoardSettings.FontScale;
		((TMP_Text)component).fontSizeMin = FontSizeMinimum(min);
		((TMP_Text)component).fontSizeMax = max * fontScale;
		((TMP_Text)component).overflowMode = (TextOverflowModes)3;
		((Graphic)component).color = new Color(0.95f, 0.91f, 0.82f, 1f);
		if (BoardSettings.TryGetFontColor(out var color))
		{
			((TMP_Text)component).overrideColorTags = true;
			((Graphic)component).color = color;
		}
		return component;
	}

	private static Button NavButton(Transform p, string n, float x, float y, float w, float h, string label, Action onClick)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Expected O, but got Unknown
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Expected O, but got Unknown
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(n, new Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Button)
		});
		val.transform.SetParent(p, false);
		RectTransform val2 = (RectTransform)val.transform;
		val2.anchorMin = new Vector2(0f, 1f);
		val2.anchorMax = new Vector2(0f, 1f);
		val2.pivot = new Vector2(0f, 1f);
		val2.sizeDelta = new Vector2(w, h);
		val2.anchoredPosition = new Vector2(x, 0f - y);
		Image component = val.GetComponent<Image>();
		((Graphic)component).color = new Color(0.17f, 0.12f, 0.08f, 0.96f);
		((Graphic)component).raycastTarget = true;
		Button component2 = val.GetComponent<Button>();
		((Selectable)component2).targetGraphic = (Graphic)(object)component;
		Navigation navigation = default(Navigation);
		navigation.mode = (Mode)0;
		((Selectable)component2).navigation = navigation;
		((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
		{
			if (onClick != null)
			{
				onClick();
			}
		});
		ColorBlock colors = ((Selectable)component2).colors;
		colors.normalColor = new Color(0.17f, 0.12f, 0.08f, 0.96f);
		colors.highlightedColor = new Color(0.34f, 0.25f, 0.13f, 1f);
		colors.pressedColor = new Color(0.55f, 0.39f, 0.16f, 1f);
		colors.disabledColor = new Color(0.13f, 0.1f, 0.08f, 0.55f);
		((Selectable)component2).colors = colors;
		((TMP_Text)Txt(val.transform, "Label", 0f, 0f, w, h, 7f, 11f, (TextAlignmentOptions)514)).text = label;
		return component2;
	}

	private static float FontSizeMinimum(float min)
	{
		return min * Math.Min(BoardSettings.FontScale, 1f);
	}

	private static string Hex(StoreEvent e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected I4, but got Unknown
		StoreEvent.EventType eventType = e.eventType;
		return ((int)eventType - 1) switch
		{
			0 => "FF6B5E", 
			1 => "6FD6C8", 
			2 => "B9B3A6", 
			_ => "FFC74A", 
		};
	}

	private static string Tag(StoreEvent e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected I4, but got Unknown
		StoreEvent.EventType eventType = e.eventType;
		return ((int)eventType - 1) switch
		{
			0 => ModEntry.L("tag_threat"), 
			1 => ModEntry.L("tag_cosmetic"), 
			2 => ModEntry.L("tag_innate"), 
			_ => ModEntry.L("tag_normal"), 
		};
	}

	private static string DurationText(StoreEvent e)
	{
		if (e.isPermanent)
		{
			return ModEntry.L("permanent");
		}
		if (e.duration <= 1)
		{
			return ModEntry.L("ends_today");
		}
		return ModEntry.L("ends_in", e.duration);
	}

	private static string EventBlock(string title, string duration, string nameHex, string effects)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<color=#").Append(nameHex).Append("><b>")
			.Append(title ?? "")
			.Append("</b></color> ")
			.Append("<color=#8E887B>")
			.Append(duration ?? "")
			.Append("</color><br>");
		string[] array = (effects ?? "").Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				stringBuilder.Append("<color=#C9C2B0>").Append(text).Append("</color><br>");
			}
		}
		return stringBuilder.ToString();
	}

	private static int EventPageCount(int count)
	{
		if (count <= 0)
		{
			return 1;
		}
		return (count + 3 - 1) / 3;
	}

	private static List<StoreEvent> EventsForPage(List<StoreEvent> events, int page)
	{
		if (events == null || events.Count == 0)
		{
			return new List<StoreEvent>();
		}
		int num = EventPageCount(events.Count);
		int num2 = Math.Max(0, Math.Min(page, num - 1)) * 3;
		int count = Math.Min(3, events.Count - num2);
		return events.GetRange(num2, count);
	}

	private static void RenderEventPage()
	{
		if (!((Object)(object)eventBody == (Object)null))
		{
			int num = EventPageCount((eventItems != null) ? eventItems.Count : 0);
			eventPageIndex = Math.Max(0, Math.Min(eventPageIndex, num - 1));
			((TMP_Text)eventBody).text = Body(EventsForPage(eventItems, eventPageIndex));
			if ((Object)(object)eventPageLabel != (Object)null)
			{
				((TMP_Text)eventPageLabel).text = "<color=#8E887B>" + ModEntry.L("page", eventPageIndex + 1, num) + "</color>";
			}
			if ((Object)(object)eventPrevious != (Object)null)
			{
				((Selectable)eventPrevious).interactable = eventPageIndex > 0;
			}
			if ((Object)(object)eventNext != (Object)null)
			{
				((Selectable)eventNext).interactable = eventPageIndex + 1 < num;
			}
		}
	}

	private static void ChangeEventPage(int delta)
	{
		if (eventItems != null && !((Object)(object)eventBody == (Object)null))
		{
			int num = EventPageCount(eventItems.Count);
			eventPageIndex = Math.Max(0, Math.Min(eventPageIndex + delta, num - 1));
			RenderEventPage();
		}
	}

	private static void BuildEvents(List<StoreEvent> evs)
	{
		eventItems = ((evs == null) ? new List<StoreEvent>() : new List<StoreEvent>(evs));
		eventPageIndex = 0;
		int num = EventPageCount(eventItems.Count);
		float h = ((num > 1) ? 123f : 144f);
		eventBody = Txt(root.transform, "Body", 12f, 34f, 226f, h, 7f, 12f, (TextAlignmentOptions)257);
		if (num > 1)
		{
			eventPrevious = NavButton(root.transform, "PreviousPage", 12f, 159f, 24f, 18f, "<", delegate
			{
				ChangeEventPage(-1);
			});
			eventPageLabel = Txt(root.transform, "PageLabel", 42f, 159f, 166f, 18f, 7f, 11f, (TextAlignmentOptions)514);
			eventNext = NavButton(root.transform, "NextPage", 214f, 159f, 24f, 18f, ">", delegate
			{
				ChangeEventPage(1);
			});
		}
		RenderEventPage();
	}

	private static string Body(List<StoreEvent> evs)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Invalid comparison between Unknown and I4
		if (evs.Count == 0)
		{
			return "<color=#B9B3A6>" + ModEntry.L(BoardSettings.HideUnrelatedEvents ? "quiet_prices" : "quiet") + "</color>";
		}
		StringBuilder stringBuilder = new StringBuilder();
		int num = Math.Min(evs.Count, 3);
		for (int i = 0; i < num; i++)
		{
			StoreEvent val = evs[i];
			string nameHex = (val.IsSurplus() ? "FF6B5E" : (val.IsShortage() ? "8FD18A" : (((int)val.eventType == 3) ? "B9B3A6" : "FFC74A")));
			stringBuilder.Append(EventBlock(val.GetDisplayName(), DurationText(val), nameHex, val.GetEventPriceEffect()));
		}
		if (evs.Count > num)
		{
			stringBuilder.Append("<color=#8E887B>").Append(ModEntry.L("more", evs.Count - num)).Append("</color>");
		}
		return stringBuilder.ToString();
	}

	private static void BuildInvestigation(SecData data)
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		InvestigationSummary investigationSummary = InvestigationSummary.Read(data);
		((TMP_Text)Txt(root.transform, "ProgressLabel", 12f, 38f, 226f, 18f, 7f, 11f, (TextAlignmentOptions)4097)).text = ModEntry.L("closed_progress");
		((TMP_Text)Txt(root.transform, "InvestigationProgress", 12f, 57f, 226f, 27f, 9f, 20f, (TextAlignmentOptions)4097)).text = "<b>" + investigationSummary.ProgressText() + "</b>";
		Box(root.transform, "ProgressTrack", 12f, 89f, 226f, 5f, new Color(0f, 0f, 0f, 0.35f));
		Color c = (Color)((investigationSummary.HasInvestigation && investigationSummary.EvidenceLevel >= 90) ? new Color(1f, 0.42f, 0.37f, 1f) : Amber);
		Box(root.transform, "ProgressFill", 12f, 89f, 226f * investigationSummary.ProgressFraction, 5f, c);
		((TMP_Text)Txt(root.transform, "AmountLabel", 12f, 105f, 226f, 18f, 7f, 11f, (TextAlignmentOptions)4097)).text = ModEntry.L("closed_amount");
		((TMP_Text)Txt(root.transform, "InvestigationAmount", 12f, 126f, 226f, 32f, 9f, 23f, (TextAlignmentOptions)4097)).text = "<b><color=#FFC74A>" + investigationSummary.AmountText() + "</color></b>";
	}

	public static void Build()
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Invalid comparison between Unknown and I4
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Invalid comparison between Unknown and I4
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Expected O, but got Unknown
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_045e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		//IL_0550: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Remove();
			if (!enabled)
			{
				return;
			}
			StoreShutterButton instance = StoreShutterButton.Instance;
			PlayerStore instance2 = PlayerStore.Instance;
			StoreStation instance3 = StoreStation.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.blockerGameObject == (Object)null || instance2 == null || instance3 == null)
			{
				return;
			}
			bool flag = (int)instance2.storeState == 0;
			if ((!flag && (int)instance2.storeState != 2) || (!flag && instance3.storeEventManager == null))
			{
				return;
			}
			List<StoreEvent> list = (flag ? null : BoardSettings.VisibleEvents(instance3.storeEventManager.GetActiveEvents(), BoardSettings.HideUnrelatedEvents));
			Transform transform = instance.blockerGameObject.transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if (ModEntry.Log != null)
			{
				ModLog log = ModEntry.Log;
				string[] obj = new string[5]
				{
					"shutter host: ",
					((Object)transform).name,
					" size=",
					null,
					null
				};
				object obj2;
				if (!((Object)(object)val != (Object)null))
				{
					obj2 = "n/a";
				}
				else
				{
					Rect rect = val.rect;
					obj2 = ((object)rect.size/*cast due to constrained. prefix*/).ToString();
				}
				obj[3] = (string)obj2;
				obj[4] = (flag ? ", closed investigation" : (", events=" + list.Count));
				log.Log((object)string.Concat(obj));
			}
			root = new GameObject("ShutterEventsPanel", new Type[1] { typeof(RectTransform) });
			root.transform.SetParent(transform, false);
			RectTransform val2 = (RectTransform)root.transform;
			val2.anchorMin = new Vector2(0.5f, 0.5f);
			val2.anchorMax = new Vector2(0.5f, 0.5f);
			val2.pivot = new Vector2(0.5f, 0.5f);
			val2.sizeDelta = new Vector2(250f, 184f);
			val2.anchoredPosition = Vector2.zero;
			Color color;
			bool flag2 = BoardSettings.TryGetBackgroundColor(out color);
			Box(root.transform, "Shadow", 4f, 4f, 250f, 184f, new Color(0f, 0f, 0f, 0.38f));
			Box(root.transform, "Back", 0f, 0f, 250f, 184f, flag2 ? color : Dark);
			int num = 25;
			float num2 = 250f / (float)num;
			for (int i = 0; i < num; i++)
			{
				Box(root.transform, "Stripe", (float)i * num2, 0f, num2, 5f, (Color)((i % 2 == 0) ? Amber : new Color(0.1f, 0.08f, 0.06f, 1f)));
			}
			Box(root.transform, "TitleBar", 0f, 5f, 250f, 24f, flag2 ? color : Strip);
			Box(root.transform, "TitleLine", 0f, 29f, 250f, 1f, Amber);
			((TMP_Text)Txt(root.transform, "Title", 10f, 7f, 150f, 20f, 8f, 14f, (TextAlignmentOptions)4097)).text = "<b><color=#FFC74A>" + ModEntry.L(flag ? "closed_title" : "title") + "</color></b>";
			((TMP_Text)Txt(root.transform, "Day", 150f, 7f, 90f, 20f, 8f, 12f, (TextAlignmentOptions)4100)).text = "<color=#B9B3A6>" + ModEntry.L("day", StoreStation.Instance.dayCounter) + "</color>";
			if (flag)
			{
				BuildInvestigation(instance2.secData);
			}
			else
			{
				BuildEvents(list);
			}
			Color c = default(Color);
			c = new Color(Amber.r, Amber.g, Amber.b, 0.85f);
			Box(root.transform, "FrameT", 0f, 0f, 250f, 1f, c);
			Box(root.transform, "FrameB", 0f, 183f, 250f, 1f, c);
			Box(root.transform, "FrameL", 0f, 0f, 1f, 184f, c);
			Box(root.transform, "FrameR", 249f, 0f, 1f, 184f, c);
			Color c2 = default(Color);
			c2 = new Color(0.55f, 0.5f, 0.45f, 1f);
			Box(root.transform, "BoltBL", 4f, 176f, 3f, 3f, c2);
			Box(root.transform, "BoltBR", 243f, 176f, 3f, 3f, c2);
		}
		catch (Exception ex)
		{
			if (ModEntry.Log != null)
			{
				ModEntry.Log.Error((object)("build panel failed: " + ex));
			}
		}
	}
}
