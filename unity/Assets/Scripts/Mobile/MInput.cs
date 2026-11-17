using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Input facade for the iPad port. Every gameplay script talks to MInput instead of
/// UnityEngine.Input, so touch gestures and on-screen buttons can feed the same code
/// paths the PC build drives with a mouse and keyboard.
///
/// MInput is an *augmentation* layer, not a replacement. Unity already emulates the
/// mouse from a single touch on iOS, so pointer position and the left button are
/// forwarded straight to UnityEngine.Input and behave identically on iPad and desktop.
/// On top of that MInput adds the three things touch cannot express on its own:
///   - a right button (two-finger tap),
///   - a scroll wheel (two-finger drag),
///   - arbitrary KeyCodes (the on-screen key panel and gesture shortcuts).
/// </summary>
public static class MInput
{
	private static readonly HashSet<KeyCode> virtualHeld = new HashSet<KeyCode>();

	private static readonly HashSet<KeyCode> virtualDown = new HashSet<KeyCode>();

	private static readonly HashSet<KeyCode> virtualUp = new HashSet<KeyCode>();

	private static readonly List<KeyCode> heldScratch = new List<KeyCode>(64);

	private static readonly List<KeyCode> pendingReleases = new List<KeyCode>(8);

	private static readonly Dictionary<string, float> axisOverrides = new Dictionary<string, float>(4);

	private static Vector2 gestureScroll;

	private static bool rightHeld;

	private static bool rightDown;

	private static bool rightUp;

	private static bool mouseSuppressed;

	/// <summary>True once the touch gesture layer has initialised.</summary>
	public static bool touchEnabled { get; private set; }

	public static Vector3 mousePosition => Input.mousePosition;

	public static Vector2 mouseScrollDelta
	{
		get
		{
			if (gestureScroll != Vector2.zero)
			{
				return gestureScroll;
			}
			return Input.mouseScrollDelta;
		}
	}

	public static bool anyKeyDown
	{
		get
		{
			if (virtualDown.Count > 0)
			{
				return true;
			}
			if (rightDown)
			{
				return true;
			}
			return Input.anyKeyDown;
		}
	}

	public static bool anyKey
	{
		get
		{
			if (virtualHeld.Count > 0)
			{
				return true;
			}
			if (rightHeld)
			{
				return true;
			}
			return Input.anyKey;
		}
	}

	public static int touchCount => Input.touchCount;

	public static Touch GetTouch(int index) => Input.GetTouch(index);

	public static bool GetMouseButton(int button)
	{
		if (button == 1)
		{
			return rightHeld;
		}
		if (mouseSuppressed)
		{
			return false;
		}
		return Input.GetMouseButton(button);
	}

	public static bool GetMouseButtonDown(int button)
	{
		if (button == 1)
		{
			return rightDown;
		}
		if (mouseSuppressed)
		{
			return false;
		}
		return Input.GetMouseButtonDown(button);
	}

	public static bool GetMouseButtonUp(int button)
	{
		if (button == 1)
		{
			return rightUp;
		}
		if (mouseSuppressed)
		{
			return false;
		}
		return Input.GetMouseButtonUp(button);
	}

	public static bool GetKey(KeyCode key)
	{
		if (virtualHeld.Contains(key))
		{
			return true;
		}
		return Input.GetKey(key);
	}

	public static bool GetKeyDown(KeyCode key)
	{
		if (virtualDown.Contains(key))
		{
			return true;
		}
		return Input.GetKeyDown(key);
	}

	public static bool GetKeyUp(KeyCode key)
	{
		if (virtualUp.Contains(key))
		{
			return true;
		}
		return Input.GetKeyUp(key);
	}

	/// <summary>Key-name overload, mirroring UnityEngine.Input.GetKey(string).</summary>
	public static bool GetKey(string name)
	{
		if (name == null)
		{
			return false;
		}
		KeyCode key = KeyCodeForName(name);
		if (key != KeyCode.None && virtualHeld.Contains(key))
		{
			return true;
		}
		return Input.GetKey(name);
	}

	/// <summary>Key-name overload, mirroring UnityEngine.Input.GetKeyDown(string).</summary>
	public static bool GetKeyDown(string name)
	{
		if (name == null)
		{
			return false;
		}
		KeyCode key = KeyCodeForName(name);
		if (key != KeyCode.None && virtualDown.Contains(key))
		{
			return true;
		}
		return Input.GetKeyDown(name);
	}

	/// <summary>Key-name overload, mirroring UnityEngine.Input.GetKeyUp(string).</summary>
	public static bool GetKeyUp(string name)
	{
		if (name == null)
		{
			return false;
		}
		KeyCode key = KeyCodeForName(name);
		if (key != KeyCode.None && virtualUp.Contains(key))
		{
			return true;
		}
		return Input.GetKeyUp(name);
	}

