using System.Collections.Generic;
using UnityEngine;

public class InputActionManager : MonoBehaviour
{
	public static InputActionManager current;

	public List<InputActionHandler> actionHandlers = new List<InputActionHandler>();

	private ISet<KeyCode> tempKeysPressed = new HashSet<KeyCode>();

	private ISet<KeyCode> tempKeysReleased = new HashSet<KeyCode>();

	private Vector3 lastMousePosition;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private void Awake()
	{
		current = this;
	}

	private void Start()
	{
		lastMousePosition = Vector3.zero;
	}

	public bool Add(InputActionHandler actionHandler)
	{
		if (actionHandlers.Contains(actionHandler))
		{
			return false;
		}
		actionHandlers.Add(actionHandler);
		return true;
	}

	public void ResetAfter(InputActionHandler actionHandler)
	{
		bool flag = false;
		for (int i = 0; i < actionHandlers.Count; i++)
		{
			if (flag)
			{
				actionHandlers[i].UpdateReset();
			}
			if (actionHandlers[i] == actionHandler)
			{
				flag = true;
			}
		}
	}

	public void ResetBefore(InputActionHandler actionHandler)
	{
		bool flag = true;
		for (int i = 0; i < actionHandlers.Count; i++)
		{
			if (actionHandlers[i] == actionHandler)
			{
				flag = false;
			}
			if (flag)
			{
				actionHandlers[i].UpdateReset();
			}
		}
	}

	public void ResetExcept(InputActionHandler actionHandler)
	{
		for (int i = 0; i < actionHandlers.Count; i++)
		{
			if (actionHandlers[i] != actionHandler)
			{
				actionHandlers[i].UpdateReset();
			}
		}
	}

	private void Update_Orig()
	{
		Vector3 mousePosition = MInput.mousePosition;
		Vector3 mouseDelta = mousePosition - lastMousePosition;
		actionHandlers.Sort((InputActionHandler a, InputActionHandler b) => b.priority.CompareTo(a.priority));
		for (int num = 0; num < actionHandlers.Count; num++)
		{
			actionHandlers[num].Check();
		}
		for (int num2 = 0; num2 < actionHandlers.Count; num2++)
		{
			UpdateKeys(actionHandlers[num2].keyListeners);
			actionHandlers[num2].UpdateRelease(tempKeysReleased);
			actionHandlers[num2].UpdatePress(tempKeysPressed);
			actionHandlers[num2].UpdateMouseMove(mousePosition, mouseDelta);
			actionHandlers[num2].UpdateMouseScroll(MInput.mouseScrollDelta);
			if (actionHandlers[num2].UpdateUpdate())
			{
				break;
			}
		}
		lastMousePosition = MInput.mousePosition;
	}

	private void Update()
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[0];
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(InputActionManager), "Update", 0, null);
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, this, __args, ref __result, false, ref __state))
		{
			try
			{
				Update_Orig();
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, this, __args, ref __result, false, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, this, __args, ref __result, false, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, this, __args, ref __result, false, ref __state, null);
	}

	private void UpdateKeys(List<KeyCode> keyListeners)
	{
		tempKeysPressed.Clear();
		tempKeysReleased.Clear();
		bool flag = StoreUIManager.IsAnyTyping() || KeyBindHelper.SuppressHotkeys;
		foreach (KeyCode keyListener in keyListeners)
		{
			if (!flag && MInput.GetKeyDown(keyListener))
			{
				tempKeysPressed.Add(keyListener);
			}
			if (MInput.GetKeyUp(keyListener))
			{
				tempKeysReleased.Add(keyListener);
			}
			if (!KeyBindHelper.SuppressHotkeys && GetMouseKeyDown(keyListener))
			{
				tempKeysPressed.Add(keyListener);
			}
			if (GetMouseKeyUp(keyListener))
			{
				tempKeysReleased.Add(keyListener);
			}
		}
	}

	public void Reset()
	{
		tempKeysPressed.Clear();
		tempKeysReleased.Clear();
	}

	private bool GetMouseKeyDown(KeyCode code)
	{
		return code switch
		{
			KeyCode.Mouse0 => MInput.GetMouseButtonDown(0), 
			KeyCode.Mouse1 => MInput.GetMouseButtonDown(1), 
			KeyCode.Mouse2 => MInput.GetMouseButtonDown(2), 
			KeyCode.Mouse3 => MInput.GetMouseButtonDown(3), 
			KeyCode.Mouse4 => MInput.GetMouseButtonDown(4), 
			KeyCode.Mouse5 => MInput.GetMouseButtonDown(5), 
			KeyCode.Mouse6 => MInput.GetMouseButtonDown(6), 
			_ => false, 
		};
	}

	private bool GetMouseKeyUp(KeyCode code)
	{
		return code switch
		{
			KeyCode.Mouse0 => MInput.GetMouseButtonUp(0), 
			KeyCode.Mouse1 => MInput.GetMouseButtonUp(1), 
			KeyCode.Mouse2 => MInput.GetMouseButtonUp(2), 
			KeyCode.Mouse3 => MInput.GetMouseButtonUp(3), 
			KeyCode.Mouse4 => MInput.GetMouseButtonUp(4), 
			KeyCode.Mouse5 => MInput.GetMouseButtonUp(5), 
			KeyCode.Mouse6 => MInput.GetMouseButtonUp(6), 
			_ => false, 
		};
	}
}
