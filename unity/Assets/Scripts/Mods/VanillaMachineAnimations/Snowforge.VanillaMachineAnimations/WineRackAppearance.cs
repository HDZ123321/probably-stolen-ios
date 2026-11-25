using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal sealed class WineRackAppearance
{
	private readonly List<(Image Image, float Alpha)> bottles = new List<(Image, float)>(12);

	private bool suppressed;

	internal void Sync(List<TreeNodeRender> real, List<TreeNodeRender> drag)
	{
		Restore();
		bottles.Clear();
		Sprite val = RenderHandler.TryLoadFromAtlas("Items/items_winemaking", "wine_bottom");
		if (!((Object)(object)val == (Object)null))
		{
			Collect(real, val);
			Collect(drag, val);
		}
	}

	private void Collect(List<TreeNodeRender> layers, Sprite stockBottle)
	{
		foreach (TreeNodeRender layer in layers)
		{
			Image val = (((Object)(object)layer != (Object)null && ((Component)layer).gameObject.activeSelf) ? layer.image : null);
			if ((Object)(object)val != (Object)null && (Object)(object)val.overrideSprite == (Object)(object)stockBottle)
			{
				bottles.Add((val, ((Graphic)val).canvasRenderer.GetAlpha()));
			}
		}
	}

	internal void Suppress()
	{
		foreach (var bottle in bottles)
		{
			if ((Object)(object)bottle.Image != (Object)null)
			{
				((Graphic)bottle.Image).canvasRenderer.SetAlpha(0f);
			}
		}
		suppressed = bottles.Count > 0;
	}

	internal void Restore()
	{
		if (!suppressed)
		{
			return;
		}
		foreach (var bottle in bottles)
		{
			if ((Object)(object)bottle.Image != (Object)null && ((Graphic)bottle.Image).canvasRenderer.GetAlpha() == 0f)
			{
				((Graphic)bottle.Image).canvasRenderer.SetAlpha(bottle.Alpha);
			}
		}
		suppressed = false;
	}
}
