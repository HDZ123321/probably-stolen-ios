using System;
using UnityEngine;

namespace BetterCashier;

internal static class AutoPanelOpen
{
	private static bool atCounter;

	internal static void Tick()
	{
		try
		{
			if (!ModSettings.Get(SettingKey.AutoPanelOpen))
			{
				atCounter = false;
				return;
			}
			StoreClientMono instance = StoreClientMono.Instance;
			NegociationUIManager instance2 = NegociationUIManager.Instance;
			PlayerStore instance3 = PlayerStore.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance2 == (Object)null || (Object)(object)instance2.uiObject == (Object)null || instance3 == null)
			{
				atCounter = false;
				return;
			}
			bool flag = ((Component)instance).gameObject.activeInHierarchy && (Object)(object)instance.image != (Object)null && ((Renderer)instance.image).enabled && (Object)(object)instance.image.sprite != (Object)null && instance3.isClientArrived && !instance.IsMoving();
			if (flag == atCounter)
			{
				return;
			}
			atCounter = flag;
			if (flag)
			{
				if (!instance2.uiObject.activeSelf)
				{
					instance2.OpenUI();
					ModLogger.Msg("面板自动开关: 客人到了，打开面板");
				}
			}
			else if (instance2.uiObject.activeSelf)
			{
				instance2.CloseUI();
				ModLogger.Msg("面板自动开关: 客人走了，关闭面板");
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("面板自动开关失败: " + ex);
		}
	}
}
