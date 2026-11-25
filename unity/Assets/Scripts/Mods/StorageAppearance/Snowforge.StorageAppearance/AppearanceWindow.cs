using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.StorageAppearance;

internal static class AppearanceWindow
{
	private const string WindowId = "sfi.storageappearance.chooser";

	private const int GridRowHeight = 90;

	private const int GridSpacing = 8;

	private const float StyleButtonWidth = 118f;

	private static readonly Color32 SelectionColor = new Color32((byte)235, (byte)198, (byte)115, byte.MaxValue);

	private static readonly Dictionary<Skin, RectTransform> PreviewAnchors = new Dictionary<Skin, RectTransform>();

	private static readonly List<(Image Image, MachineAnimation Clip)> AnimationPreviews = new List<(Image, MachineAnimation)>();

	private static GameItemElement target;

	private static CustomUIWindow window;

	private static CustomUIElement currentSelection;

	private static RectTransform selectionBorder;

	internal static bool IsShowing(GameItemElement item)
	{
		if (target == item)
		{
			CustomUIWindow obj = window;
			if (obj != null && obj.IsAlive)
			{
				return window.IsVisible;
			}
		}
		return false;
	}

	internal static void Open(GameItemElement item)
	{
		if (!SkinCatalog.IsAvailable(item) || (Object)(object)CustomUIManager.Instance == (Object)null)
		{
			return;
		}
		if (IsShowing(item))
		{
			window.BringToFront();
			return;
		}
		Close();
		CustomUIBuilder val = CustomUIManager.Window("sfi.storageappearance.chooser", StorageAppearanceMod.Text("appearance", "Appearance"), "overlay");
		if (val == null)
		{
			return;
		}
		target = item;
		if (!SkinCatalog.TryGetCurrent((GameItem)(object)item, out var currentSkin, out var _))
		{
			currentSkin = null;
		}
		(SkinStyle Style, Skin[] Skins)[] styles = (from style in SkinCatalog.Styles((GameItem)(object)item)
			select (Style: style, Skins: SkinCatalog.Skins(style, (GameItem)(object)item).ToArray())).ToArray();
		bool flag = styles.Length > 1 && styles[0].Style != SkinStyle.Machine;
		int columns = (flag ? 6 : 4);
		List<List<Skin[]>> customPages = BuildCustomPages(SkinCatalog.CompatibleSkins((GameItem)(object)item), columns);
		int num = styles.Max(((SkinStyle Style, Skin[] Skins) style) => Rows(style.Skins.Length, columns)) * 98;
		int num2 = ((customPages.Count != 0) ? (customPages.Max((List<Skin[]> page) => page.Sum((Skin[] group) => 28 + Rows(group.Length, columns) * 98)) + 40) : 0);
		int num3 = Mathf.Max(num, num2);
		int num4 = num3 + 158;
		val.SetSize((float)(flag ? 704 : 500), (float)num4).Center().SetCloseOnEscape(true)
			.SetDraggable(true)
			.OnClose((Action)Clear);
		TextMeshProUGUI val2 = val.Handle.frame?.titleText;
		if ((Object)(object)val2 != (Object)null)
		{
			((TMP_Text)val2).alignment = (TextAlignmentOptions)514;
		}
		VerticalLayoutGroup component = ((Component)val.CurrentContainer).GetComponent<VerticalLayoutGroup>();
		if ((Object)(object)component != (Object)null)
		{
			((LayoutGroup)component).childAlignment = (TextAnchor)1;
		}
		val.AddLabel(SelectionText(currentSkin), "current_skin");
		currentSelection = val.Last;
		CenterText(currentSelection);
		FitCaption(currentSelection);
		List<CustomUIElement> buttons = new List<CustomUIElement>();
		RectTransform content = null;
		int currentTab = 0;
		if (currentSkin?.SourceStem == null)
		{
			int num5 = Array.FindIndex(styles, ((SkinStyle Style, Skin[] Skins) style) => style.Style == currentSkin?.Style);
			currentTab = Mathf.Max(0, num5);
		}
		int customPage = customPages.FindIndex((List<Skin[]> page) => page.Any((Skin[] group) => Enumerable.Contains(group, currentSkin)));
		customPage = Mathf.Max(0, customPage);
		val.BeginRow(8f, (TextAnchor)7);
		val.BeginColumn(2f, (TextAnchor)1);
		val.AddLabel(StorageAppearanceMod.Text("appearance_recommended", "Recommended"), (string)null);
		CenterText(val.Last);
		val.BeginRow(6f, (TextAnchor)4);
		for (int num6 = 0; num6 < styles.Length; num6++)
		{
			int tab = num6;
			val.AddButton(styles[num6].Style.Label, (Action)delegate
			{
				ShowPage(tab);
			}, (string)null);
			buttons.Add(StyleButton(val.Last));
		}
		val.End().End();
		if (customPages.Count > 0)
		{
			AddTabDivider(val.CurrentContainer);
			val.AddButton(StorageAppearanceMod.Text("appearance_custom", "Custom"), (Action)delegate
			{
				ShowPage(styles.Length);
			}, (string)null);
			buttons.Add(StyleButton(val.Last));
		}
		val.End();
		val.BeginColumn(4f, (TextAnchor)1);
		content = val.CurrentContainer;
		LayoutElement obj = ((Component)content).gameObject.AddComponent<LayoutElement>();
		obj.minHeight = num3;
		obj.preferredHeight = num3;
		val.End();
		val.BeginRow(6f, (TextAnchor)4);
		val.AddButton(StorageAppearanceMod.Text("restore", "Restore game default"), (Action)delegate
		{
			Restore(item);
		}, (string)null);
		val.AddButton(StorageAppearanceMod.Text("close", "Close"), (Action)Close, (string)null);
		val.End();
		window = val.Show();
		ShowPage(currentTab);
		void ShowPage(int num7)
		{
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b3: Expected O, but got Unknown
			CustomUIWindow obj2 = window;
			if (obj2 != null && obj2.IsAlive && target == item)
			{
				currentTab = num7;
				for (int i = 0; i < buttons.Count; i++)
				{
					buttons[i].SetInteractable(i != currentTab);
				}
				PreviewAnchors.Clear();
				AnimationPreviews.Clear();
				selectionBorder = null;
				CustomUIBuilder.ClearContainer(content);
				CustomUIBuilder val3 = new CustomUIBuilder(CustomUIManager.Instance, window, content);
				if (num7 < styles.Length)
				{
					AddGrid(val3, item, styles[num7].Skins, columns);
				}
				else
				{
					foreach (Skin[] item2 in customPages[customPage])
					{
						val3.AddLabel(SkinCatalog.SourceLabel(item2[0].SourceStem) + " / " + item2[0].Style.Label, (string)null);
						FitCaption(val3.Last);
						AddGrid(val3, item, item2, columns);
					}
					if (customPages.Count > 1)
					{
						val3.BeginRow(6f, (TextAnchor)4);
						val3.AddButton("‹", (Action)delegate
						{
							int num8 = customPage;
							customPage = num8 - 1;
							ShowPage(num7);
						}, (string)null);
						val3.Last.SetInteractable(customPage > 0);
						val3.AddLabel(string.Format(StorageAppearanceMod.Text("appearance_page", "{0} / {1}"), customPage + 1, customPages.Count), (string)null);
						val3.AddButton("›", (Action)delegate
						{
							int num8 = customPage;
							customPage = num8 + 1;
							ShowPage(num7);
						}, (string)null);
						val3.Last.SetInteractable(customPage + 1 < customPages.Count);
						val3.End();
					}
				}
				LayoutRebuilder.MarkLayoutForRebuild(content);
				RefreshSelection(item);
			}
		}
	}

