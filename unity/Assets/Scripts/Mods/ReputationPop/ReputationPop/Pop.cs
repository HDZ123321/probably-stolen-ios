using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace ReputationPop;

public static class Pop
{
	private class Layer
	{
		public TreeNodeRender n;

		public float dx;

		public float dy;

		public float delay;

		public Color c;
	}

	private class Spark
	{
		public TreeNodeRender n;

		public Vector2 p;

		public Vector2 v;

		public float life;

		public float age;

		public Color c;
	}

	private static readonly Dictionary<string, double> pending = new Dictionary<string, double>();

	private static readonly HashSet<TreeNodeRender> nodes = new HashSet<TreeNodeRender>();

	private static bool scheduled;

	private static bool enabled;

	internal static void Enable()
	{
		Clear();
		enabled = true;
	}

	internal static void Disable()
	{
		enabled = false;
		Clear();
	}

	internal static void Clear()
	{
		ModHelper.StopAllCoroutines("reputation_pop");
		pending.Clear();
		scheduled = false;
		foreach (TreeNodeRender item in new List<TreeNodeRender>(nodes))
		{
			Release(item);
		}
	}

	private static void Release(TreeNodeRender node)
	{
		nodes.Remove(node);
		if ((Object)(object)node != (Object)null)
		{
			Object.Destroy((Object)(object)((Component)node).gameObject);
		}
	}

	public static void Record(string faction, double delta)
	{
		if (!enabled || string.IsNullOrEmpty(faction) || double.IsNaN(delta) || double.IsInfinity(delta) || Math.Abs(delta) < 0.005)
		{
			return;
		}
		pending.TryGetValue(faction, out var value);
		pending[faction] = value + delta;
		if (scheduled)
		{
			return;
		}
		if ((Object)(object)StoreUIManager.Instance == (Object)null)
		{
			pending.Clear();
			return;
		}
		scheduled = true;
		if (ModHelper.StartCoroutine("reputation_pop", Flush()) == null)
		{
			scheduled = false;
			pending.Clear();
		}
	}

	private static IEnumerator Flush()
	{
		yield return (object)new WaitForSecondsRealtime(0.12f);
		List<KeyValuePair<string, double>> list = new List<KeyValuePair<string, double>>(pending);
		pending.Clear();
		scheduled = false;
		int num = 0;
		foreach (KeyValuePair<string, double> item in list)
		{
			try
			{
				Spawn(item.Key, item.Value, num);
			}
			catch (Exception ex)
			{
				if (ModEntry.Log != null)
				{
					ModEntry.Log.Error((object)("spawn failed: " + ex));
				}
			}
			num++;
		}
	}

