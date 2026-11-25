using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DragActivate;

internal static class SelfTest
{
	private const float StageDelay = 1.5f;

	private const float ProbeDelay = 1f;

	private static int stage;

	private static float nextStageAt;

	private static bool started;

	private static bool probeSent;

	private static float probeTime;

	private static string roundTripId;

	private static bool roundTripWasEnabled;

	internal static void Tick(ModUIManager manager)
	{
		if (!started)
		{
			started = true;
			try
			{
				Run(manager);
			}
			catch (Exception ex)
			{
				Diag.Log("diagnostics threw: " + ex.GetType().Name + ": " + ex.Message);
			}
			nextStageAt = Time.unscaledTime + 1.5f;
			stage = 1;
			return;
		}
		if (probeSent && Time.unscaledTime >= probeTime)
		{
			probeSent = false;
			Diag.Log("deferred probe: 1s elapsed after the scheduled game call; a clean log means the deferred dispatch works");
		}
		if (stage == 0 || Time.unscaledTime < nextStageAt)
		{
			return;
		}
		try
		{
			switch (stage)
			{
			case 1:
				StartRoundTrip(manager);
				break;
			case 2:
				ContinueRoundTrip(manager);
				break;
			case 3:
				FinishRoundTrip(manager);
				break;
			}
		}
		catch (Exception ex2)
		{
			Diag.Log("stage " + stage + " threw: " + ex2.GetType().Name + ": " + ex2.Message);
		}
		stage++;
		nextStageAt = Time.unscaledTime + 1.5f;
	}

	private static void Run(ModUIManager manager)
	{
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		GameObject activeModLayoutObject = manager.activeModLayoutObject;
		GameObject inactiveModLayoutObject = manager.inactiveModLayoutObject;
		Diag.Log($"diagnostics: active rows={Count(activeModLayoutObject, withHandler: false)} (with handler={Count(activeModLayoutObject, withHandler: true)}), inactive rows={Count(inactiveModLayoutObject, withHandler: false)} (with handler={Count(inactiveModLayoutObject, withHandler: true)})");
		Diag.Log("diagnostics: active column   " + Describe(activeModLayoutObject));
		Diag.Log("diagnostics: inactive column " + Describe(inactiveModLayoutObject));
		Vector2 val = Centre(activeModLayoutObject);
		Vector2 val2 = Centre(inactiveModLayoutObject);
		if (val != Vector2.zero)
		{
			Diag.Log($"diagnostics: centre of active column {val} -> hit={RowDragInstaller.ColumnContains(activeModLayoutObject, PointAt(val))}");
		}
		if (val2 != Vector2.zero)
		{
			Diag.Log($"diagnostics: centre of inactive column {val2} -> hit={RowDragInstaller.ColumnContains(inactiveModLayoutObject, PointAt(val2))}");
		}
		Diag.Log($"diagnostics: corner point (2,2) -> hit={RowDragInstaller.ColumnContains(activeModLayoutObject, PointAt(new Vector2(2f, 2f)))}");
		Diag.Log($"diagnostics: cross-check active centre against inactive column -> hit={RowDragInstaller.ColumnContains(inactiveModLayoutObject, PointAt(val))}");
		SimulateDrag(LastRow(inactiveModLayoutObject), activeModLayoutObject, suppressToggle: true);
		SendDeferredProbe(manager);
	}

	private static void StartRoundTrip(ModUIManager manager)
	{
		ModElement val = LastRow(manager.activeModLayoutObject);
		if ((Object)(object)val == (Object)null)
		{
			Diag.Log("round trip: no active row available, skipping");
			stage = 99;
			return;
		}
		roundTripId = val.ModID;
		roundTripWasEnabled = true;
		Diag.Log("round trip: dragging '" + roundTripId + "' out of the active column");
		SimulateDrag(val, manager.inactiveModLayoutObject, suppressToggle: false);
	}

