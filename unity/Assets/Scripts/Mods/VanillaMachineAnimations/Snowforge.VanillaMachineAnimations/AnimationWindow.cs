using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal static class AnimationWindow
{
	private const string WindowId = "sfi.vanillamachineanimations.chooser";

	private const float PreviewWidth = 100f;

	private const float PreviewHeight = 82f;

	private static readonly PlaybackMode[] Modes = new PlaybackMode[3]
	{
		PlaybackMode.Original,
		PlaybackMode.Auto,
		PlaybackMode.Always
	};

	private static readonly Color32 SelectedColor = new Color32((byte)235, (byte)198, (byte)115, byte.MaxValue);

	private static readonly CustomUIElement[] Buttons = (CustomUIElement[])(object)new CustomUIElement[Modes.Length];

	private static readonly Dictionary<string, CustomUIElement> FridgeButtons = new Dictionary<string, CustomUIElement>();

	private static GameItemElement target;

	private static CustomUIWindow window;

	private static CustomUIElement currentMode;

	private static CustomUIElement automaticHint;

	private static AutomaticRule shownRule;

	private static bool shownIgnoreModuleOnly;

	private static Image animatedPreview;

	private static Image originalPreview;

	private static Image originalCropPreview;

	private static MachineAnimation previewClip;

	private static string previewSpriteName;

	private static string previewSheetName;

	private static Sprite previewCrop;

	private static long previewStarted;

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
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_038e: Unknown result type (might be due to invalid IL or missing references)
		if (!MachinePlayback.IsAvailable(item))
		{
			return;
		}
		Close();
		string text = Text("appearance", "Machine appearance");
		CustomUIBuilder val = CustomUIManager.Window("sfi.vanillamachineanimations.chooser", text, "overlay");
		if (val == null || !MachineCatalog.TryGet((GameItem)(object)item, out var machine))
		{
			return;
		}
		target = item;
		Sprite val2 = item.ResolveSpriteByName(((GameItem)item).spritePath);
		HydroponicAppearance hydroponicAppearance = MachinePlayback.GetHydroponicAppearance(item);
		previewSpriteName = ((GameItem)item).spritePath;
		previewSheetName = MachineAnimationAssets.GetSheetName(machine, (GameItem)(object)item, hydroponicAppearance);
		previewCrop = GetOriginalLayer(machine, hydroponicAppearance);
		previewClip = MachineAnimationAssets.Get(previewSheetName, val2);
		previewStarted = MachinePlayback.Now;
		bool flag = MachinePlayback.SupportsRotation(machine.Id);
		val.SetSize(426f, (float)((machine.Id == "fridge") ? 464 : (flag ? 280 : 252))).Center().SetCloseOnEscape(true)
			.SetDraggable(true)
			.OnClose((Action)Clear);
		TextMeshProUGUI val3 = val.Handle.frame?.titleText;
		if ((Object)(object)val3 != (Object)null)
		{
			ScriptFontSwap.Apply(val3, text);
			((TMP_Text)val3).alignment = (TextAlignmentOptions)514;
		}
		VerticalLayoutGroup component = ((Component)val.CurrentContainer).GetComponent<VerticalLayoutGroup>();
		if ((Object)(object)component != (Object)null)
		{
			((LayoutGroup)component).childAlignment = (TextAnchor)1;
		}
		val.AddLabel(((GameItem)item).name, (string)null);
		CenterText(val.Last);
		val.AddLabel(string.Empty, (string)null);
		currentMode = val.Last;
		CenterText(currentMode);
		val.BeginRow(15f, (TextAnchor)4);
		originalPreview = AddPreview(val, Text("preview_original", "Game sprite"), val2);
		string id = machine.Id;
		if ((id == "hydroponic" || id == "recharger") ? true : false)
		{
			GameObject val4 = new GameObject("Original detail", new Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			});
			val4.transform.SetParent(((Component)originalPreview).transform, false);
			originalCropPreview = val4.GetComponent<Image>();
			((Graphic)originalCropPreview).raycastTarget = false;
			SetCropPreview(val2, previewCrop);
		}
		animatedPreview = AddPreview(val, (machine.Id == "fridge") ? Text("preview_appearance", "Appearance / animation") : Text("preview_animated", "Animation"), previewClip?.FrameAt(0L));
		val.End();
		if (machine.Id == "fridge")
		{
			AddFridgeChoices(val, item, val2);
		}
		val.BeginRow(7f, (TextAnchor)4);
		for (int i = 0; i < Modes.Length; i++)
		{
			PlaybackMode mode = Modes[i];
			val.AddButton(Label(mode), (Action)delegate
			{
				Select(mode);
			}, (string)null);
			CustomUIElement val5 = val.Last.SetFixedWidth(111f);
			if ((Object)(object)val5.button != (Object)null)
			{
				ColorBlock colors = ((Selectable)val5.button).colors;
				colors.disabledColor = (Color32)(SelectedColor);
				((Selectable)val5.button).colors = colors;
				((Selectable)val5.button).transition = (Transition)1;
			}
			FitText(val5);
			Buttons[i] = val5;
		}
		val.End();
		shownRule = AutomaticPlayback.Rule;
		shownIgnoreModuleOnly = AutomaticPlayback.IgnoreModuleOnly;
		val.AddLabel(AutomaticPlayback.HintFor(machine.Id), (string)null);
		automaticHint = val.Last;
		CenterText(automaticHint);
		if (flag)
		{
			val.BeginRow(0f, (TextAnchor)4);
			val.AddToggle(Text("adapt_rotation", "Match rotation"), MachinePlayback.IsRotationEnabled((GameItem)(object)item), (Action<bool>)delegate(bool enabled)
			{
				MachinePlayback.SetRotationEnabled(item, enabled);
			}, "adapt_rotation");
			FitText(val.Last.SetFixedWidth(176f));
			val.End();
		}
		val.BeginRow(0f, (TextAnchor)4).AddButton(Text("close", "Close"), (Action)Close, (string)null);
		val.Last.SetFixedWidth(64f);
		FitText(val.Last);
		val.End();
		window = val.Show();
		RefreshSelection();
	}

	private static Image AddPreview(CustomUIBuilder builder, string caption, Sprite sprite)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		builder.BeginColumn(3f, (TextAnchor)4);
		GameObject val = new GameObject("Machine preview", new Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(LayoutElement)
		});
		val.transform.SetParent((Transform)(object)builder.CurrentContainer, false);
		LayoutElement component = val.GetComponent<LayoutElement>();
		float minWidth = (component.preferredWidth = 100f);
		component.minWidth = minWidth;
		minWidth = (component.preferredHeight = 82f);
		component.minHeight = minWidth;
		Image component2 = val.GetComponent<Image>();
		((Graphic)component2).raycastTarget = false;
		component2.preserveAspect = true;
		SetPreview(component2, sprite);
		builder.AddLabel(caption, (string)null);
		CenterText(builder.Last);
		builder.End();
		return component2;
	}

	private static void AddFridgeChoices(CustomUIBuilder builder, GameItemElement item, Sprite vanilla)
	{
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		builder.AddLabel(Text("fridge_appearance", "Fridge appearance"), (string)null);
		CenterText(builder.Last);
		builder.BeginGrid(3, 112f, 88f, 6f);
		((LayoutGroup)((Component)builder.CurrentContainer).GetComponent<GridLayoutGroup>()).childAlignment = (TextAnchor)1;
		string[] options = FridgeAppearance.Options;
		foreach (string text in options)
		{
			string selectedId = text;
			builder.BeginColumn(2f, (TextAnchor)4);
			builder.AddIconButton(FridgeAppearance.Still((GameItem)(object)item, vanilla, text), 56f, (Action)delegate
			{
				FridgeAppearance.Select(item, selectedId);
				RefreshSelection();
			}, (Sprite)null, (string)null).WithTooltip(FridgeAppearance.Label(text));
			CustomUIElement last = builder.Last;
			if ((Object)(object)last.button != (Object)null)
			{
				ColorBlock colors = ((Selectable)last.button).colors;
				colors.disabledColor = (Color32)(SelectedColor);
				((Selectable)last.button).colors = colors;
				((Selectable)last.button).transition = (Transition)1;
			}
			FridgeButtons[text] = last;
			builder.AddLabel(FridgeAppearance.Label(text), (string)null);
			CenterText(builder.Last);
			builder.End();
		}
		builder.End();
	}

	private static void SetPreview(Image image, Sprite sprite)
	{
		if (!((Object)(object)image == (Object)null))
		{
			((Behaviour)image).enabled = (Object)(object)sprite != (Object)null;
			MachinePlayback.ShowFrame(image, sprite);
		}
	}

	private static void SetCropPreview(Sprite vanilla, Sprite crop)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)originalCropPreview == (Object)null))
		{
			SetPreview(originalCropPreview, ((Object)(object)vanilla != (Object)null) ? crop : null);
			if (!((Object)(object)vanilla == (Object)null) && !((Object)(object)crop == (Object)null))
			{
				Rect rect = vanilla.rect;
				float num = 100f / rect.width;
				rect = vanilla.rect;
				float num2 = Mathf.Min(num, 82f / rect.height);
				RectTransform rectTransform = ((Graphic)originalCropPreview).rectTransform;
				Vector2 val = default(Vector2);
				val = new Vector2(0.5f, 0.5f);
				rectTransform.anchorMax = val;
				rectTransform.anchorMin = val;
				rectTransform.pivot = new Vector2(0f, 1f);
				rect = vanilla.rect;
				float num3 = (0f - rect.width) * 0.5f;
				rect = vanilla.rect;
				rectTransform.anchoredPosition = new Vector2(num3, rect.height * 0.5f) * num2;
				rect = crop.rect;
				rectTransform.sizeDelta = rect.size * num2;
			}
		}
	}

	private static Sprite GetOriginalLayer(MachineDefinition machine, HydroponicAppearance hydroponic)
	{
		if (!(machine.Id == "recharger"))
		{
			return hydroponic?.NativeCrop;
		}
		return RenderHandler.TryLoadFromAtlas(machine.Atlas, "recharger_top");
	}

	private static void Select(PlaybackMode mode)
	{
		if (MachinePlayback.IsAvailable(target))
		{
			MachinePlayback.SetMode(target, mode);
			RefreshSelection();
		}
	}

	private static void RefreshSelection()
	{
		PlaybackMode mode = MachinePlayback.GetMode((GameItem)(object)target);
		string text = ((previewClip == null) ? (" · " + Text("unavailable", "Animation unavailable")) : "");
		if ((Object)(object)currentMode?.text != (Object)null)
		{
			ScriptFontSwap.Apply(currentMode.text, string.Format(Text("current_mode", "Current: {0}"), Label(mode)) + text);
		}
		for (int i = 0; i < Modes.Length; i++)
		{
			Buttons[i].SetInteractable(Modes[i] != mode);
		}
		foreach (KeyValuePair<string, CustomUIElement> fridgeButton in FridgeButtons)
		{
			fridgeButton.Value.SetInteractable(fridgeButton.Key != FridgeAppearance.Get((GameItem)(object)target));
		}
	}

	private static void CenterText(CustomUIElement element)
	{
		if ((Object)(object)element.text != (Object)null)
		{
			((TMP_Text)element.text).alignment = (TextAlignmentOptions)514;
		}
		FitText(element);
	}

	private static void FitText(CustomUIElement element)
	{
		if (!((Object)(object)element.text == (Object)null))
		{
			ScriptFontSwap.Apply(element.text, element.GetText());
			((TMP_Text)element.text).fontSizeMax = ((TMP_Text)element.text).fontSize;
			((TMP_Text)element.text).fontSizeMin = Mathf.Min(11f, ((TMP_Text)element.text).fontSize);
			((TMP_Text)element.text).enableAutoSizing = true;
		}
	}

	private static string Label(PlaybackMode mode)
	{
		return mode switch
		{
			PlaybackMode.Always => Text("mode_always", "Always animate"), 
			PlaybackMode.Original => Text("mode_original", "Use game sprite"), 
			_ => Text("mode_auto", "Automatic"), 
		};
	}

	private static string Text(string key, string fallback)
	{
		return VanillaMachineAnimationsMod.Text(key, fallback);
	}

	internal static void Update(long now)
	{
		CustomUIWindow obj = window;
		if (obj == null || !obj.IsAlive || !window.IsVisible)
		{
			return;
		}
		if (!MachinePlayback.IsAvailable(target) || !MachineCatalog.TryGet((GameItem)(object)target, out var machine))
		{
			Close();
			return;
		}
		AutomaticRule rule = AutomaticPlayback.Rule;
		bool ignoreModuleOnly = AutomaticPlayback.IgnoreModuleOnly;
		if (rule != shownRule || ignoreModuleOnly != shownIgnoreModuleOnly)
		{
			shownRule = rule;
			shownIgnoreModuleOnly = ignoreModuleOnly;
			ScriptFontSwap.Apply(automaticHint?.text, AutomaticPlayback.HintFor(machine.Id));
		}
		HydroponicAppearance hydroponicAppearance = MachinePlayback.GetHydroponicAppearance(target);
		string sheetName = MachineAnimationAssets.GetSheetName(machine, (GameItem)(object)target, hydroponicAppearance);
		Sprite originalLayer = GetOriginalLayer(machine, hydroponicAppearance);
		if (previewSpriteName != ((GameItem)target).spritePath || previewSheetName != sheetName || (Object)(object)previewCrop != (Object)(object)originalLayer || (previewClip == null && sheetName != null))
		{
			Sprite val = target.ResolveSpriteByName(((GameItem)target).spritePath);
			MachineAnimation machineAnimation = MachineAnimationAssets.Get(sheetName, val);
			if (previewSpriteName != ((GameItem)target).spritePath || previewSheetName != sheetName || (Object)(object)previewCrop != (Object)(object)originalLayer || previewClip != machineAnimation)
			{
				SetPreview(originalPreview, val);
				SetCropPreview(val, originalLayer);
				SetPreview(animatedPreview, machineAnimation?.FrameAt(0L));
				previewSpriteName = ((GameItem)target).spritePath;
				previewSheetName = sheetName;
				previewCrop = originalLayer;
				if (previewClip != machineAnimation)
				{
					previewStarted = now;
				}
				previewClip = machineAnimation;
				RefreshSelection();
			}
		}
		if (previewClip != null)
		{
			MachinePlayback.ShowFrame(animatedPreview, previewClip.FrameAt(now - previewStarted));
		}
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
		target = null;
		window = null;
		currentMode = null;
		automaticHint = null;
		animatedPreview = null;
		originalPreview = null;
		originalCropPreview = null;
		previewClip = null;
		previewSpriteName = null;
		previewSheetName = null;
		previewCrop = null;
		FridgeButtons.Clear();
		Array.Clear(Buttons, 0, Buttons.Length);
	}
}
