using System.Linq;
using System.Threading;
using SiaTemplate63.Core;

namespace SmartInventoryArrange.Core;

internal static class TemplateAccounting
{
	internal sealed record Result(long TotalNodes, Placement[][] Layouts);

	internal static Result Run(LayoutProblem sub, GenerationWork? work, CancellationToken cancel)
	{
		work?.Debit(WorkStage.Template, 8000 + 2400L * (long)sub.Items.Count + 50L * (long)sub.Usable.Length);
		SiaTemplate63.Core.LayoutProblem layoutProblem = new SiaTemplate63.Core.LayoutProblem
		{
			Width = sub.Width,
			Height = sub.Height,
			Usable = sub.Usable,
			CategoryOrder = sub.CategoryOrder,
			Items = sub.Items.Select((LayoutItem i) => new SiaTemplate63.Core.LayoutItem
			{
				StableId = i.StableId,
				ItemId = i.ItemId,
				PrimaryCategory = i.PrimaryCategory,
				Categories = i.Categories,
				VisualPriority = i.VisualPriority,
				Orientations = i.Orientations.Select((Orientation o) => new SiaTemplate63.Core.Orientation(o.GameOrientation, new SiaTemplate63.Core.ShapeMask(o.Mask.Cells.Select((Cell c) => new SiaTemplate63.Core.Cell(c.X, c.Y))), o.Rotated)).ToArray()
			}).ToArray()
		};
		GenerationWork active = SiaTemplate63.Core.TemplateAccounting.Active;
		try
		{
			SiaTemplate63.Core.TemplateAccounting.Active = work;
			SiaTemplate63.Core.Placement[][] array = new SiaTemplate63.Core.Native34Solver
			{
				DefaultOrientationVisuals = true
			}.PackBlockTemplates(layoutProblem, cancel);
			work?.Debit(WorkStage.Template, 2800 + 1300L * (long)layoutProblem.Items.Count * array.Length);
			Placement[][] layouts = array.Select((SiaTemplate63.Core.Placement[] a) => a.Select((SiaTemplate63.Core.Placement z) => new Placement(z.StableId, z.X, z.Y, z.GameOrientation, new ShapeMask(z.Mask.Cells.Select((SiaTemplate63.Core.Cell c) => new Cell(c.X, c.Y))), z.Category, z.Rotated)).ToArray()).ToArray();
			return new Result(0L, layouts);
		}
		finally
		{
			SiaTemplate63.Core.TemplateAccounting.Active = active;
		}
	}
}
