using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace ItemDurabilityBars;

public sealed class SettingsPreview : MonoBehaviour
{
	private static readonly int[] PitcherStates = new int[3] { 100, 33, 0 };

	private static SettingsPreview? current;

	private readonly List<SettingsPreviewHover> icons = new List<SettingsPreviewHover>();

	private readonly List<(Transform Control, Transform Row, int Index)> sliderRows = new List<(Transform, Transform, int)>();

	private readonly SpriteWearCache artworkCache = new SpriteWearCache();

	private CustomUIWindow? window;

	private CustomUIManager? manager;

	private ScrollRect? scroll;

	private GameObject? brightnessHint;

	private GameObject? popup;

	private RectTransform? popupRect;

	private Image? fullImage;

	private Image? usedImage;

	private GameObject? itemRow;

	private GameObject? pitcherRow;

	private readonly Image[] pitcherImages = (Image[])(object)new Image[PitcherStates.Length];

	private SettingsPreviewHover? hovered;

	private int shownBrightness;

	private bool failed;

	internal static void Attach(CustomUIWindow? result)
	{
		if (result == null || !result.IsAlive || result.id != "mod_config:item_durability_bars")
		{
			return;
		}
		DisplaySettings.LocalizeSection(result);
		if ((Object)(object)CustomUIManager.Instance == (Object)null || (Object)(object)result.root.GetComponent<SettingsPreview>() != (Object)null)
		{
			return;
		}
		Clear();
		SettingsPreview settingsPreview = (current = result.root.AddComponent<SettingsPreview>());
		try
		{
			settingsPreview.Initialize(result);
		}
		catch (Exception ex)
		{
			Clear();
			ModLog? log = ModEntry.Log;
			if (log != null)
			{
				log.Warning((object)("Cannot add settings previews: " + ex.Message));
			}
		}
	}

	internal static void Clear()
	{
		if (!((Object)(object)current == (Object)null))
		{
			current.Release();
			Object.Destroy((Object)(object)current);
			current = null;
		}
	}

	private void Initialize(CustomUIWindow value)
	{
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		window = value;
		manager = CustomUIManager.Instance;
		((Behaviour)this).enabled = false;
		ModConfig val = ModConfig.Find("item_durability_bars");
		if (val == null)
		{
			return;
		}
		scroll = value.root.GetComponentInChildren<ScrollRect>(true);
		AddBrightnessHint(value);
		foreach (ConfigEntry entry in val.Entries)
		{
			CustomUIElement val3 = value.Get("label_" + entry.Key);
			if ((Object)(object)val3?.root == (Object)null || (Object)(object)val3.text == (Object)null)
			{
				continue;
			}
			if (entry.Key == "alert.spent_filter")
			{
				Sprite val4 = SettingsArtwork.Load("water_pitcher");
				if (!((Object)(object)val4 == (Object)null))
				{
					SettingsPreviewHover settingsPreviewHover = ((Component)val3.text).gameObject.AddComponent<SettingsPreviewHover>();
					icons.Add(settingsPreviewHover);
					settingsPreviewHover.InitializeLink(this, val4, (TMP_Text)(object)val3.text, ((Object)(object)scroll != (Object)null) ? scroll.viewport : null);
				}
			}
			else
			{
				if (!entry.Key.StartsWith("show.", StringComparison.Ordinal))
				{
					continue;
				}
				string text = entry.Key.Substring(5);
				Sprite val5 = SettingsArtwork.Load(text);
				if (!((Object)(object)val5 == (Object)null))
				{
					GameObject val6 = new GameObject("durability_item_icon", new Type[1] { typeof(RectTransform) });
					val6.transform.SetParent(val3.root.transform.parent, false);
					val6.transform.SetAsFirstSibling();
					SettingsPreviewHover settingsPreviewHover2 = val6.AddComponent<SettingsPreviewHover>();
					icons.Add(settingsPreviewHover2);
					Image val7 = val6.AddComponent<Image>();
					((Graphic)val7).raycastTarget = true;
					((Graphic)AddInsetImage(val6.transform, "plate", 1f)).color = new Color(0.12f, 0.11f, 0.16f, 0.96f);
					ConfigureImage(AddInsetImage(val6.transform, "item", 6f), val5);
					Slider val8 = value.Get("brightness." + text)?.slider;
					settingsPreviewHover2.Initialize(this, val5, val7, val8, ((Object)(object)scroll != (Object)null) ? scroll.viewport : null);
					LayoutElement obj = val6.AddComponent<LayoutElement>();
					float minWidth = (obj.preferredWidth = 42f);
					obj.minWidth = minWidth;
					minWidth = (obj.preferredHeight = 42f);
					obj.minHeight = minWidth;
					minWidth = (obj.flexibleHeight = 0f);
					obj.flexibleWidth = minWidth;
					if ((Object)(object)val8 != (Object)null)
					{
						MoveSlider(value, text, val3.root.transform.parent);
						SettingsPreviewHover settingsPreviewHover3 = ((Component)val8).gameObject.AddComponent<SettingsPreviewHover>();
						icons.Add(settingsPreviewHover3);
						settingsPreviewHover3.InitializeSlider(this, val5, val8, ((Object)(object)scroll != (Object)null) ? scroll.viewport : null);
					}
				}
			}
		}
		if ((Object)(object)scroll != (Object)null)
		{
			((UnityEvent<Vector2>)(object)scroll.onValueChanged).AddListener((UnityAction<Vector2>)OnScrolled);
		}
		if ((Object)(object)scroll != (Object)null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
		}
	}

