using System;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal sealed class MachineAnimation
{
	private readonly Texture2D sheet;

	private readonly int width;

	private readonly int height;

	private readonly Vector2 pivot;

	private readonly float pixelsPerUnit;

	private readonly int[] frameEnds;

	private readonly Sprite[] frames;

	internal int Duration => frameEnds[frameEnds.Length - 1];

	internal MachineAnimation(Texture2D sheet, int width, int height, Vector2 pivot, float pixelsPerUnit, int[] delays)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		this.sheet = sheet;
		this.width = width;
		this.height = height;
		this.pivot = pivot;
		this.pixelsPerUnit = pixelsPerUnit;
		frames = (Sprite[])(object)new Sprite[delays.Length];
		frameEnds = new int[delays.Length];
		int num = 0;
		for (int i = 0; i < delays.Length; i++)
		{
			num = (frameEnds[i] = num + delays[i]);
		}
	}

	internal Sprite FrameAt(long elapsed)
	{
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)(Math.Max(0L, elapsed) % Duration);
		int num2 = Array.BinarySearch(frameEnds, num + 1);
		if (num2 < 0)
		{
			num2 = ~num2;
		}
		if (AutomaticPlayback.LowFrameRate)
		{
			num2 -= num2 & 1;
		}
		if ((Object)(object)frames[num2] == (Object)null)
		{
			int num3 = num2 % 8 * width;
			int num4 = ((Texture)sheet).height - (num2 / 8 + 1) * height;
			frames[num2] = Sprite.Create(sheet, new Rect((float)num3, (float)num4, (float)width, (float)height), pivot, pixelsPerUnit, 0u, (SpriteMeshType)0);
			MachineAnimationAssets.OwnedFrames.Add(frames[num2]);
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
