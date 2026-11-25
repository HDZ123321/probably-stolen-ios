using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AppraisalAssistant;

internal sealed class WindowChrome
{
	private readonly ModEntry owner;

	private readonly List<CustomUIWindow> windows = new List<CustomUIWindow>();

	private Sprite zoom;

	private bool searched;

	private readonly HashSet<CustomUIWindow> applied = new HashSet<CustomUIWindow>();

	internal float RequestedScale => 2f / 3f * ((owner.WindowSize.Value == 0) ? 0.75f : ((owner.WindowSize.Value == 2) ? 1.5f : 1f));

	internal WindowChrome(ModEntry entry)
	{
		owner = entry;
	}

	internal void Attach(CustomUIWindow window)
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected O, but got Unknown
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected O, but got Unknown
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		windows.RemoveAll((CustomUIWindow w) => w == null || !w.IsAlive);
		windows.Add(window);
		CustomUIWindowFrame frame = window.frame;
		if ((Object)(object)frame != (Object)null && (Object)(object)frame.closeButton != (Object)null)
		{
			Button closeButton = frame.closeButton;
			FixInspectorHeaderButton(closeButton);
			Button val = Object.Instantiate<Button>(closeButton, ((Component)closeButton).transform.parent, false);
			((Object)val).name = "AppraisalAssistant.Size";
			((Component)val).transform.SetSiblingIndex(((Component)closeButton).transform.GetSiblingIndex());
			val.onClick = new ButtonClickedEvent();
			((UnityEvent)val.onClick).AddListener((UnityAction)delegate
			{
				owner.WindowSize.Set((owner.WindowSize.Value + 1) % 3);
			});
			if (!searched)
			{
				searched = true;
				Sprite[] array = Resources.FindObjectsOfTypeAll<Sprite>();
				foreach (Sprite val2 in array)
				{
					if (((Object)val2).name == "button_zoom_0")
					{
						zoom = val2;
						break;
					}
				}
			}
			Image component = ((Component)val).GetComponent<Image>();
			if ((Object)(object)component != (Object)null && (Object)(object)zoom != (Object)null)
			{
				component.sprite = zoom;
				((Selectable)val).transition = (Transition)1;
			}
			else
			{
				if ((Object)(object)component != (Object)null)
				{
					((Behaviour)component).enabled = true;
					component.sprite = null;
					((Graphic)component).color = Color.clear;
				}
				GameObject val3 = new GameObject("Size", new Type[2]
				{
					typeof(RectTransform),
					typeof(TextMeshProUGUI)
				});
				val3.transform.SetParent(((Component)val).transform, false);
				RectTransform val4 = (RectTransform)val3.transform;
				val4.anchorMin = Vector2.zero;
				val4.anchorMax = Vector2.one;
				Vector2 offsetMin = (val4.offsetMax = Vector2.zero);
				val4.offsetMin = offsetMin;
				TextMeshProUGUI component2 = val3.GetComponent<TextMeshProUGUI>();
				((TMP_Text)component2).font = ((TMP_Text)frame.titleText).font;
				((TMP_Text)component2).fontSize = 22f;
				((TMP_Text)component2).alignment = (TextAlignmentOptions)514;
				((TMP_Text)component2).text = "↗";
				((Graphic)component2).raycastTarget = false;
			}
			LayoutElement component3 = ((Component)val).GetComponent<LayoutElement>();
			if ((Object)(object)component3 != (Object)null)
			{
				float minWidth = (component3.preferredWidth = 32f);
				component3.minWidth = minWidth;
				component3.flexibleWidth = 0f;
			}
		}
		FitTitle(window);
		Apply(window);
	}

	internal static Rect ScreenBounds(RectTransform rect)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		Transform parent = ((Transform)rect).parent;
		RectTransform val = (RectTransform)(object)((parent is RectTransform) ? parent : null);
		Canvas componentInParent = ((Component)rect).GetComponentInParent<Canvas>();
		if ((Object)(object)componentInParent == (Object)null)
		{
			return val.rect;
		}
		Transform transform = ((Component)componentInParent.rootCanvas).transform;
		RectTransform val2 = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		Rect rect2 = val2.rect;
		Vector3 val3 = ((Transform)val).InverseTransformPoint(((Transform)val2).TransformPoint(new Vector3(rect2.xMin, rect2.yMin, 0f)));
		Vector3 val4 = ((Transform)val).InverseTransformPoint(((Transform)val2).TransformPoint(new Vector3(rect2.xMax, rect2.yMax, 0f)));
		return Rect.MinMaxRect(Math.Min(val3.x, val4.x), Math.Min(val3.y, val4.y), Math.Max(val3.x, val4.x), Math.Max(val3.y, val4.y));
	}

	internal void Clamp(CustomUIWindow window)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		if (window != null && window.IsAlive && !((Object)(object)window.Rect == (Object)null))
		{
			RectTransform rect = window.Rect;
			Rect val = ScreenBounds(rect);
			Transform parent = ((Transform)rect).parent;
			Rect rect2 = rect.rect;
			float xMin = rect2.xMin;
			rect2 = rect.rect;
			Vector3 val2 = parent.InverseTransformPoint(((Transform)rect).TransformPoint(new Vector3(xMin, rect2.yMin, 0f)));
			Transform parent2 = ((Transform)rect).parent;
			rect2 = rect.rect;
			float xMax = rect2.xMax;
			rect2 = rect.rect;
			Vector3 val3 = parent2.InverseTransformPoint(((Transform)rect).TransformPoint(new Vector3(xMax, rect2.yMax, 0f)));
			float num = ((val2.x < val.xMin + 8f) ? (val.xMin + 8f - val2.x) : ((val3.x > val.xMax - 8f) ? (val.xMax - 8f - val3.x) : 0f));
			float num2 = ((val3.y > val.yMax - 8f) ? (val.yMax - 8f - val3.y) : ((val2.y < val.yMin + 8f) ? (val.yMin + 8f - val2.y) : 0f));
			if (val3.y - val2.y > val.height - 16f)
			{
				num2 = val.yMax - 8f - val3.y;
			}
			if (val3.x - val2.x > val.width - 16f)
			{
				num = val.xMin + 8f - val2.x;
			}
			if (num != 0f || num2 != 0f)
			{
				rect.anchoredPosition += new Vector2(num, num2);
			}
		}
	}

	internal float FitTitle(CustomUIWindow window, WindowMeasurementCache measurements = null)
	{
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		TextMeshProUGUI titleText = window.frame.titleText;
		if ((Object)(object)titleText == (Object)null)
		{
			return 0f;
		}
		NativeLocalization.ApplyFont((TMP_Text)(object)titleText, owner.Locale);
		Transform parent = ((Transform)((TMP_Text)titleText).rectTransform).parent;
		Transform obj = ((parent is RectTransform) ? parent : null);
		HorizontalLayoutGroup component = ((Component)obj).GetComponent<HorizontalLayoutGroup>();
		LayoutElement component2 = ((Component)obj).GetComponent<LayoutElement>();
		LayoutElement component3 = ((Component)titleText).GetComponent<LayoutElement>();
		if ((Object)(object)component == (Object)null || (Object)(object)component2 == (Object)null || (Object)(object)component3 == (Object)null)
		{
			throw new InvalidOperationException("窗口标题栏与当前游戏预制体不一致");
		}
		float num = Math.Max(32f, component2.preferredHeight);
		((HorizontalOrVerticalLayoutGroup)component).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)component).childForceExpandWidth = false;
		((LayoutGroup)component).childAlignment = (TextAnchor)0;
		float minWidth = (component3.preferredWidth = 0f);
		component3.minWidth = minWidth;
		component3.flexibleWidth = 1f;
		((TMP_Text)titleText).enableAutoSizing = false;
		((TMP_Text)titleText).enableWordWrapping = true;
		((TMP_Text)titleText).alignment = (TextAlignmentOptions)257;
		CustomUIBuilder.RebuildLayout(window.Rect);
		Rect rect;
		Vector2 val;
		if (measurements != null)
		{
			string text = ((TMP_Text)titleText).text;
			rect = ((TMP_Text)titleText).rectTransform.rect;
			val = DemoContentRenderer.MeasureContentText((TMP_Text)(object)titleText, text, Math.Max(1f, rect.width), measurements, "title");
		}
		else
		{
			string text2 = ((TMP_Text)titleText).text;
			rect = ((TMP_Text)titleText).rectTransform.rect;
			val = MeasureInspectorNativeText((TMP_Text)(object)titleText, text2, Math.Max(1f, rect.width));
		}
		float num3 = (component3.preferredHeight = Mathf.Ceil(val.y) + 2f);
		component3.flexibleHeight = 0f;
		minWidth = (component2.preferredHeight = Math.Max(32f, num3 + (float)((LayoutGroup)component).padding.vertical));
		component2.minHeight = minWidth;
		component2.flexibleHeight = 0f;
		return Math.Max(0f, component2.preferredHeight - num);
	}

	private static void FixInspectorHeaderButton(Button button)
	{
		LayoutElement val = ((Component)button).GetComponent<LayoutElement>();
		if ((Object)(object)val == (Object)null)
		{
			val = ((Component)button).gameObject.AddComponent<LayoutElement>();
		}
		LayoutElement obj = val;
		float minWidth = (val.preferredWidth = 32f);
		obj.minWidth = minWidth;
		LayoutElement obj2 = val;
		minWidth = (val.preferredHeight = 32f);
		obj2.minHeight = minWidth;
		LayoutElement obj3 = val;
		minWidth = (val.flexibleHeight = 0f);
		obj3.flexibleWidth = minWidth;
		val.ignoreLayout = false;
	}

	private static Vector2 MeasureInspectorNativeText(TMP_Text text, string value, float width)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return text.GetPreferredValues(value, width, float.PositiveInfinity);
	}

	internal void ResizeAll()
	{
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		windows.RemoveAll((CustomUIWindow w) => w == null || !w.IsAlive);
		applied.RemoveWhere((CustomUIWindow w) => w == null || !w.IsAlive);
		float num = RequestedScale;
		Rect rect;
		foreach (CustomUIWindow window in windows)
		{
			if (!((Object)(object)window.Rect == (Object)null))
			{
				Rect val = ScreenBounds(window.Rect);
				float val2 = num;
				float num2 = val.width - 16f;
				rect = window.Rect.rect;
				float val3 = num2 / rect.width;
				float num3 = val.height - 16f;
				rect = window.Rect.rect;
				num = Math.Min(val2, Math.Min(val3, num3 / rect.height));
			}
		}
		num = Math.Max(0.1f, num);
		foreach (CustomUIWindow window2 in windows)
		{
			RectTransform rect2 = window2.Rect;
			if (!((Object)(object)rect2 == (Object)null))
			{
				bool flag = ((Transform)rect2).localScale != new Vector3(num, num, 1f);
				rect = rect2.rect;
				float xMin = rect.xMin;
				rect = rect2.rect;
				Vector3 val4 = ((Transform)rect2).TransformPoint(new Vector3(xMin, rect.yMax, 0f));
				((Transform)rect2).localScale = new Vector3(num, num, 1f);
				if (applied.Contains(window2) && flag)
				{
					Vector3 position = ((Transform)rect2).position;
					rect = rect2.rect;
					float xMin2 = rect.xMin;
					rect = rect2.rect;
					((Transform)rect2).position = position + (val4 - ((Transform)rect2).TransformPoint(new Vector3(xMin2, rect.yMax, 0f)));
				}
				applied.Add(window2);
				Clamp(window2);
			}
		}
	}

	internal void Apply(CustomUIWindow window)
	{
		ResizeAll();
	}

	internal void Clear()
	{
		windows.Clear();
		applied.Clear();
		zoom = null;
		searched = false;
	}
}
