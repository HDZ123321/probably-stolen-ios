public class ClockSpot
{
	public string Id;

	public int X;

	public int Y;

	public bool Slanted;

	public bool Standing;

	public bool Flush;

	public int DepthSide;

	public int DepthTop;

	public uint Body = ClockArt.Frame;

	public uint Back = ClockArt.BackFill;

	public uint Top = ClockArt.BackFill;

	public uint Hi = ClockArt.FrameHi;

	public uint Mid = ClockArt.FrameMid;

	public bool Custom;

	public uint Color;

	public int Version;

	private uint _dBody;

	private uint _dBack;

	private uint _dTop;

	private uint _dHi;

	private uint _dMid;

	public int PostCut;

	public int ShadowX = 1;

	public int ShadowY = 1;

	public bool ShadowDark;

	public string RefPath;

	public int OrderOffset;

	public static readonly ClockSpot[] All = Init(new ClockSpot[4]
	{
		new ClockSpot
		{
			Id = "tv",
			X = 861,
			Y = 71,
			Slanted = true
		},
		new ClockSpot
		{
			Id = "monitor",
			X = 244,
			Y = 99,
			DepthSide = 3,
			PostCut = 3,
			ShadowX = 1,
			ShadowY = 2,
			ShadowDark = true,
			RefPath = "--Interactable/CalendarTop",
			OrderOffset = 4
		},
		new ClockSpot
		{
			Id = "desk",
			X = 724,
			Y = 277,
			Standing = true,
			DepthTop = 2,
			Body = Rgb(168, 174, 165),
			Back = Rgb(128, 146, 155),
			RefPath = "--Interactable/NegociationTablet",
			OrderOffset = 1
		},
		new ClockSpot
		{
			Id = "panel",
			X = 528,
			Y = 333,
			Flush = true,
			DepthTop = 4,
			Top = Rgb(136, 148, 138),
			RefPath = "--Physical Store--/Desk",
			OrderOffset = 1
		}
	});

	private void SaveDefaults()
	{
		_dBody = Body;
		_dBack = Back;
		_dTop = Top;
		_dHi = Hi;
		_dMid = Mid;
	}

	public void SetColor(uint c)
	{
		uint b = ClockArt.Rgb(41, 34, 52);
		Custom = true;
		Color = c;
		Body = c;
		Back = ClockArt.Mix(c, b, 0.22f);
		Top = ClockArt.Mix(c, uint.MaxValue, 0.12f);
		Hi = ClockArt.Mix(c, uint.MaxValue, 0.2f);
		Mid = ClockArt.Mix(c, b, 0.35f);
		Version++;
	}

	public void ResetColor()
	{
		Custom = false;
		Body = _dBody;
		Back = _dBack;
		Top = _dTop;
		Hi = _dHi;
		Mid = _dMid;
		Version++;
	}

	private static uint Rgb(int r, int g, int b)
	{
		return ClockArt.Rgb(r, g, b);
	}

	private static ClockSpot[] Init(ClockSpot[] all)
	{
		foreach (ClockSpot clockSpot in all)
		{
			clockSpot.SaveDefaults();
		}
		return all;
	}
}
