using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal sealed class ItemFrameGraphic : MaskableGraphic
{
	private readonly List<Vector3> _pos = new List<Vector3>(256);

	private readonly List<byte> _alpha = new List<byte>(256);

	private readonly List<int> _tris = new List<int>(512);

	private bool _built;

	internal void Configure(in ShapeOutline.Mask mask, float width, float height, float thickness, float radius)
	{
		FrameGeometry.Build(in mask, width, height, thickness, radius, _pos, _alpha, _tris);
		_built = _pos.Count > 0;
		((Graphic)this).SetVerticesDirty();
	}

	internal void ConfigureRect(float width, float height, float thickness, float radius)
	{
		Configure(default(ShapeOutline.Mask), width, height, thickness, radius);
	}

	protected override void OnPopulateMesh(VertexHelper vh)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		vh.Clear();
		if (_built)
		{
			Color color = ((Graphic)this).color;
			byte b = ToByte(color.r * 255f);
			byte b2 = ToByte(color.g * 255f);
			byte b3 = ToByte(color.b * 255f);
			float num = Mathf.Clamp01(color.a);
			int count = _pos.Count;
			for (int i = 0; i < count; i++)
			{
				vh.AddVert(_pos[i], new Color32(b, b2, b3, (byte)((float)(int)_alpha[i] * num)), (Vector4)(Vector2.zero));
			}
			int count2 = _tris.Count;
			for (int j = 0; j < count2; j += 3)
			{
				vh.AddTriangle(_tris[j], _tris[j + 1], _tris[j + 2]);
			}
		}
	}

	private static byte ToByte(float v)
	{
		if (!(v <= 0f))
		{
			if (!(v >= 255f))
			{
				return (byte)v;
			}
			return byte.MaxValue;
		}
		return 0;
	}
}
