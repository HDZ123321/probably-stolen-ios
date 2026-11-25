using System;
using System.Threading;
using SiaCanon63.Core;

namespace SmartInventoryArrange.Core;

public static class StartupPrewarm
{
	public sealed record Result(double QueueMs, double GenerationMs, double LegacyMs, double TotalMs, string Error)
	{
		public double Legacy63Ms { get; init; }

		public long CoreMainNodes { get; init; }

		public long CoreChildNodes { get; init; }

		public long CanonicalMainNodes { get; init; }

		public long CanonicalChildNodes { get; init; }

		public bool CoveredGunAndRectRefill { get; init; }
	}

	internal static Result Run(CancellationToken cancel)
	{
		try
		{
			cancel.ThrowIfCancellationRequested();
			LayoutProblem input = BuiltIn();
			using BlockSegmentArrangeController blockSegmentArrangeController = new BlockSegmentArrangeController();
			Placement[] original = Array.Empty<Placement>();
			CancellationToken cancel2 = cancel;
			blockSegmentArrangeController.Arrange(input, original, "startup-jit", defaultOrientation: true, null, cancel2, cache: false);
			LayoutProblem layoutProblem = CanonicalLegacy.Normalize(input);
			BudgetPlan budget = new BudgetPlan(256L, 512L, 512L, 128L, 256L, 1, 0L, 0L);
			GenerationWork generationWork = new GenerationWork(layoutProblem.Usable.Length);
			GunUnlockBound.Analyze(layoutProblem, generationWork);
			using DefaultBlockSegmentGenerator defaultBlockSegmentGenerator = new DefaultBlockSegmentGenerator(layoutProblem, budget, cancel, generationWork, isolateTemplates: true);
			defaultBlockSegmentGenerator.Search(6, budget.Slab, columns: false, (DefaultBlockSegmentGenerator.Candidate _) => false);
			defaultBlockSegmentGenerator.Retain((DefaultBlockSegmentGenerator.Candidate _) => false);
			defaultBlockSegmentGenerator.Expand();
			defaultBlockSegmentGenerator.Search(6, budget.Columns, columns: true, (DefaultBlockSegmentGenerator.Candidate _) => false);
			NativeStartupPrewarm.Report report = NativeStartupPrewarm.Run(cancel);
			SiaCanon63.Core.NativeStartupPrewarm.Report report2 = SiaCanon63.Core.NativeStartupPrewarm.Run(cancel);
			return new Result(0.0, 0.0, 0.0, 0.0, "")
			{
				CoreMainNodes = report.MainNodes,
				CoreChildNodes = report.ChildNodes,
				CanonicalMainNodes = report2.MainNodes,
				CanonicalChildNodes = report2.ChildNodes,
				CoveredGunAndRectRefill = (report.Gun && report.Rect && report.Word && report2.Gun && report2.Rect && report2.Word)
			};
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			return new Result(0.0, 0.0, 0.0, 0.0, "");
		}
		catch (Exception ex2)
		{
			return new Result(0.0, 0.0, 0.0, 0.0, ex2.GetType().Name + ": " + ex2.Message);
		}
	}

	private static LayoutProblem BuiltIn()
	{
		bool[,] array = new bool[6, 6];
		for (int i = 0; i < 6; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				array[j, i] = true;
			}
		}
		ShapeMask a = new ShapeMask(new Cell[4]
		{
			new Cell(0, 0),
			new Cell(1, 0),
			new Cell(0, 1),
			new Cell(1, 1)
		});
		ShapeMask a2 = new ShapeMask(new Cell[1]
		{
			new Cell(0, 0)
		});
		ShapeMask a3 = new ShapeMask(new Cell[3]
		{
			new Cell(0, 0),
			new Cell(0, 1),
			new Cell(1, 1)
		});
		ShapeMask b = new ShapeMask(new Cell[3]
		{
			new Cell(1, 0),
			new Cell(0, 0),
			new Cell(1, 1)
		});
		return new LayoutProblem
		{
			Width = 6,
			Height = 6,
			Usable = array,
			Items = new LayoutItem[6]
			{
				Item("a", "unit-a", "food", a),
				Item("b", "unit-a", "food", a),
				Item("c", "unit-b", "food", a2),
				Item("d", "unit-b", "food", a2),
				Item("e", "unit-c", "FIREARM", a3, b),
				Item("f", "unit-c", "FIREARM", a3, b)
			}
		};
		static LayoutItem Item(string id, string kind, string cat, ShapeMask shapeMask, ShapeMask? shapeMask2 = null)
		{
			return new LayoutItem
			{
				StableId = id,
				ItemId = kind,
				PrimaryCategory = cat,
				Categories = new string[1] { cat },
				OriginalMask = shapeMask,
				Orientations = ((shapeMask2 != null) ? new Orientation[2]
				{
					new Orientation(0, shapeMask, Rotated: false),
					new Orientation(2, shapeMask2, Rotated: false)
				} : new Orientation[1]
				{
					new Orientation(0, shapeMask, Rotated: false)
				})
			};
		}
	}
}
