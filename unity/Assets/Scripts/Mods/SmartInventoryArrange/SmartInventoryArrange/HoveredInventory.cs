using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SmartInventoryArrange;

internal static class HoveredInventory
{
	internal static OpenInventories.Target? Capture()
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		NativeIdentity.AssertMainThread();
		if (!((Object)(object)EventSystem.current == (Object)null))
		{
			ItemMouseDragHandler current = ItemMouseDragHandler.current;
			if (current == null || !current.IsDraggingItem)
			{
				List<RaycastResult> list = new List<RaycastResult>();
				EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
				{
					position = (Vector2)(MInput.mousePosition)
				}, list);
				if (list.Count != 0)
				{
					RaycastResult val = list[0];
					if (!((Object)(object)val.gameObject == (Object)null))
					{
						val = list[0];
						if (val.gameObject.activeInHierarchy)
						{
							val = list[0];
							TreeNodeRender val2 = val.gameObject.GetComponentInParent<TreeNodeRender>();
							HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
							GameGridInventory inventory = null;
							PixelWindow val3 = null;
							while ((Object)(object)val2 != (Object)null && hashSet.Add(NativeIdentity.Of(val2)))
							{
								if (val2.window != null)
								{
									val3 = val2.window;
									break;
								}
								if (inventory == null)
								{
									PixelElement element = val2.element;
									GameItem val4 = (GameItem)(object)((element is GameItem) ? element : null);
									if (val4 != null)
									{
										GameInventory parentInventory = val4.parentInventory;
										inventory = (GameGridInventory)(object)((parentInventory is GameGridInventory) ? parentInventory : null);
										if (inventory == null)
										{
											return null;
										}
									}
									else
									{
										PixelElement element2 = val2.element;
										GameInventory val5 = (GameInventory)(object)((element2 is GameInventory) ? element2 : null);
										if (val5 != null)
										{
											inventory = (GameGridInventory)(object)((val5 is GameGridInventory) ? val5 : null);
											if (inventory == null)
											{
												return null;
											}
										}
									}
								}
								val2 = val2.parent;
							}
							if (val3 == null || inventory == null)
							{
								return null;
							}
							return OpenInventories.Snapshot(val3).FirstOrDefault((OpenInventories.Target t) => t.Inventory == inventory);
						}
					}
				}
				return null;
			}
		}
		return null;
	}
}
