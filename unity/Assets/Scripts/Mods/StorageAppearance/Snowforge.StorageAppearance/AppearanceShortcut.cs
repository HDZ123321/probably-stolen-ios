using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snowforge.StorageAppearance;

internal static class AppearanceShortcut
{
	private sealed class KeyDraft
	{
		internal CustomUIElement Button;

		internal KeyCode Key;

		internal void Set(KeyCode key)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			Key = key;
			Button.SetText(KeyBindHelper.KeyName(key));
		}
	}

	private const KeyCode DefaultKey = (KeyCode)288;

	private const string SettingsWindowId = "mod_config:sfi.storageappearance";

	private const string CaptureWindowId = "sfi.storageappearance.capture-shortcut";

	private static readonly KeyCode[] KeyboardKeys = ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Where(IsBindable).Distinct().ToArray();

	private static readonly ConditionalWeakTable<CustomUIElement, KeyDraft> Drafts = new ConditionalWeakTable<CustomUIElement, KeyDraft>();

	private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

	private static ConfigEntry<bool> enabled;

	private static ConfigEntry<string> binding;

	private static KeyCode shortcut = (KeyCode)288;

	private static CustomUIWindow captureWindow;

	private static KeyDraft capturing;

	private static int captureFrame;

	private static int captureEndFrame = -1;

	internal static bool SuppressGameHotkeys
	{
		get
		{
			if (capturing == null)
			{
				return captureEndFrame == Time.frameCount;
			}
			return true;
		}
	}

	internal static void RegisterSettings()
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		if (binding == null)
		{
			ModConfig config = ModHelper.GetConfig("sfi.storageappearance");
			enabled = config.Define("appearance_hotkey_enabled", true, "General", (Func<string>)(() => StorageAppearanceMod.Text("hotkey_enabled", "Enable appearance shortcut")), (Func<string>)(() => StorageAppearanceMod.Text("hotkey_help", "Hover over a supported container and press the assigned key to open Appearance.")), false);
			binding = config.Define("appearance_hotkey_key", ((object)(KeyCode)288/*cast due to constrained. prefix*/).ToString(), "General", (Func<string>)(() => StorageAppearanceMod.Text("hotkey_key", "Appearance shortcut")), (string[])null, (Func<string>)null, false);
			shortcut = ParseKey(binding.Value);
			binding.OnChanged += delegate(string value)
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				shortcut = ParseKey(value);
			};
		}
	}

	private static bool IsBindable(KeyCode key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Invalid comparison between Unknown and I4
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Invalid comparison between Unknown and I4
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		if ((int)key > 0 && (int)key < 323)
		{
			return !KeyBindHelper.IsReserved(key);
		}
		return false;
	}

	private static KeyCode ParseKey(string value)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (!Enum.TryParse<KeyCode>(value, out KeyCode result) || !Enum.IsDefined(typeof(KeyCode), result) || !IsBindable(result))
		{
			return (KeyCode)288;
		}
		return result;
	}

	internal static bool TryBuildKeyButton(CustomUIBuilder builder, ConfigEntry entry)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		if ((object)entry != binding)
		{
			return false;
		}
		KeyDraft draft = new KeyDraft();
		builder.BeginRow(4f, (TextAnchor)3).AddLabel(entry.Label(), (string)null).AddFlexibleSpace()
			.AddButton("", (Action)delegate
			{
				BeginCapture(draft);
			}, entry.Key);
		draft.Button = builder.Last.SetFixedWidth(125f);
		draft.Set(ParseKey(binding.Value));
		Drafts.Add(draft.Button, draft);
		builder.End();
		return true;
	}

	internal static bool TryReadKeyButton(CustomUIElement widget, out string value)
	{
		value = null;
		if (!Drafts.TryGetValue(widget, out var value2))
		{
			return false;
		}
		value = ((object)value2.Key).ToString();
		return true;
	}

	internal static bool TryWriteKeyButton(CustomUIElement widget, object value)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if (!Drafts.TryGetValue(widget, out var value2))
		{
			return false;
		}
		value2.Set(ParseKey(value as string));
		return true;
	}

	private static CustomUIWindow GetSettingsWindow()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if (!((Object)(object)instance != (Object)null))
		{
			return null;
		}
		return instance.GetWindow("mod_config:sfi.storageappearance");
	}

	private static void BeginCapture(KeyDraft draft)
	{
		CustomUIWindow settingsWindow = GetSettingsWindow();
		if (settingsWindow != null && settingsWindow.IsVisible && !KeyBindHelper.IsCapturing)
		{
			CloseCapture();
			CustomUIBuilder val = CustomUIManager.Window("sfi.storageappearance.capture-shortcut", draft.Button.GetText(), settingsWindow.layerId);
			if (val != null)
			{
				val.SetSize(390f, 154f).Center().SetCloseOnEscape(true)
					.OnClose((Action)ClearCapture);
				val.AddLabel(StorageAppearanceMod.Text("hotkey_prompt", "Press the new key. Esc cancels."), (string)null);
				val.BeginRow(4f, (TextAnchor)4).AddButton(StorageAppearanceMod.Text("hotkey_cancel", "Cancel"), (Action)CloseCapture, (string)null).End();
				captureWindow = val.Show();
				capturing = draft;
				captureFrame = Time.frameCount;
			}
		}
	}

	private static void ClearCapture()
	{
		if (capturing != null)
		{
			captureEndFrame = Time.frameCount;
		}
		captureWindow = null;
		capturing = null;
	}

	internal static void CloseCapture()
	{
		CustomUIWindow val = captureWindow;
		ClearCapture();
		if (val != null && val.IsAlive)
		{
			val.Close();
		}
	}

	internal static void PollCapture()
	{
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		if (capturing == null)
		{
			return;
		}
		CustomUIWindow obj = captureWindow;
		if (obj != null && obj.IsVisible)
		{
			CustomUIWindow settingsWindow = GetSettingsWindow();
			if (settingsWindow != null && settingsWindow.IsVisible && capturing.Button.IsAlive && !KeyBindHelper.IsCapturing)
			{
				if (!Application.isFocused || captureFrame == Time.frameCount || !MInput.anyKeyDown)
				{
					return;
				}
				if (MInput.GetKeyDown((KeyCode)27))
				{
					CloseCapture();
					return;
				}
				KeyCode[] keyboardKeys = KeyboardKeys;
				foreach (KeyCode val in keyboardKeys)
				{
					if (MInput.GetKeyDown(val))
					{
						capturing.Set(val);
						CloseCapture();
						break;
					}
				}
				return;
			}
		}
		CloseCapture();
	}

	internal static void OpenHovered()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Expected O, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		if (!SkinCatalog.Active)
		{
			return;
		}
		ConfigEntry<bool> obj = enabled;
		if (obj == null || !obj.Value || !MInput.GetKeyDown(shortcut) || !Application.isFocused || KeyBindHelper.SuppressHotkeys)
		{
			return;
		}
		CustomUIWindow settingsWindow = GetSettingsWindow();
		if ((settingsWindow != null && settingsWindow.IsVisible) || StoreUIManager.IsTextFieldFocused() || ItemPinHelper.BlocksClicks || ((Object)(object)ItemMouseDragHandler.current != (Object)null && ItemMouseDragHandler.current.IsDraggingItem) || ((Object)(object)ItemSelectHandler.current != (Object)null && ItemSelectHandler.current.IsEquipped))
		{
			return;
		}
		StoreUIManager instance = StoreUIManager.Instance;
		EventSystem current = EventSystem.current;
		if ((Object)(object)instance == (Object)null || (Object)(object)current == (Object)null || (Object)(object)CustomUIManager.Instance == (Object)null || ((Object)(object)instance.backgroundBlocking != (Object)null && instance.backgroundBlocking.activeInHierarchy))
		{
			return;
		}
		try
		{
			current.RaycastAll(new PointerEventData(current)
			{
				position = (Vector2)(MInput.mousePosition)
			}, Hits);
			foreach (RaycastResult hit in Hits)
			{
				RaycastResult current2 = hit;
				GameObject gameObject = current2.gameObject;
				if ((Object)(object)gameObject == (Object)null)
				{
					continue;
				}
				if ((Object)(object)gameObject.GetComponentInParent<CustomUIWindowFrame>() != (Object)null)
				{
					break;
				}
				TreeNodeRender componentInParent = gameObject.GetComponentInParent<TreeNodeRender>();
				if (!((Object)(object)componentInParent == (Object)null))
				{
					GameItemElement val = componentInParent.FindParentElement<GameItemElement>();
					if (val != null && SkinCatalog.IsAvailable(val) && !GeneralHelper.IsDisplayOnly((GameItem)(object)val))
					{
						AppearanceWindow.Open(val);
					}
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not open Appearance using the shortcut: {1}", "sfi.storageappearance", arg));
		}
		finally
		{
			Hits.Clear();
		}
	}
}