	private void MoveSlider(CustomUIWindow value, string id, Transform itemRow)
	{
		GameObject val = value.Get("brightness." + id)?.root;
		GameObject val2 = value.Get("show." + id)?.root;
		if (!((Object)(object)val == (Object)null) && !((Object)(object)val2 == (Object)null))
		{
			Transform parent = val.transform.parent;
			sliderRows.Add((val.transform, parent, val.transform.GetSiblingIndex()));
			val.transform.SetParent(itemRow, false);
			val.transform.SetSiblingIndex(val2.transform.GetSiblingIndex());
			((Component)parent).gameObject.SetActive(false);
		}
	}

	private void AddBrightnessHint(CustomUIWindow value)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected O, but got Unknown
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		CustomUIElement val = value.Get("section_Item display");
		if (!((Object)(object)val?.root == (Object)null) && !((Object)(object)val.text == (Object)null))
		{
			Transform parent = val.root.transform.parent;
			brightnessHint = new GameObject("durability_brightness_hint", new Type[1] { typeof(RectTransform) });
			brightnessHint.transform.SetParent(parent.parent, false);
			brightnessHint.transform.SetSiblingIndex(parent.GetSiblingIndex() + 1);
			TextMeshProUGUI obj = brightnessHint.AddComponent<TextMeshProUGUI>();
			((TMP_Text)obj).font = ((TMP_Text)val.text).font;
			((TMP_Text)obj).fontSharedMaterial = ((TMP_Text)val.text).fontSharedMaterial;
			((TMP_Text)obj).fontSize = 16f;
			((Graphic)obj).color = ((Graphic)val.text).color;
			((TMP_Text)obj).alignment = (TextAlignmentOptions)257;
			((TMP_Text)obj).enableWordWrapping = true;
			((TMP_Text)obj).margin = new Vector4(0f, 4f, 0f, 8f);
			((Graphic)obj).raycastTarget = false;
			Locale currentLocale = ModHelper.GetCurrentLocale();
			object localeCode;
			if (currentLocale == null)
			{
				localeCode = null;
			}
			else
			{
				LocaleIdentifier identifier = currentLocale.Identifier;
				localeCode = identifier.Code;
			}
			((TMP_Text)obj).text = DisplaySettings.BrightnessHint((string?)localeCode);
		}
	}

	private static Image AddInsetImage(Transform parent, string name, float inset)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new Type[1] { typeof(RectTransform) });
		val.transform.SetParent(parent, false);
		RectTransform val2 = (RectTransform)val.transform;
		val2.anchorMin = Vector2.zero;
		val2.anchorMax = Vector2.one;
		val2.offsetMin = new Vector2(inset, inset);
		val2.offsetMax = new Vector2(0f - inset, 0f - inset);
		Image obj = val.AddComponent<Image>();
		((Graphic)obj).raycastTarget = false;
		return obj;
	}

	internal void Show(SettingsPreviewHover owner)
	{
		if (failed || !ModEntry.Enabled || !owner.IsPointerOver || window == null || !window.IsVisible || (Object)(object)manager == (Object)null)
		{
			return;
		}
		int brightness = owner.Brightness;
		if ((Object)(object)hovered == (Object)(object)owner && (Object)(object)popup != (Object)null && popup.activeSelf && shownBrightness == brightness)
		{
			return;
		}
		try
		{
			if ((Object)(object)popup == (Object)null)
			{
				BuildPopup();
			}
			if (owner.IsPitcher)
			{
				for (int i = 0; i < PitcherStates.Length; i++)
				{
					Sprite val = FilterAlertArtwork.Get(owner.Source, PitcherStates[i]);
					if ((Object)(object)val == (Object)null)
					{
						Hide();
						return;
					}
					pitcherImages[i].sprite = val;
				}
			}
			else
			{
				usedImage.sprite = null;
				artworkCache.ClearVariants();
				Sprite val2 = SettingsArtwork.RemainingThird(owner.Source, brightness, artworkCache);
				if ((Object)(object)val2 == (Object)null)
				{
					Hide();
					return;
				}
				fullImage.sprite = owner.Source;
				usedImage.sprite = val2;
			}
			itemRow.SetActive(!owner.IsPitcher);
			pitcherRow.SetActive(owner.IsPitcher);
			if ((Object)(object)hovered != (Object)null && (Object)(object)hovered != (Object)(object)owner)
			{
				hovered.ResetHover();
			}
			hovered = owner;
			shownBrightness = brightness;
			manager.FollowDock(popup.transform);
			popup.SetActive(true);
			popup.transform.SetAsLastSibling();
			LayoutRebuilder.ForceRebuildLayoutImmediate(popupRect);
			((Behaviour)this).enabled = true;
			Position();
		}
		catch (Exception ex)
		{
			failed = true;
			Hide();
			ModLog? log = ModEntry.Log;
			if (log != null)
			{
				log.Warning((object)("Cannot show settings preview: " + ex.Message));
			}
		}
	}

	internal void Refresh(SettingsPreviewHover owner)
	{
		if ((Object)(object)hovered != (Object)(object)owner)
		{
			Show(owner);
		}
	}

	internal void Hide(SettingsPreviewHover owner)
	{
		if ((Object)(object)hovered == (Object)(object)owner)
		{
			Hide();
		}
	}

	private void Hide()
	{
		SettingsPreviewHover settingsPreviewHover = hovered;
		hovered = null;
		if ((Object)(object)settingsPreviewHover != (Object)null)
		{
			settingsPreviewHover.ResetHover();
		}
		if ((Object)(object)popup != (Object)null)
		{
			popup.SetActive(false);
		}
		((Behaviour)this).enabled = false;
	}

	private void OnScrolled(Vector2 _)
	{
		Hide();
	}

	private void LateUpdate()
	{
		if (!ModEntry.Enabled || (Object)(object)hovered == (Object)null || !((Behaviour)hovered).isActiveAndEnabled || !hovered.IsPointerOver || window == null || !window.IsVisible || (Object)(object)manager == (Object)null)
		{
			Hide();
			return;
		}
		Show(hovered);
		Position();
	}

	private void Position()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)popupRect == (Object)null))
		{
			float x = ((Transform)popupRect).lossyScale.x;
			Rect rect = popupRect.rect;
			float num = rect.width * x;
			rect = popupRect.rect;
			Vector3 tooltipPositionScreenBounds = UIHelper.GetTooltipPositionScreenBounds(num, rect.height * x);
			tooltipPositionScreenBounds.z = ((Transform)popupRect).position.z;
			((Transform)popupRect).position = tooltipPositionScreenBounds;
		}
	}

	private void BuildPopup()
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Expected O, but got Unknown
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Expected O, but got Unknown
		popup = CustomUIManager.BuildDefaultTooltip(manager.GetLayerRoot("overlay"));
		((Object)popup).name = "item_durability_settings_preview";
		popupRect = (RectTransform)popup.transform;
		CanvasGroup obj = popup.AddComponent<CanvasGroup>();
		bool blocksRaycasts = (obj.interactable = false);
		obj.blocksRaycasts = blocksRaycasts;
		((Component)popup.GetComponentInChildren<TextMeshProUGUI>(true)).gameObject.SetActive(false);
		CustomUIBuilder val = new CustomUIBuilder(manager, new CustomUIWindow
		{
			root = popup,
			useMetaPrefabs = window.useMetaPrefabs
		});
		val.BeginRow(12f, (TextAnchor)4);
		itemRow = ((Component)val.CurrentContainer).gameObject;
		AddSample(val, "full");
		fullImage = val.Handle.Get("full").image;
		val.AddLabel("→", (string)null);
		val.Last.SetPreferredSize(28f, 128f);
		((TMP_Text)val.Last.text).fontSize = 28f;
		((TMP_Text)val.Last.text).alignment = (TextAlignmentOptions)514;
		AddSample(val, "used");
		usedImage = val.Handle.Get("used").image;
		val.End();
		val.BeginRow(10f, (TextAnchor)4);
		pitcherRow = ((Component)val.CurrentContainer).gameObject;
		for (int i = 0; i < pitcherImages.Length; i++)
		{
			if (i > 0)
			{
				val.AddLabel("→", (string)null);
				val.Last.SetPreferredSize(20f, 128f);
				((TMP_Text)val.Last.text).fontSize = 22f;
				((TMP_Text)val.Last.text).alignment = (TextAlignmentOptions)514;
			}
			string text = "pitcher_" + i;
			AddSample(val, text, 96f);
			pitcherImages[i] = val.Handle.Get(text).image;
		}
		val.End();
		pitcherRow.SetActive(false);
		Graphic[] componentsInChildren = popup.GetComponentsInChildren<Graphic>(true);
		for (int j = 0; j < componentsInChildren.Length; j++)
		{
			componentsInChildren[j].raycastTarget = false;
		}
	}

	private static void AddSample(CustomUIBuilder builder, string id, float width = 128f)
	{
		builder.AddImage((Sprite)null, width, 128f, id);
		ConfigureImage(builder.Last.image, null);
	}

	private static void ConfigureImage(Image image, Sprite? sprite)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		image.sprite = sprite;
		((Graphic)image).color = Color.white;
		image.type = Image.Type.Simple;
		image.preserveAspect = true;
		((Graphic)image).raycastTarget = false;
	}

	private void OnDisable()
	{
		Hide();
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			Hide();
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			Hide();
		}
	}

	private void OnDestroy()
	{
		Release();
		if ((Object)(object)current == (Object)(object)this)
		{
			current = null;
		}
	}

	private void Release()
	{
		Hide();
		if ((Object)(object)scroll != (Object)null)
		{
			((UnityEvent<Vector2>)(object)scroll.onValueChanged).RemoveListener((UnityAction<Vector2>)OnScrolled);
		}
		scroll = null;
		foreach (SettingsPreviewHover icon in icons)
		{
			if (!((Object)(object)icon == (Object)null))
			{
				icon.Release();
				if (icon.IsPitcher || icon.IsSlider)
				{
					Object.Destroy((Object)(object)icon);
				}
				else
				{
					Object.Destroy((Object)(object)((Component)icon).gameObject);
				}
			}
		}
		icons.Clear();
		foreach (var (val, val2, siblingIndex) in sliderRows)
		{
			if (!((Object)(object)val == (Object)null) && !((Object)(object)val2 == (Object)null))
			{
				val.SetParent(val2, false);
				val.SetSiblingIndex(siblingIndex);
				((Component)val2).gameObject.SetActive(true);
			}
		}
		sliderRows.Clear();
		if ((Object)(object)brightnessHint != (Object)null)
		{
			Object.Destroy((Object)(object)brightnessHint);
		}
		brightnessHint = null;
		if ((Object)(object)usedImage != (Object)null)
		{
			usedImage.sprite = null;
		}
		artworkCache.Clear();
		if ((Object)(object)popup != (Object)null)
		{
			Object.Destroy((Object)(object)popup);
		}
		popup = null;
	}
}
