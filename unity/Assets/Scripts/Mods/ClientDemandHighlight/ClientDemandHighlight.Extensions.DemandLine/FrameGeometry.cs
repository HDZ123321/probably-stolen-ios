using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class FrameGeometry
{
	private const float MaxFeather = 0.5f;

	private const int MinArcSegments = 2;

	private const int MaxArcSegments = 8;

	private static readonly byte[] RowAlpha = new byte[4] { 0, 255, 255, 0 };

	private static readonly byte[] CornerAlpha = new byte[4] { 0, 255, 255, 128 };

	private const byte ApexAlpha = 128;

	internal static void Build(in ShapeOutline.Mask mask, float width, float height, float thickness, float radius, List<Vector3> pos, List<byte> alpha, List<int> tris)
	{
		pos.Clear();
		alpha.Clear();
		tris.Clear();
		if (!(width >= 1f) || !(height >= 1f))
		{
			return;
		}
		int num = ((!mask.Usable) ? 1 : mask.W);
		int num2 = ((!mask.Usable) ? 1 : mask.H);
		float num3 = width / (float)num;
		float num4 = height / (float)num2;
		float num5 = Mathf.Min(num3, num4);
		float num6 = Mathf.Clamp(thickness, 0.5f, Mathf.Max(0.5f, num5 * 0.5f));
		float num7 = Mathf.Clamp(radius + num6, 0f, Mathf.Max(0f, num5 * 0.5f));
		float ri = Mathf.Max(0f, num7 - num6);
		float num8 = Mathf.Min(0.5f, num6 * 0.4f);
		bool square = radius <= 0f;
		float o = 0f - num8;
		float o2 = num8;
		float o3 = num6 - num8;
		float o4 = num6 + num8;
		float num9 = (0f - width) * 0.5f;
		float num10 = height * 0.5f;
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num; j++)
			{
				if (!At(in mask, num, num2, j, i))
				{
					continue;
				}
				if (!At(in mask, num, num2, j, i - 1) && !TopEdge(in mask, num, num2, j - 1, i))
				{
					int k;
					for (k = j; TopEdge(in mask, num, num2, k + 1, i); k++)
					{
					}
					float num11 = num9 + (float)j * num3;
					float num12 = num9 + (float)(k + 1) * num3;
					float num13 = num10 - (float)i * num4;
					float num14 = (Convex(in mask, num, num2, j, i, -1, -1) ? num7 : 0f);
					float num15 = (Convex(in mask, num, num2, k, i, 1, -1) ? num7 : 0f);
					Band(pos, alpha, tris, num11 + num14, num13, num12 - num15, num13, 0f, -1f, o, o2, o3, o4);
				}
				if (!At(in mask, num, num2, j, i + 1) && !BottomEdge(in mask, num, num2, j - 1, i))
				{
					int l;
					for (l = j; BottomEdge(in mask, num, num2, l + 1, i); l++)
					{
					}
					float num16 = num9 + (float)j * num3;
					float num17 = num9 + (float)(l + 1) * num3;
					float num18 = num10 - (float)(i + 1) * num4;
					float num19 = (Convex(in mask, num, num2, j, i, -1, 1) ? num7 : 0f);
					float num20 = (Convex(in mask, num, num2, l, i, 1, 1) ? num7 : 0f);
					Band(pos, alpha, tris, num16 + num19, num18, num17 - num20, num18, 0f, 1f, o, o2, o3, o4);
				}
				if (!At(in mask, num, num2, j - 1, i) && !LeftEdge(in mask, num, num2, j, i - 1))
				{
					int m;
					for (m = i; LeftEdge(in mask, num, num2, j, m + 1); m++)
					{
					}
					float num21 = num9 + (float)j * num3;
					float num22 = num10 - (float)i * num4;
					float num23 = num10 - (float)(m + 1) * num4;
					float num24 = (Convex(in mask, num, num2, j, i, -1, -1) ? num7 : 0f);
					float num25 = (Convex(in mask, num, num2, j, m, -1, 1) ? num7 : 0f);
					Band(pos, alpha, tris, num21, num22 - num24, num21, num23 + num25, 1f, 0f, o, o2, o3, o4);
				}
				if (!At(in mask, num, num2, j + 1, i) && !RightEdge(in mask, num, num2, j, i - 1))
				{
					int n;
					for (n = i; RightEdge(in mask, num, num2, j, n + 1); n++)
					{
					}
					float num26 = num9 + (float)(j + 1) * num3;
					float num27 = num10 - (float)i * num4;
					float num28 = num10 - (float)(n + 1) * num4;
					float num29 = (Convex(in mask, num, num2, j, i, 1, -1) ? num7 : 0f);
					float num30 = (Convex(in mask, num, num2, j, n, 1, 1) ? num7 : 0f);
					Band(pos, alpha, tris, num26, num27 - num29, num26, num28 + num30, -1f, 0f, o, o2, o3, o4);
				}
				for (int num31 = 0; num31 < 4; num31++)
				{
					int num32 = (((num31 & 1) != 0) ? 1 : (-1));
					int num33 = ((num31 >= 2) ? 1 : (-1));
					if (Convex(in mask, num, num2, j, i, num32, num33))
					{
						Corner(pos, alpha, tris, square, num9 + (float)(j + ((num32 > 0) ? 1 : 0)) * num3, num10 - (float)(i + ((num33 > 0) ? 1 : 0)) * num4, -num32, num33, num7, ri, num8);
					}
				}
				for (int num34 = 0; num34 < 4; num34++)
				{
					int num35 = (((num34 & 1) != 0) ? 1 : (-1));
					int num36 = ((num34 >= 2) ? 1 : (-1));
					if (Reflex(in mask, num, num2, j, i, num35, num36))
					{
						Concave(pos, alpha, tris, num9 + (float)(j + ((num35 > 0) ? 1 : 0)) * num3, num10 - (float)(i + ((num36 > 0) ? 1 : 0)) * num4, -num35, num36, num6, num8);
					}
				}
			}
		}
	}

	private static bool At(in ShapeOutline.Mask mask, int gw, int gh, int x, int y)
	{
		if (x >= 0 && y >= 0 && x < gw && y < gh)
		{
			if (mask.Usable)
			{
				return mask.Cells[y * mask.W + x];
			}
			return true;
		}
		return false;
	}

	private static bool TopEdge(in ShapeOutline.Mask m, int gw, int gh, int x, int y)
	{
		if (At(in m, gw, gh, x, y))
		{
			return !At(in m, gw, gh, x, y - 1);
		}
		return false;
	}

	private static bool BottomEdge(in ShapeOutline.Mask m, int gw, int gh, int x, int y)
	{
		if (At(in m, gw, gh, x, y))
		{
			return !At(in m, gw, gh, x, y + 1);
		}
		return false;
	}

	private static bool LeftEdge(in ShapeOutline.Mask m, int gw, int gh, int x, int y)
	{
		if (At(in m, gw, gh, x, y))
		{
			return !At(in m, gw, gh, x - 1, y);
		}
		return false;
	}

	private static bool RightEdge(in ShapeOutline.Mask m, int gw, int gh, int x, int y)
	{
		if (At(in m, gw, gh, x, y))
		{
			return !At(in m, gw, gh, x + 1, y);
		}
		return false;
	}

	private static bool Convex(in ShapeOutline.Mask m, int gw, int gh, int x, int y, int qx, int qy)
	{
		if (At(in m, gw, gh, x, y) && !At(in m, gw, gh, x + qx, y + qy) && !At(in m, gw, gh, x, y + qy))
		{
			return !At(in m, gw, gh, x + qx, y);
		}
		return false;
	}

	private static bool Reflex(in ShapeOutline.Mask m, int gw, int gh, int x, int y, int qx, int qy)
	{
		if (At(in m, gw, gh, x, y) && At(in m, gw, gh, x + qx, y) && At(in m, gw, gh, x, y + qy))
		{
			return !At(in m, gw, gh, x + qx, y + qy);
		}
		return false;
	}

	private static void Band(List<Vector3> pos, List<byte> alpha, List<int> tris, float ax, float ay, float bx, float by, float nx, float ny, float o0, float o1, float o2, float o3)
	{
		int count = pos.Count;
		AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o0, RowAlpha[0]);
		AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o1, RowAlpha[1]);
		AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o2, RowAlpha[2]);
		AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o3, RowAlpha[3]);
		for (int i = 0; i < 3; i++)
		{
			int num = count + i * 2;
			int num2 = num + 2;
			tris.Add(num);
			tris.Add(num + 1);
			tris.Add(num2 + 1);
			tris.Add(num);
			tris.Add(num2 + 1);
			tris.Add(num2);
		}
	}

	private static void AddRow(List<Vector3> pos, List<byte> alpha, float ax, float ay, float bx, float by, float nx, float ny, float o, byte a)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		pos.Add(new Vector3(ax + nx * o, ay + ny * o, 0f));
		alpha.Add(a);
		pos.Add(new Vector3(bx + nx * o, by + ny * o, 0f));
		alpha.Add(a);
	}

	private static void Corner(List<Vector3> pos, List<byte> alpha, List<int> tris, bool square, float vx, float vy, float ux, float uy, float ro, float ri, float f)
	{
		if (square)
		{
			Square(pos, alpha, tris, vx, vy, ux, uy, ro, f);
		}
		else
		{
			Arc(pos, alpha, tris, vx, vy, ux, uy, ro, ri, f);
		}
	}

	private static float Off(int i, float size, float f)
	{
		return i switch
		{
			2 => size - f, 
			1 => f, 
			0 => 0f - f, 
			_ => size, 
		};
	}

	private static void Square(List<Vector3> pos, List<byte> alpha, List<int> tris, float vx, float vy, float ux, float uy, float size, float f)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		int count = pos.Count;
		for (int i = 0; i < 4; i++)
		{
			float num = vy + uy * Off(i, size, f);
			for (int j = 0; j < 4; j++)
			{
				pos.Add(new Vector3(vx + ux * Off(j, size, f), num, 0f));
				alpha.Add((j >= i) ? CornerAlpha[i] : CornerAlpha[j]);
			}
		}
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < 3; l++)
			{
				int num2 = count + k * 4 + l;
				tris.Add(num2);
				tris.Add(num2 + 1);
				tris.Add(num2 + 5);
				tris.Add(num2);
				tris.Add(num2 + 5);
				tris.Add(num2 + 4);
			}
		}
	}

	private static void Concave(List<Vector3> pos, List<byte> alpha, List<int> tris, float vx, float vy, float ux, float uy, float t, float f)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		int num = Mathf.Clamp(Mathf.CeilToInt(t), 2, 8);
		float num2 = (1f - ux) * (MathF.PI / 2f);
		float num3 = ux * uy * (MathF.PI / 2f) / (float)num;
		float num4 = Mathf.Max(f, t - f);
		float num5 = t + f;
		int count = pos.Count;
		pos.Add(new Vector3(vx, vy, 0f));
		alpha.Add(128);
		int count2 = pos.Count;
		for (int i = 0; i <= num; i++)
		{
			float num6 = num2 + num3 * (float)i;
			float num7 = Mathf.Cos(num6);
			float num8 = Mathf.Sin(num6);
			pos.Add(new Vector3(vx + num7 * f, vy + num8 * f, 0f));
			alpha.Add(RowAlpha[1]);
			pos.Add(new Vector3(vx + num7 * num4, vy + num8 * num4, 0f));
			alpha.Add(RowAlpha[2]);
			pos.Add(new Vector3(vx + num7 * num5, vy + num8 * num5, 0f));
			alpha.Add(RowAlpha[3]);
		}
		for (int j = 0; j < num; j++)
		{
			int num9 = count2 + j * 3;
			tris.Add(count);
			tris.Add(num9);
			tris.Add(num9 + 3);
		}
		for (int k = 0; k < num; k++)
		{
			int num10 = count2 + k * 3;
			int num11 = num10 + 3;
			for (int l = 0; l < 2; l++)
			{
				tris.Add(num10 + l);
				tris.Add(num10 + l + 1);
				tris.Add(num11 + l + 1);
				tris.Add(num10 + l);
				tris.Add(num11 + l + 1);
				tris.Add(num11 + l);
			}
		}
	}

	private static void Arc(List<Vector3> pos, List<byte> alpha, List<int> tris, float vx, float vy, float ux, float uy, float ro, float ri, float f)
	{
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		float num = vx + ux * ro;
		float num2 = vy + uy * ro;
		float num3 = ro + f;
		float num4 = Mathf.Max(0f, ro - f);
		float num5 = Mathf.Max(0f, ri + f);
		float num6 = Mathf.Max(0f, ri - f);
		if (num4 < num5)
		{
			num4 = num5;
		}
		int num7 = Mathf.Clamp(Mathf.CeilToInt(ro * 0.5f), 2, 8);
		float num8 = (0f - uy) * (MathF.PI / 2f);
		float num9 = (0f - ux) * uy * (MathF.PI / 2f) / (float)num7;
		int count = pos.Count;
		for (int i = 0; i <= num7; i++)
		{
			float num10 = num8 + num9 * (float)i;
			float num11 = Mathf.Cos(num10);
			float num12 = Mathf.Sin(num10);
			pos.Add(new Vector3(num + num11 * num3, num2 + num12 * num3, 0f));
			alpha.Add(RowAlpha[0]);
			pos.Add(new Vector3(num + num11 * num4, num2 + num12 * num4, 0f));
			alpha.Add(RowAlpha[1]);
			pos.Add(new Vector3(num + num11 * num5, num2 + num12 * num5, 0f));
			alpha.Add(RowAlpha[2]);
			pos.Add(new Vector3(num + num11 * num6, num2 + num12 * num6, 0f));
			alpha.Add(RowAlpha[3]);
		}
		for (int j = 0; j < num7; j++)
		{
			int num13 = count + j * 4;
			int num14 = num13 + 4;
			for (int k = 0; k < 3; k++)
			{
				tris.Add(num13 + k);
				tris.Add(num13 + k + 1);
				tris.Add(num14 + k + 1);
				tris.Add(num13 + k);
				tris.Add(num14 + k + 1);
				tris.Add(num14 + k);
			}
		}
	}
}
