using System;

public static class AlarmArt
{
	public enum Hit
	{
		None,
		Close,
		Tab0,
		Tab1,
		Tab2,
		Up0,
		Down0,
		Up1,
		Down1,
		Up2,
		Down2,
		Off,
		Ok
	}

	public sealed class View
	{
		public int Tab;

		public string Title = "";

		public string Tab0 = "";

		public string Tab1 = "";

		public string Tab2 = "";

		public string Off = "";

		public string Ok = "";

		public string Status = "";

		public string AmPm = "";

		public int Selected = -1;

		public string[] Clock = new string[2] { "", "" };

		public string[] Timer = new string[3] { "", "", "" };

		public string[] Units = new string[3] { "", "", "" };

		public Hit Hover;
	}

	private enum Anchor
	{
		LeftTop,
		Middle,
		LeftMiddle
	}

	public const int W = 232;

	public const int H = 160;

	public const int S = 2;

	public const int PW = 464;

	public const int PH = 320;

	private const uint Dark = 4280885812u;

	private const uint Body = 4282333256u;

	private const uint Teal = 4287283131u;

	private const uint Rust = 4288367165u;

	private const uint Paper = 4291085488u;

	private const uint Cream = 4292989340u;

	private const uint Orange = 4289882958u;

	private const uint Dim = 4286083202u;

	public const int SwatchBase = 100;

	private const int Cols = 15;

	private const int SwSize = 11;

	private const int SwStep = 14;

	private const int SwX = 12;

	private const int SwY = 62;

	private const int ClockCx = 108;

	private const int ClockY = 56;

	private const int TimerY = 52;

	private const int BtnY = 134;

	private const int BtnH = 18;

	private const int BtnW = 90;

	private const int OffX = 8;

	private const int OkX = 134;

	private const int TabY = 24;

	private const int TabX = 8;

	private const int TabW = 72;

	private const int CloseX = 216;

	public static readonly uint[] Palette = new uint[60]
	{
		4294373078u, 4293580448u, 4291736714u, 4294243052u, 4293453018u, 4290690748u, 4289372308u, 4288059546u, 4288056448u, 4287403678u,
		4286149742u, 4285429374u, 4283716698u, 4282137668u, 4280558636u, 4293714016u, 4293969980u, 4292784720u, 4293437496u, 4291206708u,
		4293831298u, 4292902960u, 4293032032u, 4290536518u, 4291705912u, 4289349180u, 4286064692u, 4293301930u, 4292237944u, 4291317900u,
		4292258424u, 4291072604u, 4289759332u, 4288046144u, 4284497968u, 4282526758u, 4290037850u, 4286744124u, 4284773440u, 4284257868u,
		4287416480u, 4284528824u, 4282158216u, 4281228358u, 4280174140u, 4288727270u, 4285442774u, 4283481830u, 4282412734u, 4281094304u,
		4284774540u, 4281089134u, 4280165446u, 4291343590u, 4288711880u, 4286082760u, 4285418636u, 4282789984u, 4288046200u, 4288691320u
	};

	private static readonly int[] ClockX = new int[2] { 86, 130 };

	private static readonly int[] TimerX = new int[3] { 54, 116, 178 };

	private static uint[] _buf;

	private static int _w;

	private static int _h;