	private static void Spawn(string faction, double delta, int index)
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		double num = Math.Round(Math.Abs(delta), 2);
		if (!(num <= 0.0))
		{
			string main = ((delta > 0.0) ? "+" : "-") + num.ToString("0.##", CultureInfo.InvariantCulture);
			string sub = ModEntry.L("rep_label", StoreReputation.GetFactionNameByID(faction));
			Vector2 start = StartPos();
			start.y += (float)index * 20f * Scale();
			StoreUIManager instance = StoreUIManager.Instance;
			if (enabled && (Object)(object)instance != (Object)null && (Object)(object)RenderHandler.current != (Object)null && (Object)(object)RenderHandler.current.overlayRoot != (Object)null)
			{
				ModHelper.StartCoroutine("reputation_pop", Run(start, main, sub, Bubble(faction), delta > 0.0));
			}
		}
	}

	private static float Scale()
	{
		float num = 1f;
		try
		{
			if ((Object)(object)RenderHandler.current != (Object)null && (Object)(object)RenderHandler.current.windowUICanvas != (Object)null)
			{
				num = RenderHandler.current.windowUICanvas.scaleFactor;
			}
		}
		catch (Exception)
		{
		}
		if (!(num > 0f))
		{
			return 1f;
		}
		return num;
	}

	private static Vector2 StartPos()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		float num = LetterboxManager.GameAreaX;
		float num2 = LetterboxManager.GameAreaY;
		float num3 = LetterboxManager.GameAreaWidth;
		float num4 = LetterboxManager.GameAreaHeight;
		return new Vector2(num + num3 * 0.5f, num2 + num4 * 0.575f);
	}

	private static Color Bubble(string faction)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		switch (faction)
		{
		case "FACTION_SECURITY":
			return new Color(0.93f, 0.22f, 0.22f, 1f);
		case "FACTION_BLACK_MARKET":
			return new Color(0.07f, 0.07f, 0.09f, 1f);
		case "FACTION_REVOLUTION":
			return new Color(0.25f, 0.82f, 0.35f, 1f);
		case "FACTION_UPPER_LEVEL":
		case "FACTION_TOURIST":
			return new Color(1f, 0.5f, 0.72f, 1f);
		default:
			return new Color(0.72f, 0.74f, 0.78f, 1f);
		}
	}

	private static bool IsDark(Color c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 0.25f;
	}

	private static Layer Make(string text, float size, Color c, float dx, float dy, float delay)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		TreeNodeRender val = TreeNodeRender.InstantiateText();
		if ((Object)(object)val == (Object)null)
		{
			return null;
		}
		nodes.Add(val);
		try
		{
			val.SetParent(RenderHandler.current.overlayRoot);
			if ((Object)(object)val.text == (Object)null)
			{
				Release(val);
				return null;
			}
			((TMP_Text)val.text).text = text;
			((TMP_Text)val.text).fontSize = size;
			((TMP_Text)val.text).enableAutoSizing = false;
			((TMP_Text)val.text).alignment = (TextAlignmentOptions)514;
			((TMP_Text)val.text).fontStyle = (FontStyles)1;
			((Graphic)val.text).color = c;
			((Graphic)val.text).raycastTarget = false;
			((Behaviour)val.text).enabled = true;
			val.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			val.rectTransform.sizeDelta = new Vector2(240f, 60f);
			return new Layer
			{
				n = val,
				dx = dx,
				dy = dy,
				delay = delay,
				c = c
			};
		}
		catch
		{
			Release(val);
			throw;
		}
	}

	private static Spark MakeSpark(Color col, bool up, float s)
	{
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		TreeNodeRender val = TreeNodeRender.Instantiate();
		if ((Object)(object)val == (Object)null)
		{
			return null;
		}
		nodes.Add(val);
		try
		{
			val.SetParent(RenderHandler.current.overlayRoot);
			if ((Object)(object)val.image == (Object)null)
			{
				Release(val);
				return null;
			}
			val.image.sprite = null;
			((Graphic)val.image).raycastTarget = false;
			((Behaviour)val.image).enabled = true;
			float num = Random.Range(1.4f, 2.6f);
			val.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			val.rectTransform.sizeDelta = new Vector2(num, num);
			float num2 = (up ? Random.Range(15f, 165f) : Random.Range(200f, 340f)) * (MathF.PI / 180f);
			float num3 = Random.Range(40f, 95f) * s * (up ? 1f : 0.5f);
			Color val2 = Color.Lerp(col, Color.white, IsDark(col) ? (0.6f + Random.value * 0.35f) : (Random.value * 0.6f));
			((Graphic)val.image).color = val2;
			return new Spark
			{
				n = val,
				v = new Vector2(Mathf.Cos(num2), Mathf.Sin(num2)) * num3,
				life = Random.Range(0.6f, 1.1f),
				c = val2
			};
		}
		catch
		{
			Release(val);
			throw;
		}
	}

	private static float PopScale(float t)
	{
		if (t < 0.12f)
		{
			return Mathf.Lerp(0.2f, 1.45f, t / 0.12f);
		}
		if (t < 0.3f)
		{
			return Mathf.Lerp(1.45f, 1f, (t - 0.12f) / 0.18f);
		}
		return 1f + 0.04f * Mathf.Sin((t - 0.3f) * 10f);
	}

	private static void Put(TreeNodeRender n, float x, float y, float sc)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = ((Transform)n.rectTransform).position;
		((Transform)n.rectTransform).position = new Vector3(x, y, position.z);
		((Transform)n.rectTransform).localScale = new Vector3(sc, sc, 1f);
	}

	private static IEnumerator Run(Vector2 start, string main, string sub, Color col, bool up)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		float s = Scale();
		bool num = IsDark(col);
		Color c = (num ? new Color(0.92f, 0.92f, 0.96f, 1f) : new Color(0.05f, 0.04f, 0.08f, 1f));
		Color c2 = (num ? col : Color.Lerp(col, Color.white, 0.45f));
		List<Layer> ls = new List<Layer>();
		List<Spark> sp = new List<Spark>();
		try
		{
			Layer layer = Make(main, 17f, c, 0.9f, -0.9f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(main, 17f, c, -0.9f, -0.9f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(main, 17f, c, 0f, -1.7f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			if (num)
			{
				layer = Make(main, 17f, c, 0.9f, 0.9f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
				layer = Make(main, 17f, c, -0.9f, 0.9f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
				layer = Make(main, 17f, c, 0f, 1.7f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
			}
			layer = Make(main, 17f, col, 0f, 0f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(sub, 7f, c, 0.7f, -12.2f, 0.12f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(sub, 7f, c2, 0f, -11.5f, 0.12f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			int num2 = (up ? 16 : 6);
			for (int i = 0; i < num2; i++)
			{
				Spark spark = MakeSpark(col, up, s);
				if (spark != null)
				{
					spark.p = start;
					sp.Add(spark);
				}
			}
			float t = 0f;
			while (enabled && t < 1.8f)
			{
				yield return null;
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				t += unscaledDeltaTime;
				float num3 = PopScale(t);
				float num4 = Mathf.Clamp01(t / 1.8f);
				float num5 = (up ? 1f : (-1f)) * (1f - Mathf.Pow(1f - num4, 2.2f)) * 30f;
				float num6 = Mathf.Sin(t * 9f) * (up ? 0.6f : 1.6f) * (1f - num4);
				float num7 = ((t < 1.15f) ? 1f : Mathf.Clamp01(1f - (t - 1.15f) / 0.65f));
				foreach (Layer item in ls)
				{
					if (!((Object)(object)item.n == (Object)null) && !((Object)(object)item.n.text == (Object)null))
					{
						float a = ((item.delay > 0f) ? (Mathf.Clamp01((t - item.delay) / 0.15f) * num7) : num7);
						Color c3 = item.c;
						c3.a = a;
						((Graphic)item.n.text).color = c3;
						Put(item.n, start.x + (item.dx + num6) * s * num3, start.y + num5 * s + item.dy * s * num3, num3);
					}
				}
				foreach (Spark item2 in sp)
				{
					if (!((Object)(object)item2.n == (Object)null) && !((Object)(object)item2.n.image == (Object)null))
					{
						item2.age += unscaledDeltaTime;
						item2.v.y -= 120f * s * unscaledDeltaTime;
						item2.p += item2.v * unscaledDeltaTime;
						Color c4 = item2.c;
						c4.a = Mathf.Clamp01(1f - item2.age / item2.life);
						((Graphic)item2.n.image).color = c4;
						Put(item2.n, item2.p.x, item2.p.y, 1f);
					}
				}
			}
		}
		finally
		{
			foreach (Layer item3 in ls)
			{
				Release(item3.n);
			}
			foreach (Spark item4 in sp)
			{
				Release(item4.n);
			}
		}
	}
}