	private static int Rows(int count, int columns)
	{
		return (count + columns - 1) / columns;
	}

	private static List<List<Skin[]>> BuildCustomPages(IEnumerable<Skin> skins, int columns)
	{
		List<List<Skin[]>> list = new List<List<Skin[]>>();
		List<Skin[]> list2 = new List<Skin[]>();
		int num = 3;
		foreach (IGrouping<(string, SkinStyle), Skin> item in from skin in skins
			group skin by (SourceStem: skin.SourceStem, Style: skin.Style))
		{
			Skin[] array = item.ToArray();
			int num2 = 0;
			while (num2 < array.Length)
			{
				if (num == 0)
				{
					list.Add(list2);
					list2 = new List<Skin[]>();
					num = 3;
				}
				Skin[] array2 = array.Skip(num2).Take(num * columns).ToArray();
				list2.Add(array2);
				num2 += array2.Length;
				num -= Rows(array2.Length, columns);
			}
		}
		if (list2.Count > 0)
		{
			list.Add(list2);
		}
		return list;
	}

	private static void AddTabDivider(RectTransform parent)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("Appearance style divider", new Type[3]
		{
			typeof(RectTransform),
			typeof(LayoutElement),
			typeof(Image)
		});
		val.transform.SetParent((Transform)(object)parent, false);
		LayoutElement component = val.GetComponent<LayoutElement>();
		float minWidth = (component.preferredWidth = 1f);
		component.minWidth = minWidth;
		minWidth = (component.preferredHeight = 20f);
		component.minHeight = minWidth;
		Image component2 = val.GetComponent<Image>();
		((Graphic)component2).color = (Color32)(new Color32((byte)138, (byte)118, (byte)128, byte.MaxValue));
		((Graphic)component2).raycastTarget = false;
	}

	private static void CenterText(CustomUIElement element)
	{
		if ((Object)(object)element.text != (Object)null)
		{
			((TMP_Text)element.text).alignment = (TextAlignmentOptions)514;
		}
	}

	private static CustomUIElement StyleButton(CustomUIElement element)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		element.SetFixedWidth(118f);
		FitCaption(element);
		if ((Object)(object)element.button != (Object)null)
		{
			ColorBlock colors = ((Selectable)element.button).colors;
			colors.disabledColor = (Color32)(SelectionColor);
			((Selectable)element.button).transition = (Transition)1;
			((Selectable)element.button).colors = colors;
		}
		return element;
	}

	private static void AddGrid(CustomUIBuilder builder, GameItemElement item, IEnumerable<Skin> skins, int columns)
	{
		builder.BeginGrid(columns, 104f, 90f, 8f);
		((LayoutGroup)((Component)builder.CurrentContainer).GetComponent<GridLayoutGroup>()).childAlignment = (TextAnchor)1;
		foreach (Skin skin in skins)
		{
			AddSkin(builder, item, skin);
		}
		builder.End();
	}

	private static void AddSkin(CustomUIBuilder builder, GameItemElement item, Skin skin)
	{
		builder.BeginColumn(4f, (TextAnchor)4);
		string label = skin.Label;
		if (SkinCatalog.TryGetSprite(skin, (GameItem)(object)item, out var sprite))
		{
			MachineAnimation machineAnimation = SkinCatalog.AnimationFor(skin, (GameItem)(object)item, sprite);
			builder.AddIconButton(machineAnimation?.FrameAt(MachineAnimations.Now) ?? sprite, 64f, (Action)delegate
			{
				Select(item, skin);
			}, (Sprite)null, (string)null).WithTooltip(label);
			CustomUIElement last = builder.Last;
			PreviewAnchors.Add(skin, ((Object)(object)last.image != (Object)null) ? ((Graphic)last.image).rectTransform : last.Rect);
			if (machineAnimation != null && (Object)(object)last.image != (Object)null)
			{
				AnimationPreviews.Add((last.image, machineAnimation));
			}
			builder.AddLabel(label, (string)null);
		}
		else
		{
			builder.AddButton(label, (Action)delegate
			{
			}, (string)null);
			builder.Last.SetInteractable(false);
			builder.WithTooltip(StorageAppearanceMod.Text("missing_sprite", "Texture unavailable"));
		}
		FitCaption(builder.Last);
		builder.End();
	}

	private static void FitCaption(CustomUIElement element)
	{
		TextMeshProUGUI text = element.text;
		if ((Object)(object)text != (Object)null)
		{
			((TMP_Text)text).fontSizeMax = ((TMP_Text)text).fontSize;
			((TMP_Text)text).fontSizeMin = Mathf.Min(((TMP_Text)text).fontSize, 11f);
			((TMP_Text)text).enableWordWrapping = false;
			((TMP_Text)text).enableAutoSizing = true;
		}
	}

	private static void Select(GameItemElement item, Skin skin)
	{
		if (item == target && SkinCatalog.IsAvailable(item))
		{
			SkinCatalog.Apply(item, skin);
			RefreshSelection(item);
		}
	}

	private static void Restore(GameItemElement item)
	{
		if (item == target && SkinCatalog.IsAvailable(item))
		{
			SkinCatalog.Restore(item);
			RefreshSelection(item);
		}
	}

	private static void RefreshSelection(GameItemElement item)
	{
		if (item != target)
		{
			return;
		}
		CustomUIWindow obj = window;
		if (obj != null && obj.IsAlive)
		{
			if (!SkinCatalog.TryGetCurrent((GameItem)(object)item, out var skin, out var _))
			{
				skin = null;
			}
			CustomUIElement obj2 = currentSelection;
			if (obj2 != null)
			{
				obj2.SetText(SelectionText(skin));
			}
			UpdateSelectionBorder(skin);
		}
	}

	internal static void UpdateAnimationPreviews(long now)
	{
		if (AnimationPreviews.Count == 0)
		{
			return;
		}
		CustomUIWindow obj = window;
		if (obj == null || !obj.IsAlive || !window.IsVisible)
		{
			return;
		}
		foreach (var (val, machineAnimation) in AnimationPreviews)
		{
			if ((Object)(object)val != (Object)null && ((Behaviour)val).isActiveAndEnabled)
			{
				MachineAnimations.ShowFrame(val, machineAnimation.FrameAt(now));
			}
		}
	}

	private static void UpdateSelectionBorder(Skin skin)
	{
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		if (skin == null || !PreviewAnchors.TryGetValue(skin, out var value) || (Object)(object)value == (Object)null)
		{
			if ((Object)(object)selectionBorder != (Object)null)
			{
				((Component)selectionBorder).gameObject.SetActive(false);
			}
			return;
		}
		if ((Object)(object)selectionBorder == (Object)null)
		{
			selectionBorder = (RectTransform)new GameObject("Selected appearance", new Type[1] { typeof(RectTransform) }).transform;
			AddBorderEdge(selectionBorder, "Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -2f), Vector2.zero);
			AddBorderEdge(selectionBorder, "Bottom", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f));
			AddBorderEdge(selectionBorder, "Left", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(2f, 0f));
			AddBorderEdge(selectionBorder, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-2f, 0f), Vector2.zero);
		}
		((Transform)selectionBorder).SetParent((Transform)(object)value, false);
		((Transform)selectionBorder).SetAsLastSibling();
		selectionBorder.anchorMin = Vector2.zero;
		selectionBorder.anchorMax = Vector2.one;
		selectionBorder.offsetMin = new Vector2(-3f, -3f);
		selectionBorder.offsetMax = new Vector2(3f, 3f);
		((Component)selectionBorder).gameObject.SetActive(true);
	}

	private static void AddBorderEdge(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		RectTransform val2 = (RectTransform)val.transform;
		((Transform)val2).SetParent((Transform)(object)parent, false);
		val2.anchorMin = anchorMin;
		val2.anchorMax = anchorMax;
		val2.offsetMin = offsetMin;
		val2.offsetMax = offsetMax;
		Image component = val.GetComponent<Image>();
		((Graphic)component).color = (Color32)(SelectionColor);
		((Graphic)component).raycastTarget = false;
	}

	private static string SelectionText(Skin skin)
	{
		string text = ((skin != null) ? (skin.Style.Label + " / " + skin.Label) : StorageAppearanceMod.Text("game_default", "Game default"));
		if (skin != null && skin.SourceStem != null)
		{
			text = SkinCatalog.SourceLabel(skin.SourceStem) + " / " + text;
		}
		return string.Format(StorageAppearanceMod.Text("current", "Current: {0}"), text);
	}

	internal static void Close()
	{
		CustomUIWindow val = window;
		Clear();
		if (val != null && val.IsAlive)
		{
			val.Close();
		}
	}

	private static void Clear()
	{
		window = null;
		target = null;
		currentSelection = null;
		selectionBorder = null;
		PreviewAnchors.Clear();
		AnimationPreviews.Clear();
	}
}
