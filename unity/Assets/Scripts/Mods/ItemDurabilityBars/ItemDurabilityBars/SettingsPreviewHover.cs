using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ItemDurabilityBars;

public sealed class SettingsPreviewHover : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerMoveHandler, IPointerClickHandler
{
	private static readonly Color BorderIdle = new Color(0.29f, 0.32f, 0.37f, 0.9f);

	private static readonly Color BorderHover = new Color(0.54f, 0.75f, 0.73f, 1f);

	private SettingsPreview? preview;

	private Image? frame;

	private RectTransform? iconRect;

	private RectTransform? viewport;

	private PointerEventData? pointer;

	private TMP_Text? linkText;

	private TMPIconHover? nativeHover;

	private bool nativeHoverEnabled;

	private Slider? brightnessSlider;

	internal Sprite Source { get; private set; }

	internal bool IsPitcher { get; private set; }

	internal bool IsSlider { get; private set; }

	internal int Brightness
	{
		get
		{
			if (!((Object)(object)brightnessSlider != (Object)null))
			{
				return 0;
			}
			return Mathf.RoundToInt(brightnessSlider.value);
		}
	}

	internal bool IsPointerOver
	{
		get
		{
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0078: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
			//IL_011e: Unknown result type (might be due to invalid IL or missing references)
			//IL_011f: Unknown result type (might be due to invalid IL or missing references)
			if (!Application.isFocused || pointer == null || (Object)(object)iconRect == (Object)null)
			{
				return false;
			}
			if (pointer.dragging)
			{
				if (IsSlider && MInput.GetMouseButton(0) && (Object)(object)pointer.pointerDrag != (Object)null)
				{
					return pointer.pointerDrag.transform.IsChildOf(((Component)this).transform);
				}
				return false;
			}
			RaycastResult pointerCurrentRaycast = pointer.pointerCurrentRaycast;
			GameObject gameObject = pointerCurrentRaycast.gameObject;
			if ((Object)(object)gameObject == (Object)null || (IsSlider ? (!gameObject.transform.IsChildOf(((Component)this).transform)) : ((Object)(object)gameObject != (Object)(object)((Component)this).gameObject)))
			{
				return false;
			}
			Camera enterEventCamera = pointer.enterEventCamera;
			Vector2 val = (Vector2)(MInput.mousePosition);
			if (!RectTransformUtility.RectangleContainsScreenPoint(iconRect, val, enterEventCamera) || ((Object)(object)viewport != (Object)null && !RectTransformUtility.RectangleContainsScreenPoint(viewport, val, enterEventCamera)))
			{
				return false;
			}
			if (!IsPitcher)
			{
				return true;
			}
			if ((Object)(object)linkText == (Object)null)
			{
				return false;
			}
			int num = TMP_TextUtilities.FindIntersectingLink(linkText, (Vector2)(val), enterEventCamera);
			if (num >= 0)
			{
				return linkText.textInfo.linkInfo[num].GetLinkID() == "modcfg:item_durability_bars:alert.spent_filter";
			}
			return false;
		}
	}

	internal void Initialize(SettingsPreview owner, Sprite source, Image border, Slider? slider, RectTransform? visibleArea)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		preview = owner;
		Source = source;
		frame = border;
		((Graphic)frame).color = BorderIdle;
		iconRect = (RectTransform)((Component)this).transform;
		viewport = visibleArea;
		brightnessSlider = slider;
	}

	internal void InitializeSlider(SettingsPreview owner, Sprite source, Slider slider, RectTransform? visibleArea)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Expected O, but got Unknown
		preview = owner;
		Source = source;
		IsSlider = true;
		brightnessSlider = slider;
		iconRect = (RectTransform)((Component)slider).transform;
		viewport = visibleArea;
		((UnityEvent<float>)(object)slider.onValueChanged).AddListener((UnityAction<float>)OnBrightnessChanged);
	}

	private void OnBrightnessChanged(float _)
	{
		if ((Object)(object)preview != (Object)null)
		{
			preview.Refresh(this);
		}
	}

	internal void InitializeLink(SettingsPreview owner, Sprite source, TMP_Text label, RectTransform? visibleArea)
	{
		preview = owner;
		Source = source;
		IsPitcher = true;
		linkText = label;
		iconRect = label.rectTransform;
		viewport = visibleArea;
		nativeHover = ((Component)label).GetComponent<TMPIconHover>();
		if ((Object)(object)nativeHover != (Object)null)
		{
			nativeHoverEnabled = ((Behaviour)nativeHover).enabled;
			((Behaviour)nativeHover).enabled = false;
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		Show(eventData);
	}

	public void OnPointerMove(PointerEventData eventData)
	{
		Show(eventData);
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Invalid comparison between Unknown and I4
		if (IsSlider && (int)eventData.button == 1 && !((Object)(object)brightnessSlider == (Object)null) && ((Selectable)brightnessSlider).IsInteractable())
		{
			brightnessSlider.value = 0f;
			Show(eventData);
			((AbstractEventData)eventData).Use();
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (!IsSlider || !IsPointerOver)
		{
			Hide();
		}
	}

	private void OnDisable()
	{
		Hide();
	}

	private void Hide()
	{
		ResetHover();
		if ((Object)(object)preview != (Object)null)
		{
			preview.Hide(this);
		}
	}

	internal void ResetHover()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)frame != (Object)null)
		{
			((Graphic)frame).color = BorderIdle;
		}
		pointer = null;
	}

	private void Show(PointerEventData eventData)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		pointer = eventData;
		if (!IsPointerOver)
		{
			Hide();
			return;
		}
		if ((Object)(object)frame != (Object)null)
		{
			((Graphic)frame).color = BorderHover;
		}
		if ((Object)(object)preview != (Object)null)
		{
			preview.Show(this);
		}
	}

	internal void Release()
	{
		((Behaviour)this).enabled = false;
		preview = null;
		pointer = null;
		if (IsSlider && (Object)(object)brightnessSlider != (Object)null)
		{
			((UnityEvent<float>)(object)brightnessSlider.onValueChanged).RemoveListener((UnityAction<float>)OnBrightnessChanged);
		}
		brightnessSlider = null;
		if ((Object)(object)nativeHover != (Object)null)
		{
			((Behaviour)nativeHover).enabled = nativeHoverEnabled;
		}
		nativeHover = null;
	}
}