	private static readonly Dictionary<string, KeyCode> nameCache = new Dictionary<string, KeyCode>(16);

	/// <summary>Maps a Unity key name ("d", "f9", "space") onto a KeyCode for the virtual layer.</summary>
	private static KeyCode KeyCodeForName(string name)
	{
		if (nameCache.TryGetValue(name, out var cached))
		{
			return cached;
		}
		KeyCode keyCode = KeyCode.None;
		string text = name.Trim();
		if (text.Length == 1)
		{
			char c = char.ToLowerInvariant(text[0]);
			if (c >= 'a' && c <= 'z')
			{
				keyCode = (KeyCode)((int)KeyCode.A + (c - 'a'));
			}
			else if (c >= '0' && c <= '9')
			{
				keyCode = (KeyCode)((int)KeyCode.Alpha0 + (c - '0'));
			}
		}
		else if (text.Length >= 2 && (text[0] == 'f' || text[0] == 'F'))
		{
			if (int.TryParse(text.Substring(1), out var result) && result >= 1 && result <= 15)
			{
				keyCode = (KeyCode)((int)KeyCode.F1 + (result - 1));
			}
		}
		else if (text.Equals("space", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.Space;
		}
		else if (text.Equals("escape", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.Escape;
		}
		else if (text.Equals("delete", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.Delete;
		}
		else if (text.Equals("return", System.StringComparison.OrdinalIgnoreCase) || text.Equals("enter", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.Return;
		}
		else if (text.Equals("tab", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.Tab;
		}
		else if (text.Equals("left shift", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.LeftShift;
		}
		else if (text.Equals("left control", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.LeftControl;
		}
		else if (text.Equals("left alt", System.StringComparison.OrdinalIgnoreCase))
		{
			keyCode = KeyCode.LeftAlt;
		}
		nameCache[name] = keyCode;
		return keyCode;
	}

	public static float GetAxis(string axisName)
	{
		if (axisOverrides.TryGetValue(axisName, out var value))
		{
			return value;
		}
		return Input.GetAxis(axisName);
	}

	public static float GetAxisRaw(string axisName)
	{
		if (axisOverrides.TryGetValue(axisName, out var value))
		{
			return value;
		}
		return Input.GetAxisRaw(axisName);
	}

	public static void SetAxis(string axisName, float value)
	{
		if (axisName != null)
		{
			axisOverrides[axisName] = value;
		}
	}

	public static void ClearAxis(string axisName)
	{
		if (axisName != null)
		{
			axisOverrides.Remove(axisName);
		}
	}

	/// <summary>Called by an on-screen button while it is held down.</summary>
	public static void PressVirtual(KeyCode key)
	{
		if (virtualHeld.Add(key))
		{
			virtualDown.Add(key);
		}
	}

	/// <summary>Called by an on-screen button when it is released.</summary>
	public static void ReleaseVirtual(KeyCode key)
	{
		if (virtualHeld.Remove(key))
		{
			virtualUp.Add(key);
		}
	}

	/// <summary>Fires a press now and a release at the end of this frame.</summary>
	public static void TapVirtual(KeyCode key)
	{
		PressVirtual(key);
		if (!pendingReleases.Contains(key))
		{
			pendingReleases.Add(key);
		}
	}

	/// <summary>Drops every virtual key, e.g. when a panel closes or the app is backgrounded.</summary>
	public static void ReleaseAllVirtual()
	{
		heldScratch.Clear();
		heldScratch.AddRange(virtualHeld);
		for (int i = 0; i < heldScratch.Count; i++)
		{
			virtualUp.Add(heldScratch[i]);
		}
		virtualHeld.Clear();
		pendingReleases.Clear();
		axisOverrides.Clear();
	}

	/// <summary>Lets a modal touch layer swallow pointer input while it is up.</summary>
	public static void SetMouseSuppressed(bool value)
	{
		mouseSuppressed = value;
	}

	internal static void MarkTouchEnabled()
	{
		touchEnabled = true;
	}

	internal static void AddGestureScroll(Vector2 delta)
	{
		gestureScroll += delta;
	}

	internal static void SetRightButton(bool held, bool down, bool up)
	{
		rightHeld = held;
		if (down)
		{
			rightDown = true;
		}
		if (up)
		{
			rightUp = true;
		}
	}

	/// <summary>Clears one-frame edge state. The gesture layer calls this at the end of Update.</summary>
	internal static void EndFrame()
	{
		virtualDown.Clear();
		virtualUp.Clear();
		rightDown = false;
		rightUp = false;
		gestureScroll = Vector2.zero;
		for (int i = 0; i < pendingReleases.Count; i++)
		{
			ReleaseVirtual(pendingReleases[i]);
		}
		pendingReleases.Clear();
	}
}