	public static void Render(uint[] buf, View v)
	{
		_buf = buf;
		_w = 464;
		_h = 320;
		Array.Clear(buf, 0, buf.Length);
		Frame(v.Title);
		CloseButton(v.Hover == Hit.Close);
		Tabs(v);
		if (v.Tab == 2)
		{
			Text(GlyphData.Small, v.Status, 116, 52, 4291085488u, Anchor.Middle);
			for (int i = 0; i < Palette.Length; i++)
			{
				int num = 12 + i % 15 * 14;
				int num2 = 62 + i / 15 * 14;
				bool flag = v.Hover == (Hit)(100 + i);
				if (i == v.Selected)
				{
					RectOutline(num - 2, num2 - 2, num + 11 + 1, num2 + 11 + 1, 4292989340u);
				}
				else if (flag)
				{
					RectOutline(num - 1, num2 - 1, num + 11, num2 + 11, 4291085488u);
				}
				Rect(num, num2, num + 11 - 1, num2 + 11 - 1, Palette[i]);
				RectOutline(num, num2, num + 11 - 1, num2 + 11 - 1, 4280885812u);
			}
		}
		else if (v.Tab == 0)
		{
			for (int i = 0; i < 2; i++)
			{
				TextBig(v.Clock[i], ClockX[i], 72);
				Arrow(ClockX[i], 52, up: true, v.Hover == UpHit(i));
				Arrow(ClockX[i], 92, up: false, v.Hover == DownHit(i));
			}
			TextBig(":", 108, 71);
			Text(GlyphData.Small, v.AmPm, 154, 76, 4291085488u, Anchor.LeftMiddle);
			Text(GlyphData.Small, v.Status, 116, 110, 4291085488u, Anchor.Middle);
		}
		else
		{
			for (int i = 0; i < 3; i++)
			{
				TextBig(v.Timer[i], TimerX[i], 68);
				Arrow(TimerX[i], 48, up: true, v.Hover == UpHit(i));
				Arrow(TimerX[i], 88, up: false, v.Hover == DownHit(i));
				Text(GlyphData.Small, v.Units[i], TimerX[i] + 22, 74, 4291085488u, Anchor.LeftMiddle);
			}
			Text(GlyphData.Small, v.Status, 116, 112, 4291085488u, Anchor.Middle);
		}
		Button(8, 134, 90, v.Off, (v.Tab == 2) ? 4286083202u : 4288367165u, v.Hover == Hit.Off);
		Button(134, 134, 90, v.Ok, 4289882958u, v.Hover == Hit.Ok);
	}

	public static Hit HitTest(int tab, int x, int y)
	{
		if (x >= 214 && x <= 229 && y >= 1 && y <= 16)
		{
			return Hit.Close;
		}
		if (y >= 24 && y <= 41)
		{
			if (x >= 8 && x < 80)
			{
				return Hit.Tab0;
			}
			if (x >= 80 && x < 152)
			{
				return Hit.Tab1;
			}
			if (x >= 152 && x < 224)
			{
				return Hit.Tab2;
			}
		}
		if (y >= 134 && y < 152)
		{
			if (x >= 8 && x < 98)
			{
				return Hit.Off;
			}
			if (x >= 134 && x < 224)
			{
				return Hit.Ok;
			}
		}
		int[] array;
		switch (tab)
		{
		case 2:
		{
			int num = x - 10;
			int num2 = y - 60;
			if (num < 0 || num2 < 0)
			{
				return Hit.None;
			}
			int num3 = num / 14;
			int num4 = num2 / 14;
			if (num3 >= 15 || num4 >= Palette.Length / 15)
			{
				return Hit.None;
			}
			return (Hit)(100 + num4 * 15 + num3);
		}
		default:
			array = TimerX;
			break;
		case 0:
			array = ClockX;
			break;
		}
		int[] array2 = array;
		int num5 = ((tab == 0) ? 56 : 52);
		int num6 = ((tab == 0) ? 14 : 16);
		for (int i = 0; i < array2.Length; i++)
		{
			if (Math.Abs(x - array2[i]) <= num6)
			{
				if (y >= num5 - 12 && y < num5 + 16)
				{
					return UpHit(i);
				}
				if (y >= num5 + 16 && y <= num5 + 44)
				{
					return DownHit(i);
				}
			}
		}
		return Hit.None;
	}

	public static Hit UpHit(int i)
	{
		return i switch
		{
			1 => Hit.Up1, 
			0 => Hit.Up0, 
			_ => Hit.Up2, 
		};
	}

	public static Hit DownHit(int i)
	{
		return i switch
		{
			1 => Hit.Down1, 
			0 => Hit.Down0, 
			_ => Hit.Down2, 
		};
	}

	private static void Frame(string title)
	{
		int num = 380;
		for (int i = 0; i < 160; i++)
		{
			for (int j = 0; j < 232; j++)
			{
				int num2 = j + i;
				if (num2 <= num)
				{
					bool flag = j == 0 || i == 0 || j == 231 || i == 159 || num2 == num;
					Px(j, i, flag ? 4287283131u : 4280885812u);
				}
			}
		}
		for (int i = 0; i <= 17; i++)
		{
			for (int j = Math.Max(0, i - 11); j < 232; j++)
			{
				Px(j, i, 4287283131u);
			}
		}
		Text(GlyphData.Small, title, 8, 1, 4280885812u, Anchor.LeftTop);
	}

