using UnityEngine;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class OutlineStyleExtensions
{
	private static readonly Color Green = new Color(0.3f, 0.9f, 0.35f, 0.95f);

	private static readonly Color Amber = new Color(1f, 0.7f, 0.1f, 0.95f);

	private static readonly Color Red = new Color(0.95f, 0.22f, 0.2f, 0.95f);

	internal static Color ColorOf(this OutlineStyle style)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		return (Color)(style switch
		{
			OutlineStyle.Normal => Green, 
			OutlineStyle.Stolen => Amber, 
			OutlineStyle.Contraband => Red, 
			_ => new Color(0f, 0f, 0f, 0f), 
		});
	}
}
