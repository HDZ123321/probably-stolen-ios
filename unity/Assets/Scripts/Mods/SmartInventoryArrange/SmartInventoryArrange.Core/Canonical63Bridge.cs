using System.Linq;
using System.Threading;
using SiaCanon63.Core;

namespace SmartInventoryArrange.Core;

public static class Canonical63Bridge
{
	public sealed record Result(Placement[] Placements, double SeedMs, double SolveMs, string SeedKind, string Reason, bool Restarted);

	private static SiaCanon63.Core.ShapeMask Mask(ShapeMask m)
	{
		return new SiaCanon63.Core.ShapeMask(m.Cells.Select((Cell c) => new SiaCanon63.Core.Cell(c.X, c.Y)));
	}

	internal static Result Run(LayoutProblem p, CancellationToken cancel)
	{
		SiaCanon63.Core.CanonicalLegacy.Output output = SiaCanon63.Core.CanonicalLegacy.Cold(new SiaCanon63.Core.LayoutProblem
		{
			Width = p.Width,
			Height = p.Height,
			Usable = p.Usable,
			CategoryOrder = p.CategoryOrder,
			Items = p.Items.Select((LayoutItem i) => new SiaCanon63.Core.LayoutItem
			{
				StableId = i.StableId,
				ItemId = i.ItemId,
				PrimaryCategory = i.PrimaryCategory,
				Categories = i.Categories,
				VisualPriority = i.VisualPriority,
				Orientations = i.Orientations.Select((Orientation o) => new SiaCanon63.Core.Orientation(o.GameOrientation, Mask(o.Mask), o.Rotated)).ToArray()
			}).ToArray(),
			Fixed = p.Fixed.Select((Placement z) => new SiaCanon63.Core.Placement(z.StableId, z.X, z.Y, z.GameOrientation, Mask(z.Mask), z.Category, z.Rotated)).ToArray()
		}, null, cancel);
		return new Result(output.Placements.Select((SiaCanon63.Core.Placement a) => new Placement(a.StableId, a.X, a.Y, a.GameOrientation, new ShapeMask(a.Mask.Cells.Select((SiaCanon63.Core.Cell c) => new Cell(c.X, c.Y))), a.Category, a.Rotated)).ToArray(), output.BootstrapMs, output.ReferenceMs, output.SeedKind, output.Reason, output.Restarted);
	}
}
