using System;
using UnityEngine;

namespace Snowforge.StorageAppearance;

internal sealed class MachineAnimation
{
	private readonly Texture2D sheet;

	private readonly Vector2 pivot;

	private readonly float pixelsPerUnit;

	private readonly int size;

	private readonly int[] frameEnds;

	private readonly Sprite[] frames;

	internal MachineAnimation(Texture2D sheet, Sprite still, int[] durations)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		this.sheet = sheet;
		float x = still.pivot.x;
		Rect rect = still.rect;
		float num = x / rect.width;
		float y = still.pivot.y;
		rect = still.rect;
		pivot = new Vector2(num, y / rect.height);
		pixelsPerUnit = still.pixelsPerUnit;
		rect = still.rect;
		size = (int)rect.width;
		frames = (Sprite[])(object)new Sprite[durations.Length];
		frameEnds = new int[durations.Length];
		int num2 = 0;
		for (int i = 0; i < durations.Length; i++)
		{
			num2 = (frameEnds[i] = num2 + durations[i]);
		}
	}

	internal Sprite FrameAt(long elapsed)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)(elapsed % frameEnds[frameEnds.Length - 1]);
		int num2 = Array.BinarySearch(frameEnds, num + 1);
		if (num2 < 0)
		{
			num2 = ~num2;
		}
		if ((Object)(object)frames[num2] == (Object)null)
		{
			int num3 = num2 % 8 * size;
			int num4 = ((Texture)sheet).height - (num2 / 8 + 1) * size;
			frames[num2] = Sprite.Create(sheet, new Rect((float)num3, (float)num4, (float)size, (float)size), pivot, pixelsPerUnit, 0u, (SpriteMeshType)0);
		}
		return frames[num2];
	}

	internal void Release()
	{
		Sprite[] array = frames;
		foreach (Sprite val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				Object.Destroy((Object)(object)val);
			}
		}
	}
}
