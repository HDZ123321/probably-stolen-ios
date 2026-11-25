using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DragActivate;

public sealed class RowDragInstaller : MonoBehaviour
{
	private const float ToggleCooldownSeconds = 0.5f;

	private const float InstrumentInterval = 0.15f;

	private static string pendingModId;

	private static float pendingUntil;

	internal static bool DryRun;

	private float nextInstrumentTime;

	private bool reportedPanel;

	private bool autoOpenDone;

	private void Update()
	{
		if (pendingModId != null && Time.unscaledTime >= pendingUntil)
		{
			pendingModId = null;
		}
		if (Time.unscaledTime < nextInstrumentTime)
		{
			return;
		}
		ModUIManager instance = ModUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return;
		}
		if ((Object)(object)instance.panel == (Object)null || !instance.panel.activeInHierarchy)
		{
			reportedPanel = false;
			TryAutoOpen(instance);
			return;
		}
		autoOpenDone = true;
		nextInstrumentTime = Time.unscaledTime + 0.15f;
		int num = Instrument(instance.activeModLayoutObject);
		num += Instrument(instance.inactiveModLayoutObject);
		if (!reportedPanel)
		{
			reportedPanel = true;
			if (Diag.Verbose)
			{
				ReportPanel(instance, num);
			}
		}
		if (Diag.RunSelfTest)
		{
			SelfTest.Tick(instance);
		}
	}

	private void TryAutoOpen(ModUIManager manager)
	{
		if (!Diag.AutoOpenPanel || autoOpenDone || Time.unscaledTime < Diag.AutoOpenAt)
		{
			return;
		}
		autoOpenDone = true;
		Diag.Log("auto-open: requesting the mod panel at " + Time.unscaledTime.ToString("F1") + "s");
		try
		{
			manager.OpenPanel();
			Diag.Log("auto-open: request returned without throwing");
		}
		catch (Exception ex)
		{
			Diag.Log("auto-open failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static void ReportPanel(ModUIManager manager, int added)
	{
		Diag.Log($"panel open: attached {added} handler(s); active rows={CountRows(manager.activeModLayoutObject)}, inactive rows={CountRows(manager.inactiveModLayoutObject)}");
		Diag.Log("active column   " + DescribeColumn(manager.activeModLayoutObject));
		Diag.Log("inactive column " + DescribeColumn(manager.inactiveModLayoutObject));
	}

	private static int CountRows(GameObject column)
	{
		if ((Object)(object)column == (Object)null)
		{
			return 0;
		}
		int num = 0;
		Transform transform = column.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			if ((Object)(object)((Component)transform.GetChild(i)).GetComponent<ModElement>() != (Object)null)
			{
				num++;
			}
		}
		return num;
	}

	private static string DescribeColumn(GameObject column)
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)column == (Object)null)
		{
			return "<null>";
		}
		ScrollRect componentInParent = column.GetComponentInParent<ScrollRect>();
		if ((Object)(object)componentInParent == (Object)null)
		{
			return "<no ScrollRect above " + ((Object)column).name + ">";
		}
		RectTransform viewport = componentInParent.viewport;
		if ((Object)(object)viewport == (Object)null)
		{
			return "<ScrollRect has no viewport>";
		}
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		viewport.GetWorldCorners(array);
		Canvas componentInParent2 = column.GetComponentInParent<Canvas>();
		Camera val = null;
		if ((Object)(object)componentInParent2 != (Object)null && (int)componentInParent2.renderMode != 0)
		{
			val = componentInParent2.worldCamera;
		}
		Vector2 val2 = RectTransformUtility.WorldToScreenPoint(val, array[0]);
		Vector2 val3 = RectTransformUtility.WorldToScreenPoint(val, array[2]);
		return $"viewport {val3.x - val2.x}x{val3.y - val2.y} at ({val2.x:F0},{val2.y:F0})-({val3.x:F0},{val3.y:F0})";
	}

	private static int Instrument(GameObject column)
	{
		if ((Object)(object)column == (Object)null)
		{
			return 0;
		}
		int num = 0;
		Transform transform = column.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform child = transform.GetChild(i);
			if (!((Object)(object)((Component)child).GetComponent<ModElement>() == (Object)null) && !((Object)(object)((Component)child).GetComponent<ModRowDragHandler>() != (Object)null))
			{
				((Component)child).gameObject.AddComponent<ModRowDragHandler>();
				num++;
			}
		}
		return num;
	}

	internal static void DetachAll()
	{
		ModUIManager instance = ModUIManager.Instance;
		if (!((Object)(object)instance == (Object)null))
		{
			Detach(instance.activeModLayoutObject);
			Detach(instance.inactiveModLayoutObject);
		}
	}

	private static void Detach(GameObject column)
	{
		if ((Object)(object)column == (Object)null)
		{
			return;
		}
		Transform transform = column.transform;
		for (int num = transform.childCount - 1; num >= 0; num--)
		{
			ModRowDragHandler component = ((Component)transform.GetChild(num)).GetComponent<ModRowDragHandler>();
			if ((Object)(object)component != (Object)null)
			{
				Object.Destroy((Object)(object)component);
			}
		}
	}

	internal static bool ColumnContains(GameObject column, PointerEventData eventData)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)column == (Object)null || eventData == null)
		{
			return false;
		}
		ScrollRect componentInParent = column.GetComponentInParent<ScrollRect>();
		RectTransform val = null;
		if ((Object)(object)componentInParent != (Object)null)
		{
			object obj;
			if (!((Object)(object)componentInParent.viewport != (Object)null))
			{
				Transform transform = ((Component)componentInParent).transform;
				obj = ((transform is RectTransform) ? transform : null);
			}
			else
			{
				obj = componentInParent.viewport;
			}
			val = (RectTransform)obj;
		}
		if ((Object)(object)val == (Object)null)
		{
			Transform transform2 = column.transform;
			val = (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
		}
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		Canvas componentInParent2 = column.GetComponentInParent<Canvas>();
		Camera val2 = null;
		if ((Object)(object)componentInParent2 != (Object)null && (int)componentInParent2.renderMode != 0)
		{
			val2 = componentInParent2.worldCamera;
		}
		return RectTransformUtility.RectangleContainsScreenPoint(val, eventData.position, val2);
	}

	internal static void RequestToggle(ModUIManager manager, ModElement element)
	{
		if ((Object)(object)manager == (Object)null || (Object)(object)element == (Object)null)
		{
			Diag.Log("toggle skipped: manager or row is null");
			return;
		}
		if (ModEnablePromptUI.IsOpen || ModRefusalUI.IsOpen)
		{
			Diag.Log("toggle skipped: a confirmation dialog is open");
			return;
		}
		string modID = element.ModID;
		if (string.IsNullOrEmpty(modID))
		{
			Diag.Log("toggle skipped: row has no mod id");
			return;
		}
		if (DryRun)
		{
			Diag.Log("toggle suppressed for '" + modID + "' (diagnostics dry run)");
			return;
		}
		if (pendingModId != null && Time.unscaledTime < pendingUntil)
		{
			Diag.Log("toggle skipped: still cooling down after '" + pendingModId + "'");
			return;
		}
		pendingModId = modID;
		pendingUntil = Time.unscaledTime + 0.5f;
		Diag.Log("toggle requested for '" + modID + "'");
		manager.OnModElementClicked(modID, element);
		((MonoBehaviour)manager).Invoke("ToggleSelectedMod", 0.02f);
	}
}