	private static void ContinueRoundTrip(ModUIManager manager)
	{
		if (string.IsNullOrEmpty(roundTripId))
		{
			Diag.Log("round trip: nothing to restore");
			return;
		}
		ModElement val = Find(manager, roundTripId);
		if ((Object)(object)val == (Object)null)
		{
			Diag.Log("round trip: row for '" + roundTripId + "' is gone, cannot restore");
			return;
		}
		Diag.Log($"round trip: after drag-out, enabled={IsEnabled(roundTripId)} (started {roundTripWasEnabled}), column={Column(manager, val)}");
		Diag.Log("round trip: dragging '" + roundTripId + "' back into the active column");
		SimulateDrag(val, manager.activeModLayoutObject, suppressToggle: false);
	}

	private static void FinishRoundTrip(ModUIManager manager)
	{
		if (string.IsNullOrEmpty(roundTripId))
		{
			Diag.Log("round trip: nothing to check");
			return;
		}
		ModElement val = Find(manager, roundTripId);
		bool flag = IsEnabled(roundTripId);
		Diag.Log(string.Format("round trip: after drag-back, enabled={0}, column={1} -> {2}", flag, ((Object)(object)val != (Object)null) ? Column(manager, val) : "<missing>", (flag == roundTripWasEnabled) ? "restored" : "MISMATCH"));
	}

