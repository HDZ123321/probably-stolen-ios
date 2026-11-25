using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalAssistant;

internal sealed class DemoContentRenderer
{
	private sealed class WindowContentCache
	{
		internal WindowBodyPlan Plan;

		internal string Locale;

		internal readonly WindowMeasurementCache Measurements = new WindowMeasurementCache();

		internal readonly List<Action> Callbacks = new List<Action>();
	}

	private readonly WindowContentCache state = new WindowContentCache();

	internal void Update(CustomUIWindow window, WindowBodyPlan plan, string locale)
	{
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Expected O, but got Unknown
		state.Locale = locale;
		plan.Validate();
		if (plan.SameStructure(state.Plan))
		{
			Dictionary<string, CustomUIElement> dictionary = new Dictionary<string, CustomUIElement>(StringComparer.Ordinal);
			foreach (WindowBodyNode node in plan.Nodes)
			{
				if (node.Id != null)
				{
					string[] array = ((node.Kind != WindowBodyKind.Pair) ? new string[1] { node.Id } : new string[2]
					{
						node.Id + "_left",
						node.Id + "_right"
					});
					foreach (string text in array)
					{
						dictionary.Add(text, RequireContentElement(window.Get(text), node.Kind == WindowBodyKind.Button, needsLayout: true));
					}
				}
			}
			ApplyContent(plan, state.Plan, dictionary, state);
		}
		else
		{
			CustomUIBuilder.ClearContainer(window.ContentRoot);
			state.Measurements.Clear();
			state.Callbacks.Clear();
			BuildContent(new CustomUIBuilder(CustomUIManager.Instance, window), plan, state);
		}
		state.Plan = plan;
	}

	internal void Reset()
	{
		state.Plan = null;
		state.Measurements.Clear();
		state.Callbacks.Clear();
	}

	internal static float BodyWidth(CustomUIWindow window, float width)
	{
		return ContentBodyWidth(window, width);
	}

