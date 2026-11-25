using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DragActivate;

public sealed class ModRowDragHandler : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
{
	private RectTransform rect;

	private CanvasGroup group;

	private bool ownsDrag;

	private bool participating;

	private bool activeColumn;

	private Canvas dragCanvas;

	private Transform sourceParent;

	private GameObject placeholder;

	private void Awake()
	{
		Transform transform = ((Component)this).transform;
		rect = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		group = ((Component)this).GetComponent<CanvasGroup>();
	}

	public void OnBeginDrag(PointerEventData eventData)
	{
		ownsDrag = false;
		participating = false;
		activeColumn = false;
		ModUIManager instance = ModUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			Diag.Log("BeginDrag skipped: no manager");
			return;
		}
		if (instance.IsFiltering)
		{
			Diag.Log("BeginDrag skipped: list is filtered");
			return;
		}
		if ((Object)(object)instance.activeModLayoutObject == (Object)null || (Object)(object)instance.inactiveModLayoutObject == (Object)null)
		{
			Diag.Log("BeginDrag skipped: columns are missing");
			return;
		}
		if ((Object)(object)rect == (Object)null)
		{
			Transform transform = ((Component)this).transform;
			rect = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		}
		if ((Object)(object)group == (Object)null)
		{
			group = ((Component)this).GetComponent<CanvasGroup>();
		}
		if ((Object)(object)rect == (Object)null || (Object)(object)group == (Object)null)
		{
			Diag.Log("BeginDrag skipped: row lacks RectTransform or CanvasGroup");
		}
		else if ((Object)(object)((Component)this).transform.parent == (Object)(object)instance.inactiveModLayoutObject.transform)
		{
			if (!BeginOwnDrag())
			{
				Diag.Log("BeginDrag skipped: could not start own drag");
				return;
			}
			activeColumn = false;
			participating = true;
			ownsDrag = true;
			Diag.Log("BeginDrag owned by mod (inactive column)");
		}
		else
		{
			activeColumn = true;
			participating = true;
			Diag.Log("BeginDrag observed (active column)");
		}
	}

	private bool BeginOwnDrag()
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		dragCanvas = ((Component)this).GetComponentInParent<Canvas>();
		if ((Object)(object)dragCanvas == (Object)null)
		{
			return false;
		}
		sourceParent = ((Component)this).transform.parent;
		if ((Object)(object)sourceParent == (Object)null)
		{
			return false;
		}
		placeholder = new GameObject("DragActivatePlaceholder", new Type[1] { typeof(RectTransform) });
		placeholder.transform.SetParent(sourceParent, false);
		RectTransform component = placeholder.GetComponent<RectTransform>();
		Rect val = rect.rect;
		component.sizeDelta = new Vector2(0f, val.height);
		LayoutElement obj = placeholder.AddComponent<LayoutElement>();
		val = rect.rect;
		obj.preferredHeight = val.height;
		obj.flexibleWidth = 1f;
		placeholder.transform.SetSiblingIndex(((Component)this).transform.GetSiblingIndex());
		((Component)this).transform.SetParent(((Component)dragCanvas).transform, true);
		group.blocksRaycasts = false;
		group.alpha = 0.7f;
		return true;
	}

	public void OnDrag(PointerEventData eventData)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		if (ownsDrag && !((Object)(object)dragCanvas == (Object)null) && !((Object)(object)rect == (Object)null))
		{
			Transform transform = ((Component)dragCanvas).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			Vector2 val2 = default(Vector2);
			if (!((Object)(object)val == (Object)null) && RectTransformUtility.ScreenPointToLocalPointInRectangle(val, eventData.position, eventData.pressEventCamera, out val2))
			{
				((Transform)rect).localPosition = (Vector2)(val2);
			}
		}
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		bool num = participating;
		bool num2 = ownsDrag;
		bool flag = activeColumn;
		participating = false;
		ownsDrag = false;
		activeColumn = false;
		if (num2)
		{
			RestoreVisual();
		}
		if (!num)
		{
			return;
		}
		ModUIManager instance = ModUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return;
		}
		bool flag2 = RowDragInstaller.ColumnContains(flag ? instance.inactiveModLayoutObject : instance.activeModLayoutObject, eventData);
		Diag.Log(string.Format("EndDrag from {0} column, released at {1}, target column hit = {2}", flag ? "active" : "inactive", (eventData != null) ? ((object)eventData.position/*cast due to constrained. prefix*/).ToString() : "?", flag2));
		if (flag2)
		{
			ModElement component = ((Component)this).GetComponent<ModElement>();
			if ((Object)(object)component == (Object)null)
			{
				Diag.Log("EndDrag: row has no ModElement");
			}
			else
			{
				RowDragInstaller.RequestToggle(instance, component);
			}
		}
	}

	private void RestoreVisual()
	{
		if ((Object)(object)group != (Object)null)
		{
			group.alpha = 1f;
			group.blocksRaycasts = true;
		}
		if ((Object)(object)sourceParent != (Object)null)
		{
			((Component)this).transform.SetParent(sourceParent, false);
			if ((Object)(object)placeholder != (Object)null)
			{
				((Component)this).transform.SetSiblingIndex(placeholder.transform.GetSiblingIndex());
			}
		}
		if ((Object)(object)placeholder != (Object)null)
		{
			Object.Destroy((Object)(object)placeholder);
			placeholder = null;
		}
		sourceParent = null;
		dragCanvas = null;
	}

	private void OnDisable()
	{
		if (ownsDrag)
		{
			RestoreVisual();
		}
		ownsDrag = false;
		participating = false;
		activeColumn = false;
	}
}