	private static void SimulateDrag(ModElement subject, GameObject targetColumn, bool suppressToggle)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected O, but got Unknown
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)subject == (Object)null || (Object)(object)targetColumn == (Object)null)
		{
			Diag.Log("simulate: nothing to drag or nowhere to drop, skipping");
			return;
		}
		Transform transform = ((Component)subject).transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if ((Object)(object)val == (Object)null)
		{
			Diag.Log("simulate: row has no RectTransform, skipping");
			return;
		}
		GameObject val2 = (((Object)(object)((Component)subject).transform.parent != (Object)null) ? ((Component)((Component)subject).transform.parent).gameObject : null);
		Vector2 val3 = RectTransformUtility.WorldToScreenPoint(CameraFor(targetColumn), ((Transform)val).position);
		Vector2 val4 = Centre(targetColumn);
		if (val4 == Vector2.zero)
		{
			Diag.Log("simulate: target column centre unresolved, skipping");
			return;
		}
		Diag.Log(string.Format("simulate: synthetic drag of '{0}' from {1} to {2} (toggle {3})", subject.ModID, val3, val4, suppressToggle ? "suppressed" : "live"));
		PointerEventData val5 = new PointerEventData(EventSystem.current);
		val5.button = (InputButton)0;
		val5.position = val3;
		GameObject gameObject = ((Component)subject).gameObject;
		ExecuteEvents.Execute<IBeginDragHandler>(gameObject, (BaseEventData)(object)val5, ExecuteEvents.beginDragHandler);
		val5.position = val4;
		ExecuteEvents.Execute<IDragHandler>(gameObject, (BaseEventData)(object)val5, ExecuteEvents.dragHandler);
		RowDragInstaller.DryRun = suppressToggle;
		try
		{
			ExecuteEvents.Execute<IEndDragHandler>(gameObject, (BaseEventData)(object)val5, ExecuteEvents.endDragHandler);
		}
		finally
		{
			RowDragInstaller.DryRun = false;
		}
		if ((Object)(object)val2 != (Object)null)
		{
			Diag.Log("simulate: drag finished");
		}
	}

	private static void SendDeferredProbe(ModUIManager manager)
	{
		Diag.Log("deferred probe: asking the game to re-apply the current mod order");
		((MonoBehaviour)manager).Invoke("OnModOrderChanged", 0.02f);
		probeSent = true;
		probeTime = Time.unscaledTime + 1f;
	}

	private static bool IsEnabled(string modId)
	{
		try
		{
			return ModLoader.IsModEnabled(modId);
		}
		catch (Exception ex)
		{
			Diag.Log("IsEnabled threw: " + ex.GetType().Name + ": " + ex.Message);
			return false;
		}
	}

	private static string Column(ModUIManager manager, ModElement element)
	{
		if ((Object)(object)element == (Object)null || (Object)(object)((Component)element).transform.parent == (Object)null)
		{
			return "<detached>";
		}
		Transform parent = ((Component)element).transform.parent;
		if ((Object)(object)manager.activeModLayoutObject != (Object)null && (Object)(object)parent == (Object)(object)manager.activeModLayoutObject.transform)
		{
			return "active";
		}
		if ((Object)(object)manager.inactiveModLayoutObject != (Object)null && (Object)(object)parent == (Object)(object)manager.inactiveModLayoutObject.transform)
		{
			return "inactive";
		}
		return "<" + ((Object)parent).name + ">";
	}

	private static ModElement Find(ModUIManager manager, string modId)
	{
		ModElement val = Search(manager.activeModLayoutObject, modId);
		if ((Object)(object)val != (Object)null)
		{
			return val;
		}
		return Search(manager.inactiveModLayoutObject, modId);
	}

	private static ModElement Search(GameObject column, string modId)
	{
		if ((Object)(object)column == (Object)null)
		{
			return null;
		}
		Transform transform = column.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			ModElement component = ((Component)transform.GetChild(i)).GetComponent<ModElement>();
			if ((Object)(object)component != (Object)null && component.ModID == modId)
			{
				return component;
			}
		}
		return null;
	}

	private static PointerEventData PointAt(Vector2 screenPosition)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		return new PointerEventData(EventSystem.current)
		{
			button = (InputButton)0,
			position = screenPosition
		};
	}

	private static int Count(GameObject column, bool withHandler)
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
			if (!((Object)(object)((Component)child).GetComponent<ModElement>() == (Object)null) && (!withHandler || !((Object)(object)((Component)child).GetComponent<ModRowDragHandler>() == (Object)null)))
			{
				num++;
			}
		}
		return num;
	}

	private static ModElement LastRow(GameObject column)
	{
		if ((Object)(object)column == (Object)null)
		{
			return null;
		}
		ModElement result = null;
		Transform transform = column.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			ModElement component = ((Component)transform.GetChild(i)).GetComponent<ModElement>();
			if ((Object)(object)component != (Object)null && !string.IsNullOrEmpty(component.ModID))
			{
				result = component;
			}
		}
		return result;
	}

	private static Vector2 Centre(GameObject column)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Area(column);
		if ((Object)(object)val == (Object)null)
		{
			return Vector2.zero;
		}
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		val.GetWorldCorners(array);
		Camera obj = CameraFor(column);
		Vector2 val2 = RectTransformUtility.WorldToScreenPoint(obj, array[0]);
		Vector2 val3 = RectTransformUtility.WorldToScreenPoint(obj, array[2]);
		return new Vector2((val2.x + val3.x) * 0.5f, (val2.y + val3.y) * 0.5f);
	}

	private static string Describe(GameObject column)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Area(column);
		if ((Object)(object)val == (Object)null)
		{
			return "<no viewport resolved for " + (((Object)(object)column != (Object)null) ? ((Object)column).name : "null") + ">";
		}
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		val.GetWorldCorners(array);
		Camera obj = CameraFor(column);
		Vector2 val2 = RectTransformUtility.WorldToScreenPoint(obj, array[0]);
		Vector2 val3 = RectTransformUtility.WorldToScreenPoint(obj, array[2]);
		return $"viewport '{((Object)val).name}' {val3.x - val2.x:F0}x{val3.y - val2.y:F0} at ({val2.x:F0},{val2.y:F0})-({val3.x:F0},{val3.y:F0})";
	}

	private static RectTransform Area(GameObject column)
	{
		if ((Object)(object)column == (Object)null)
		{
			return null;
		}
		ScrollRect componentInParent = column.GetComponentInParent<ScrollRect>();
		if ((Object)(object)componentInParent != (Object)null)
		{
			if ((Object)(object)componentInParent.viewport != (Object)null)
			{
				return componentInParent.viewport;
			}
			Transform transform = ((Component)componentInParent).transform;
			return (RectTransform)(object)((transform is RectTransform) ? transform : null);
		}
		Transform transform2 = column.transform;
		return (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
	}

	private static Camera CameraFor(GameObject column)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		Canvas val = (((Object)(object)column != (Object)null) ? column.GetComponentInParent<Canvas>() : null);
		if ((Object)(object)val != (Object)null && (int)val.renderMode != 0)
		{
			return val.worldCamera;
		}
		return null;
	}
}
