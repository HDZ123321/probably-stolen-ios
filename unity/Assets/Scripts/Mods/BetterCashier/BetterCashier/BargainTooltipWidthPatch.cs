using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

[HarmonyPatch(typeof(TooltipManager), "SetAndShowTooltip", new Type[]
{
	typeof(string),
	typeof(Component)
})]
internal static class BargainTooltipWidthPatch
{
	private static void Postfix(TooltipManager __instance, string message, RectTransform ___rectTransform)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!RepMultiplierLine.TooltipFromShortcut || (Object)(object)__instance == (Object)null || (Object)(object)__instance.content == (Object)null || (Object)(object)___rectTransform == (Object)null || string.IsNullOrEmpty(message))
			{
				return;
			}
			string[] array = message.Split('\n');
			float num = 0f;
			for (int i = 0; i < array.Length; i++)
			{
				float x = ((TMP_Text)__instance.content).GetPreferredValues(array[i]).x;
				if (x > num)
				{
					num = x;
				}
			}
			float num2 = 0f;
			if ((Object)(object)__instance.tooltipGameobject != (Object)null)
			{
				LayoutGroup component = __instance.tooltipGameobject.GetComponent<LayoutGroup>();
				if ((Object)(object)component != (Object)null)
				{
					num2 = (float)(component.padding.left + component.padding.right) + 20f;
				}
			}
			if (num2 <= 0f)
			{
				Rect rect = ((TMP_Text)__instance.content).rectTransform.rect;
				float width = rect.width;
				if (width > 1f)
				{
					num2 = ___rectTransform.sizeDelta.x - width + 20f;
				}
			}
			if (num2 < 48f)
			{
				num2 = 48f;
			}
			float num3 = Mathf.Ceil(num + num2);
			if (num3 > ___rectTransform.sizeDelta.x)
			{
				___rectTransform.sizeDelta = new Vector2(num3, ___rectTransform.sizeDelta.y);
				LayoutRebuilder.ForceRebuildLayoutImmediate(___rectTransform);
				__instance.UpdateTooltipPosition();
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("悬停提示宽度自适应失败: " + ex);
		}
	}
}
