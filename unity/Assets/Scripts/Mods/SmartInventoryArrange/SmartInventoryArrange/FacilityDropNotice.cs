using System;
using UnityEngine;

namespace SmartInventoryArrange;

internal sealed class FacilityDropNotice
{
	private readonly GameItem _item;

	private readonly GameItem _owner;

	private readonly GameInventory? _source;

	private readonly long _lifecycle;

	private bool _shown;

	private FacilityDropNotice(GameItem item, GameItem owner)
	{
		_item = item;
		_owner = owner;
		_source = item.parentInventory;
		_lifecycle = SmartArrangeMod.Lifecycle.Generation;
	}

	internal static FacilityDropNotice For(GameItem item, GameItem owner)
	{
		return new FacilityDropNotice(item, owner);
	}

	internal bool Matches(GameItem item, GameItem owner)
	{
		if (item == _item && owner == _owner && _item.parentInventory == _source)
		{
			return SmartArrangeMod.Lifecycle.IsCurrent(_lifecycle);
		}
		return false;
	}

	internal bool ShowFailure()
	{
		if (!_shown && _source != null && Matches(_item, _owner) && _item.unitCount > 0 && Application.isFocused)
		{
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if (gui == null || !gui.Model.IsOpen)
			{
				ItemMouseDragHandler current = ItemMouseDragHandler.current;
				if (current == null || !current.IsDraggingItem)
				{
					ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
					if (current2 == null || !current2.IsGroupDragging)
					{
						_shown = true;
						try
						{
							string nakedText = RichTextGenerator.InsertItemInOtherItem(_item, _owner, false, (RichTextBuilder)null).nakedText;
							if (string.IsNullOrEmpty(nakedText))
							{
								return false;
							}
							SmartInsertFeedback.NativeFacilityFailure(nakedText);
							return true;
						}
						catch (Exception error)
						{
							InputRecovery.PatchFault("facility-drop-feedback", error);
							return false;
						}
					}
				}
			}
		}
		return false;
	}
}
