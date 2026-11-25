using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BargainButton : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[SerializeField]
	private BargainType bargainType;

	[SerializeField]
	private int percent;

	private Button button;

	private void Awake()
	{
		button = GetComponent<Button>();
	}

	public void Setup_Orig(BargainType type, int magnitude)
	{
		bargainType = type;
		percent = magnitude;
	}

	public void Setup(BargainType type, int magnitude)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[2];
		__args[0] = type;
		__args[1] = magnitude;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(BargainButton), "Setup", 2, new System.Type[] { typeof(BargainType), typeof(int) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, this, __args, ref __result, false, ref __state))
		{
			try
			{
				Setup_Orig((BargainType)__args[0], (int)__args[1]);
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

	public void OnPointerEnter_Orig(PointerEventData eventData)
	{
		if (!(BargainUIManager.Instance == null))
		{
			BargainUIManager.Instance.SetRepPreview(bargainType, percent);
			if ((!(button != null) || button.IsInteractable()) && TooltipManager._instance != null)
			{
				TooltipManager._instance.SetAndShowTooltip(BargainUIManager.Instance.GetBargainTooltip(bargainType, percent), this);
			}
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[1];
		__args[0] = eventData;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(BargainButton), "OnPointerEnter", 1, new System.Type[] { typeof(PointerEventData) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, this, __args, ref __result, false, ref __state))
		{
			try
			{
				OnPointerEnter_Orig((PointerEventData)__args[0]);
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

	public void OnPointerExit(PointerEventData eventData)
	{
		if (BargainUIManager.Instance != null)
		{
			BargainUIManager.Instance.ClearRepPreview();
		}
		if (TooltipManager._instance != null)
		{
			TooltipManager._instance.HideTooltip();
		}
	}

	private void OnDisable()
	{
		if (BargainUIManager.Instance != null)
		{
			BargainUIManager.Instance.ClearRepPreview();
		}
		if (TooltipManager._instance != null)
		{
			TooltipManager._instance.HideTooltip();
		}
	}
}