	private static void CloseButton(bool hover)
	{
		int num = 216;
		Rect(num, 3, num + 11, 14, hover ? 4292989340u : 4291085488u);
		RectOutline(num, 3, num + 11, 14, 4280885812u);
		for (int i = 0; i <= 5; i++)
		{
			Px(num + 3 + i, 6 + i, 4288367165u);
			if (i < 5)
			{
				Px(num + 4 + i, 6 + i, 4288367165u);
			}
			Px(num + 8 - i, 6 + i, 4288367165u);
			if (i < 5)
			{
				Px(num + 7 - i, 6 + i, 4288367165u);
			}
		}
	}

	private static void Tabs(View v)
	{
		string[] array = new string[3] { v.Tab0, v.Tab1, v.Tab2 };
		for (int i = 0; i < 3; i++)
		{
			bool flag = i == v.Tab;
			bool flag2 = !flag && v.Hover == (Hit)(i switch
			{
				1 => 3, 
				0 => 2, 
				_ => 4, 
			});
			int num = 8 + i * 72;
			Rect(num, 24, num + 72 - 2, 41, flag ? 4287283131u : 4282333256u);
			Text(GlyphData.Small, array[i], num + 36 - 1, 33, flag ? 4280885812u : (flag2 ? 4291085488u : 4286083202u), Anchor.Middle);
		}
	}

	private static void Button(int x, int y, int w, string label, uint color, bool hover)
	{
		uint c = (hover ? Mix(color, 4292989340u, 0.25f) : color);
		Rect(x, y, x + w - 1, y + 18 - 1, c);
		for (int i = x; i < x + w; i++)
		{
			Px(i, y + 18 - 1, 4280885812u);
		}
		for (int j = y; j < y + 18; j++)
		{
			Px(x + w - 1, j, 4280885812u);
		}
		Text(GlyphData.Small, label, x + w / 2, y + 9, 4292989340u, Anchor.Middle);
	}

	private static void Arrow(int cx, int cy, bool up, bool hover)
	{
		int num = (up ? (cy - 5) : (cy - 4));
		Rect(cx - 10, num, cx + 10, num + 10, hover ? 4287283131u : 4282333256u);
		uint c = (hover ? 4280885812u : 4287283131u);
		for (int i = 0; i < 6; i++)
		{
			int y = (up ? (num + 2 + i) : (num + 8 - i));
			for (int j = cx - i; j <= cx + i; j++)
			{
				Px(j, y, c);
			}
		}
	}

	private static void TextBig(string s, int x, int y)
	{
		Text(GlyphData.Big, s, x, y, 4292989340u, Anchor.Middle);
	}

	private static void Text(GlyphFont f, string s, int x, int y, uint color, Anchor a)
	{
		if (f != null && !string.IsNullOrEmpty(s))
		{
			int num = x * 2 * 64;
			if (a == Anchor.Middle)
			{
				num -= f.Length64(s) / 2;
			}
			int baseline = ((a == Anchor.LeftTop) ? (y * 2 + f.Ascent) : (y * 2 + (int)Math.Round((double)(f.Ascent - f.Descent) / 2.0, MidpointRounding.AwayFromZero)));
			f.Draw(_buf, _w, _h, s, num, baseline, color);
		}
	}

	private static void Px(int x, int y, uint c)
	{
		if (x < 0 || y < 0 || x >= 232 || y >= 160)
		{
			return;
		}
		for (int i = 0; i < 2; i++)
		{
			int num = (y * 2 + i) * _w + x * 2;
			for (int j = 0; j < 2; j++)
			{
				_buf[num + j] = c;
			}
		}
	}

	private static void Rect(int x0, int y0, int x1, int y1, uint c)
	{
		for (int i = y0; i <= y1; i++)
		{
			for (int j = x0; j <= x1; j++)
			{
				Px(j, i, c);
			}
		}
	}

	private static void RectOutline(int x0, int y0, int x1, int y1, uint c)
	{
		for (int i = x0; i <= x1; i++)
		{
			Px(i, y0, c);
			Px(i, y1, c);
		}
		for (int j = y0; j <= y1; j++)
		{
			Px(x0, j, c);
			Px(x1, j, c);
		}
	}

	private static uint Mix(uint a, uint b, float t)
	{
		int num = (int)((float)((a >> 16) & 0xFF) * (1f - t) + (float)((b >> 16) & 0xFF) * t);
		int num2 = (int)((float)((a >> 8) & 0xFF) * (1f - t) + (float)((b >> 8) & 0xFF) * t);
		int num3 = (int)((float)(a & 0xFF) * (1f - t) + (float)(b & 0xFF) * t);
		return (uint)(-16777216 | (num << 16) | (num2 << 8) | num3);
	}
}