	private static Vector2 MeasureInspectorNativeText(TMP_Text text, string value, float width)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return text.GetPreferredValues(value, width, float.PositiveInfinity);
	}

	private static float ContentBodyWidth(CustomUIWindow window, float width)
	{
		VerticalLayoutGroup component = ((Component)window.Rect).GetComponent<VerticalLayoutGroup>();
		VerticalLayoutGroup component2 = ((Component)window.ContentRoot).GetComponent<VerticalLayoutGroup>();
		return Math.Max(1f, width - (((Object)(object)component != (Object)null) ? ((float)((LayoutGroup)component).padding.horizontal) : 16f) - (((Object)(object)component2 != (Object)null) ? ((float)((LayoutGroup)component2).padding.horizontal) : 8f));
	}

	private static void BuildContent(CustomUIBuilder builder, WindowBodyPlan plan, WindowContentCache cache)
	{
		Dictionary<string, CustomUIElement> dictionary = new Dictionary<string, CustomUIElement>(StringComparer.Ordinal);
		foreach (WindowBodyNode node in plan.Nodes)
		{
			switch (node.Kind)
			{
			case WindowBodyKind.Column:
				builder.BeginColumn(node.Spacing, (TextAnchor)0);
				break;
			case WindowBodyKind.Row:
				BeginContentRow(builder, node.Spacing);
				break;
			case WindowBodyKind.End:
				EndContentGroup(builder);
				break;
			case WindowBodyKind.Pair:
				BeginContentRow(builder, 8f);
				AddContentLabel(builder, node.Text, node.Id + "_left");
				dictionary.Add(node.Id + "_left", RequireContentElement(builder.Last, button: false));
				AddContentLabel(builder, node.RightText, node.Id + "_right");
				dictionary.Add(node.Id + "_right", RequireContentElement(builder.Last, button: false));
				EndContentGroup(builder);
				break;
			case WindowBodyKind.Button:
			{
				Action click = node.Click;
				cache.Callbacks.Add(click);
				builder.AddButton(node.Text, click, node.Id);
				dictionary.Add(node.Id, RequireContentElement(builder.Last, button: true));
				break;
			}
			default:
				AddContentLabel(builder, node.Text, node.Id);
				dictionary.Add(node.Id, RequireContentElement(builder.Last, button: false));
				break;
			}
		}
		ApplyContent(plan, null, dictionary, cache);
	}

	private static void BeginContentRow(CustomUIBuilder builder, float spacing)
	{
		builder.BeginRow(spacing, (TextAnchor)0);
	}

	private static void EndContentGroup(CustomUIBuilder builder)
	{
		builder.End();
	}

	private static void AddContentLabel(CustomUIBuilder builder, string text, string id)
	{
		builder.AddLabel(text, id);
	}

	private static CustomUIElement RequireContentElement(CustomUIElement element, bool button, bool needsLayout = false)
	{
		if (element == null || (Object)(object)element.root == (Object)null || (Object)(object)element.text == (Object)null || (needsLayout && (Object)(object)element.root.GetComponent<LayoutElement>() == (Object)null) || (button && (Object)(object)element.button == (Object)null))
		{
			throw new InvalidOperationException("Inspector window control is missing");
		}
		return element;
	}

	private static void ApplyContent(WindowBodyPlan plan, WindowBodyPlan previous, Dictionary<string, CustomUIElement> elements, WindowContentCache cache)
	{
		foreach (CustomUIElement value2 in elements.Values)
		{
			NativeLocalization.ApplyFont((TMP_Text)(object)value2.text, cache.Locale);
		}
		Dictionary<int, List<CustomUIElement>> dictionary = new Dictionary<int, List<CustomUIElement>>();
		for (int i = 0; i < plan.Nodes.Count; i++)
		{
			WindowBodyNode windowBodyNode = plan.Nodes[i];
			if (windowBodyNode.Id == null)
			{
				continue;
			}
			if (windowBodyNode.Kind == WindowBodyKind.Pair)
			{
				float num = Math.Min(88f, windowBodyNode.Width * 0.24f);
				float width = Math.Max(1f, windowBodyNode.Width - num - 8f);
				CustomUIElement val = elements[windowBodyNode.Id + "_left"];
				CustomUIElement val2 = elements[windowBodyNode.Id + "_right"];
				ConfigureContentText(val, windowBodyNode.Text, width, rightAligned: false, cache.Measurements, windowBodyNode.Id + "_left");
				ConfigureContentText(val2, windowBodyNode.RightText, num, rightAligned: true, cache.Measurements, windowBodyNode.Id + "_right");
				EqualizeContentHeights(new List<CustomUIElement> { val, val2 });
				continue;
			}
			CustomUIElement val3 = elements[windowBodyNode.Id];
			if (windowBodyNode.Kind == WindowBodyKind.Spacer)
			{
				SetContentPreferredSize(val3, windowBodyNode.Width, 1f);
			}
			else if (windowBodyNode.Kind == WindowBodyKind.Button)
			{
				ConfigureContentButton(val3, windowBodyNode, cache.Measurements);
				if (((Selectable)val3.button).interactable != windowBodyNode.Interactable)
				{
					((Selectable)val3.button).interactable = windowBodyNode.Interactable;
				}
				if (windowBodyNode.Tooltip != null && (previous == null || previous.Nodes[i].Tooltip != windowBodyNode.Tooltip))
				{
					val3.SetTooltip(windowBodyNode.Tooltip);
				}
			}
			else
			{
				ConfigureContentText(val3, windowBodyNode.Text, windowBodyNode.Width, windowBodyNode.RightAligned, cache.Measurements, windowBodyNode.Id);
			}
			if (windowBodyNode.EqualHeightGroup >= 0)
			{
				if (!dictionary.TryGetValue(windowBodyNode.EqualHeightGroup, out var value))
				{
					dictionary.Add(windowBodyNode.EqualHeightGroup, value = new List<CustomUIElement>());
				}
				value.Add(val3);
			}
		}
		foreach (List<CustomUIElement> value3 in dictionary.Values)
		{
			EqualizeContentHeights(value3);
		}
	}

	private static void SetContentPreferredSize(CustomUIElement element, float width, float height)
	{
		LayoutElement component = element.root.GetComponent<LayoutElement>();
		if ((Object)(object)component == (Object)null || component.preferredWidth != width || component.preferredHeight != height)
		{
			element.SetPreferredSize(width, height);
		}
	}

	private static void EqualizeContentHeights(List<CustomUIElement> elements)
	{
		float num = 0f;
		foreach (CustomUIElement element in elements)
		{
			float val = num;
			Transform transform = element.root.transform;
			num = Math.Max(val, LayoutUtility.GetPreferredHeight((RectTransform)(object)((transform is RectTransform) ? transform : null)));
		}
		foreach (CustomUIElement element2 in elements)
		{
			SetContentPreferredSize(element2, element2.root.GetComponent<LayoutElement>().preferredWidth, num);
		}
	}

	private static void ConfigureContentText(CustomUIElement element, string text, float width, bool rightAligned, WindowMeasurementCache cache, string id)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		TextMeshProUGUI text2 = element.text;
		if (((TMP_Text)text2).text != text)
		{
			element.SetText(text);
		}
		if (((TMP_Text)text2).enableAutoSizing)
		{
			((TMP_Text)text2).enableAutoSizing = false;
		}
		if (!((TMP_Text)text2).enableWordWrapping)
		{
			((TMP_Text)text2).enableWordWrapping = true;
		}
		TextAlignmentOptions val = (TextAlignmentOptions)(rightAligned ? 260 : 257);
		if (((TMP_Text)text2).alignment != val)
		{
			((TMP_Text)text2).alignment = val;
		}
		float height = Math.Max(22f, Mathf.Ceil(MeasureContentText((TMP_Text)(object)text2, text, width, cache, id).y) + 2f);
		SetContentPreferredSize(element, width, height);
	}

	private static void ConfigureContentButton(CustomUIElement button, WindowBodyNode node, WindowMeasurementCache cache)
	{
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		TextMeshProUGUI text = button.text;
		GameObject root = button.root;
		if (((TMP_Text)text).text != node.Text)
		{
			button.SetText(node.Text);
		}
		if (((TMP_Text)text).enableAutoSizing)
		{
			((TMP_Text)text).enableAutoSizing = false;
		}
		if (!((TMP_Text)text).enableWordWrapping)
		{
			((TMP_Text)text).enableWordWrapping = true;
		}
		HorizontalLayoutGroup component = root.GetComponent<HorizontalLayoutGroup>();
		float num = (((Object)(object)component != (Object)null) ? ((float)((LayoutGroup)component).padding.horizontal) : 24f);
		float num2 = (((Object)(object)component != (Object)null) ? ((float)((LayoutGroup)component).padding.vertical) : 8f);
		float val = Math.Min(node.MinimumWidth, node.Width);
		Vector2 val2 = MeasureContentText((TMP_Text)(object)text, node.Text, float.PositiveInfinity, cache, node.Id + "_natural");
		val = Math.Min(Math.Max(val, Mathf.Ceil(val2.x) + num), node.Width);
		float height = Math.Max(28f, Mathf.Ceil(MeasureContentText((TMP_Text)(object)text, node.Text, Math.Max(1f, val - num), cache, node.Id + "_wrap").y) + num2);
		LayoutElement component2 = root.GetComponent<LayoutElement>();
		if ((Object)(object)component2 != (Object)null && component2.minWidth > val)
		{
			component2.minWidth = val;
		}
		SetContentPreferredSize(button, val, height);
	}

	internal static Vector2 MeasureContentText(TMP_Text text, string value, float width, WindowMeasurementCache cache, string id)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected I4, but got Unknown
		//IL_0086: Expected I4, but got Unknown
		//IL_0086: Expected I4, but got Unknown
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		TMP_FontAsset font = text.font;
		Vector4 margin = text.margin;
		TextMeasurementKey key = new TextMeasurementKey(value, width, ((Object)(object)font != (Object)null) ? new IntPtr(((Object)font).GetInstanceID()) : IntPtr.Zero, text.fontSize, (int)text.fontStyle, (int)text.fontWeight, (int)text.alignment, text.richText, text.isRightToLeftText, text.characterSpacing, text.wordSpacing, text.lineSpacing, text.paragraphSpacing, margin.x, margin.y, margin.z, margin.w);
		double now = Time.realtimeSinceStartup;
		if (cache.TryGet(id, key, now, out var size))
		{
			return new Vector2(size.Width, size.Height);
		}
		Vector2 val = MeasureInspectorNativeText(text, value, width);
		WindowMeasuredSize size2 = new WindowMeasuredSize(val.x, val.y);
		if (!size2.Valid)
		{
			throw new InvalidOperationException("Inspector text measurement is invalid");
		}
		cache.Store(id, key, size2, now);
		return val;
	}
}
