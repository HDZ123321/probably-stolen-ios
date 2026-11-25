using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalAssistant;

internal sealed class SettingsWindow
{
	private readonly ModEntry owner;

	private readonly WindowChrome chrome;

	private CustomUIWindow main;

	private CustomUIWindow detail;

	private CustomUIWindow rightClickReminder;

	private CustomUIElement rightClickToggle;

	private object lastContext;

	private ItemContextHandler lastHandler;

	private Harmony harmony;

	private bool redraw;

	private static SettingsWindow active;

	private static int consumedFrame = -1;

	private static readonly FieldInfo CurrentItem = typeof(ItemContextHandler).GetField("currentItem", BindingFlags.Instance | BindingFlags.NonPublic);

	internal SettingsWindow(ModEntry entry, WindowChrome style)
	{
		owner = entry;
		chrome = style;
	}

	internal void Enable()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected O, but got Unknown
		active = this;
		harmony = new Harmony("kale.appraisal_assistant.settings-input");
		harmony.Patch((MethodBase)typeof(StoreUIManager).GetMethod("ResolveEscape"), new HarmonyMethod(typeof(SettingsWindow).GetMethod("StoreEscape", BindingFlags.Static | BindingFlags.NonPublic)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		harmony.Patch((MethodBase)typeof(CustomUIManager).GetMethod("HandleEscape", BindingFlags.Instance | BindingFlags.NonPublic), new HarmonyMethod(typeof(SettingsWindow).GetMethod("CustomEscape", BindingFlags.Static | BindingFlags.NonPublic)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
	}

	private static bool StoreEscape(ref bool __result)
	{
		if (!ConsumeEscape())
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static bool CustomEscape()
	{
		return !ConsumeEscape();
	}

	private static bool ConsumeEscape()
	{
		try
		{
			if (!MInput.GetKeyDown((KeyCode)27))
			{
				return false;
			}
			if (consumedFrame == Time.frameCount)
			{
				return true;
			}
			if (active == null || StoreUIManager.IsTextFieldFocused() || NativeInputHasPriority())
			{
				return false;
			}
			CustomUIWindow val = (IsOpen(active.rightClickReminder) ? active.rightClickReminder : (IsOpen(active.detail) ? active.detail : active.main));
			if (!IsOpen(val) || !val.root.activeInHierarchy || (Object)(object)val.root.transform.parent == (Object)null)
			{
				return false;
			}
			Transform parent = val.root.transform.parent;
			for (int num = parent.childCount - 1; num > val.root.transform.GetSiblingIndex(); num--)
			{
				if (((Component)parent.GetChild(num)).gameObject.activeInHierarchy)
				{
					return false;
				}
			}
			if (OtherLayerMayOwnEscape(val))
			{
				return false;
			}
			consumedFrame = Time.frameCount;
			if (val == active.rightClickReminder)
			{
				active.CloseRightClickReminder();
			}
			else if (val == active.detail)
			{
				active.CloseDetail();
			}
			else
			{
				active.Close();
			}
			return true;
		}
		catch
		{
			consumedFrame = -1;
			return false;
		}
	}

	private static bool NativeInputHasPriority()
	{
		StoreUIManager instance = StoreUIManager.Instance;
		EndOfDayUIManager instance2 = EndOfDayUIManager.Instance;
		if ((Object)(object)instance == (Object)null || (Object)(object)instance.gameOptionUIManager == (Object)null || (Object)(object)instance.escapeUIManager == (Object)null || (Object)(object)instance.escapeUIManager.menuPanel == (Object)null || (Object)(object)instance2 == (Object)null)
		{
			return true;
		}
		if (RunSummaryUI.IsOpen || instance.gameOptionUIManager.IsOpen || instance2.IsOpen || instance.escapeUIManager.menuPanel.activeSelf || WildNetworkUI.IsOpen || ((Object)(object)ItemSelectHandler.current != (Object)null && ItemSelectHandler.current.IsEquipped) || ((Object)(object)ItemMultiSelectHandler.current != (Object)null && ItemMultiSelectHandler.current.HasSelection) || ((Object)(object)ItemMouseDragHandler.current != (Object)null && ItemMouseDragHandler.current.IsDraggingItem))
		{
			return true;
		}
		OverlayHandler current = OverlayHandler.current;
		if ((Object)(object)current == (Object)null)
		{
			return false;
		}
		FieldInfo field = typeof(OverlayHandler).GetField("currentCancelAction", BindingFlags.Instance | BindingFlags.NonPublic);
		if (!(field == null))
		{
			return field.GetValue(current) != null;
		}
		return true;
	}

	private static bool OtherLayerMayOwnEscape(CustomUIWindow top)
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return true;
		}
		FieldInfo field = typeof(CustomUIManager).GetField("windowOrder", BindingFlags.Instance | BindingFlags.NonPublic);
		List<CustomUIWindow> list = ((field != null) ? (field.GetValue(instance) as List<CustomUIWindow>) : null);
		if (list == null)
		{
			return true;
		}
		foreach (CustomUIWindow item in list)
		{
			if (IsOpen(item) && item.closeOnEscape && item.root.activeInHierarchy && (Object)(object)item.root.transform.parent != (Object)(object)top.root.transform.parent)
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsOpen(CustomUIWindow w)
	{
		if (w != null && w.IsAlive)
		{
			return w.IsVisible;
		}
		return false;
	}

	internal void Poll()
	{
		if (redraw)
		{
			redraw = false;
			if (IsOpen(main))
			{
				Open();
			}
		}
		ItemContextHandler current = ItemContextHandler.current;
		object obj;
		if (!((Object)(object)current != (Object)null) || !(CurrentItem != null))
		{
			obj = null;
		}
		else
		{
			object? value = CurrentItem.GetValue(current);
			obj = ((value is GameItem) ? value : null);
		}
		GameItem val = (GameItem)obj;
		bool flag = current != lastHandler || val != lastContext;
		lastHandler = current;
		lastContext = val;
		if (!IsOpen(main))
		{
			CloseDetail();
			CloseRightClickReminder();
		}
		if (owner.RightClickSettings.Value && flag && val != null && !(val.identifier != "magnifier") && !IsOpen(main))
		{
			Open();
		}
	}

	internal void Open()
	{
		Close();
		CustomUIBuilder val = CustomUIManager.Window("kale.appraisal_assistant.settings", owner.Text("鉴定设置", "Inspector Settings"), "overlay").SetSize(400f, 300f).SetDraggable(true)
			.SetCloseOnEscape(false);
		main = val.Handle;
		val.BeginColumn(8f, (TextAnchor)0);
		Row(val, owner.Text("真假鉴定", "Authenticity check"), owner.Authenticity, 0);
		Row(val, owner.Text("价值鉴定", "Value appraisal"), owner.Value, 1);
		Row(val, owner.Text("改造体警告", "Augmented alert"), owner.Augmented, 2);
		Row(val, owner.Text("通缉犯警告", "Wanted alert"), owner.Wanted, -1);
		Row(val, owner.Text("荧光莓品质显示", "Wine berry quality display"), owner.Berry, 3);
		Toggle(val, owner.Text("右键放大镜打开设置", "Right-click magnifier opens settings"), owner.RightClickSettings, ChangeRightClickSettings);
		rightClickToggle = val.Last;
		val.End();
		val.Center().OnClose((Action)delegate
		{
			CloseDetail();
			CloseRightClickReminder();
		}).Show();
		CustomUIBuilder.RebuildLayout(main.Rect);
		float preferredHeight = LayoutUtility.GetPreferredHeight(main.Rect);
		if (preferredHeight > 0f && !float.IsNaN(preferredHeight) && !float.IsInfinity(preferredHeight))
		{
			main.SetSize(400f, Mathf.Ceil(preferredHeight));
		}
		chrome.Attach(main);
	}

	private void Row(CustomUIBuilder b, string label, ConfigEntry<bool> setting, int kind)
	{
		AddSettingsRow(b, CustomUIManager.Instance, label, setting, kind switch
		{
			3 => "tgl_berry_quality", 
			2 => "tgl_aug", 
			1 => "tgl_val", 
			0 => "tgl_auth", 
			_ => "tgl_wanted", 
		}, (kind >= 0) ? new int?(kind) : ((int?)null));
	}

	private void OpenDetail(int kind)
	{
		if (IsOpen(main))
		{
			CloseRightClickReminder();
			CloseDetail();
			string[] array = new string[4] { "真假鉴定 · 详细设置", "价值鉴定 · 详细设置", "改造体警告 · 详细设置", "荧光莓品质 · 详细设置" };
			string[] array2 = new string[4] { "Authenticity check - Details", "Value appraisal - Details", "Augmented alert - Details", "Wine berry quality - Details" };
			CustomUIBuilder val = CustomUIManager.Window("kale.appraisal_assistant.settings.details", owner.Text(array[kind], array2[kind]), "overlay").SetSize(360f, (float)((kind == 1 || kind == 2) ? 148 : 112)).SetDraggable(true)
				.SetCloseOnEscape(false);
			detail = val.Handle;
			val.BeginColumn(8f, (TextAnchor)0);
			if (kind == 0)
			{
				Toggle(val, owner.Text("解析模式", "Explanation mode"), owner.AuthDetails);
			}
			if (kind == 1)
			{
				Toggle(val, owner.Text("解析模式", "Explanation mode"), owner.ValueDetails);
				Toggle(val, owner.Text("启用填入估价", "Enable Fill estimate"), owner.FillEstimate);
				Toggle(val, owner.Text("启用填入并提交估价", "Enable Fill and submit estimate"), owner.SubmitEstimate);
			}
			if (kind == 2)
			{
				Toggle(val, owner.Text("解析模式", "Explanation mode"), owner.AugDetails);
				Toggle(val, owner.Text("显示压力值", "Show pressure value"), owner.AugPressure);
			}
			if (kind == 3)
			{
				Toggle(val, owner.Text("显示酿酒品质值", "Show brewing quality value"), owner.BerryValue);
			}
			val.End().Center().Show();
			chrome.Attach(detail);
			CustomUIBuilder.RebuildLayout(detail.Rect);
			float preferredHeight = LayoutUtility.GetPreferredHeight(detail.Rect);
			if (preferredHeight > 0f && !float.IsNaN(preferredHeight) && !float.IsInfinity(preferredHeight))
			{
				detail.SetSize(360f, Mathf.Ceil(preferredHeight));
			}
		}
	}

	private void ChangeRightClickSettings(bool value)
	{
		if (value || !owner.RightClickSettings.Value)
		{
			CloseRightClickReminder();
			owner.RightClickSettings.Set(value);
			return;
		}
		CustomUIElement obj = rightClickToggle;
		if (obj != null)
		{
			obj.SetBool(true, false);
		}
		if (!IsOpen(rightClickReminder))
		{
			string text = Localization.Native(owner.Locale, "MainMenu", "mods") ?? owner.Text("改装件", "Mods");
			string text2 = Localization.Native(owner.Locale, "UI", "esc_main_menu") ?? owner.Text("主菜单", "Main Menu");
			string text3 = owner.Text("关闭后，右键放大镜将不再打开鉴定助手设置。", "After disabling this option, right-clicking the magnifier will no longer open Appraisal Assistant settings.") + "\n\n" + string.Format(owner.Text("如需重新开启，请返回游戏的「{0}」，进入「{1}」，找到「{2}」，点击设置齿轮，再开启「{3}」。", "To enable it again, return to {0}, open {1}, find {2}, click its settings gear, and enable “{3}”."), text2, text, owner.Text("鉴定助手", "Appraisal Assistant"), owner.Text("右键放大镜打开设置", "Right-click magnifier opens settings"));
			CustomUIBuilder val = CustomUIManager.Window("kale.appraisal_assistant.settings.right-click-reminder", owner.Text("关闭后如何重新开启", "How to enable it again"), "overlay").SetSize(440f, 240f).SetDraggable(true)
				.SetCloseOnEscape(false);
			rightClickReminder = val.Handle;
			val.BeginColumn(12f, (TextAnchor)0);
			val.AddLabel(text3, (string)null);
			NativeLocalization.ApplyFont((TMP_Text)(object)val.Last.text, owner.Locale);
			SetSettingsElementSize(val.Last, 396f, 28f, 1f);
			val.AddButton(owner.Text("知道了", "Got it"), (Action)ConfirmRightClickDisable, (string)null);
			NativeLocalization.ApplyFont((TMP_Text)(object)val.Last.text, owner.Locale);
			SetSettingsElementSize(val.Last, 396f, 28f, 1f);
			val.End().Center().Show();
			CustomUIBuilder.RebuildLayout(rightClickReminder.Rect);
			float preferredHeight = LayoutUtility.GetPreferredHeight(rightClickReminder.Rect);
			if (preferredHeight > 0f && !float.IsNaN(preferredHeight) && !float.IsInfinity(preferredHeight))
			{
				rightClickReminder.SetSize(440f, Mathf.Ceil(preferredHeight));
			}
			chrome.Attach(rightClickReminder);
		}
	}

	private void ConfirmRightClickDisable()
	{
		if (IsOpen(main) && IsOpen(rightClickReminder))
		{
			owner.RightClickSettings.Set(false);
			CustomUIElement obj = rightClickToggle;
			if (obj != null)
			{
				obj.SetBool(false, false);
			}
			CloseRightClickReminder();
		}
	}

	private void CloseRightClickReminder()
	{
		CustomUIWindow val = rightClickReminder;
		rightClickReminder = null;
		if (val != null && val.IsAlive)
		{
			val.onClose = null;
			val.Close();
		}
	}

	private void Toggle(CustomUIBuilder b, string label, ConfigEntry<bool> setting, Action<bool> onChanged = null)
	{
		b.AddToggle(label, setting.Value, (Action<bool>)delegate(bool value)
		{
			if (onChanged != null)
			{
				onChanged(value);
			}
			else
			{
				setting.Set(value);
			}
		}, (string)null);
		if (b.Last != null)
		{
			NativeLocalization.ApplyFont((TMP_Text)(object)b.Last.text, owner.Locale);
			SetSettingsElementSize(b.Last, 316f, 28f, 1f);
		}
	}

	internal void CloseDetail()
	{
		CustomUIWindow val = detail;
		detail = null;
		if (val != null && val.IsAlive)
		{
			val.onClose = null;
			val.Close();
		}
	}

	internal void Close()
	{
		CloseRightClickReminder();
		CloseDetail();
		rightClickToggle = null;
		CustomUIWindow val = main;
		main = null;
		if (val != null && val.IsAlive)
		{
			val.onClose = null;
			val.Close();
		}
	}

	internal void Reset()
	{
		Close();
		lastContext = null;
		lastHandler = null;
	}

	internal void RefreshLanguage()
	{
		redraw = true;
	}

	internal void Shutdown()
	{
		Reset();
		if (active == this)
		{
			active = null;
			consumedFrame = -1;
		}
		if (harmony != null)
		{
			harmony.UnpatchAll("kale.appraisal_assistant.settings-input");
			harmony = null;
		}
	}

	private void AddSettingsToggle(CustomUIBuilder builder, string label, ConfigEntry<bool> entry, string id, Action<bool> onChanged = null)
	{
		builder.AddToggle(label, entry.Value, (Action<bool>)delegate(bool v)
		{
			entry.Set(v);
			onChanged?.Invoke(v);
		}, id);
		if (builder.Last != null)
		{
			NativeLocalization.ApplyFont((TMP_Text)(object)builder.Last.text, owner.Locale);
		}
	}

	private void AddSettingsRow(CustomUIBuilder builder, CustomUIManager ui, string label, ConfigEntry<bool> entry, string id, int? detail, Action<bool> onChanged = null)
	{
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		builder.BeginRow(8f, (TextAnchor)0);
		AddSettingsToggle(builder, label, entry, id, onChanged);
		SetSettingsElementSize(builder.Last, 235f, 28f, 1f);
		if (detail.HasValue)
		{
			Action action = delegate
			{
				OpenDetail(detail.Value);
			};
			builder.AddButton(owner.Text("详细设置…", "Details…"), action, id + "_details");
			if (builder.Last != null)
			{
				NativeLocalization.ApplyFont((TMP_Text)(object)builder.Last.text, owner.Locale);
			}
			SetSettingsElementSize(builder.Last, 105f, 28f, 0f);
		}
		if (builder.Last != null)
		{
			Transform parent = builder.Last.root.transform.parent;
			HorizontalLayoutGroup component = ((Component)parent).GetComponent<HorizontalLayoutGroup>();
			if ((Object)(object)component == (Object)null)
			{
				throw new InvalidOperationException("设置行缺少水平布局");
			}
			((LayoutGroup)component).childAlignment = (TextAnchor)3;
			bool childControlWidth = (((HorizontalOrVerticalLayoutGroup)component).childControlHeight = true);
			((HorizontalOrVerticalLayoutGroup)component).childControlWidth = childControlWidth;
			childControlWidth = (((HorizontalOrVerticalLayoutGroup)component).childForceExpandHeight = false);
			((HorizontalOrVerticalLayoutGroup)component).childForceExpandWidth = childControlWidth;
			LayoutElement val = ((Component)parent).GetComponent<LayoutElement>();
			if ((Object)(object)val == (Object)null)
			{
				val = ((Component)parent).gameObject.AddComponent<LayoutElement>();
			}
			float num = 28f;
			foreach (Transform item in parent)
			{
				LayoutElement component2 = ((Component)item).GetComponent<LayoutElement>();
				if ((Object)(object)component2 != (Object)null)
				{
					num = Math.Max(num, component2.preferredHeight);
				}
			}
			LayoutElement obj = val;
			float minHeight = (val.preferredHeight = num);
			obj.minHeight = minHeight;
			val.flexibleWidth = 1f;
			val.flexibleHeight = 0f;
		}
		builder.End();
	}

	private static void SetSettingsElementSize(CustomUIElement element, float width, float height, float flexibleWidth)
	{
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		if (element != null)
		{
			GameObject root = element.root;
			LayoutElement val = root.GetComponent<LayoutElement>();
			if ((Object)(object)val == (Object)null)
			{
				val = root.AddComponent<LayoutElement>();
			}
			val.minWidth = ((flexibleWidth > 0f) ? 0f : width);
			val.preferredWidth = width;
			if ((Object)(object)element.text != (Object)null)
			{
				((TMP_Text)element.text).enableWordWrapping = true;
				height = Math.Max(height, Mathf.Ceil(((TMP_Text)element.text).GetPreferredValues(((TMP_Text)element.text).text, width - 30f, float.PositiveInfinity).y) + 6f);
			}
			LayoutElement obj = val;
			float minHeight = (val.preferredHeight = height);
			obj.minHeight = minHeight;
			val.flexibleWidth = flexibleWidth;
			val.flexibleHeight = 0f;
		}
	}
}
