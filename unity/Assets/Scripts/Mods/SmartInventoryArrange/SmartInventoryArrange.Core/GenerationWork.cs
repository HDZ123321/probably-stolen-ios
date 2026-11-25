using System;
using System.Linq;
using System.Runtime.CompilerServices;

namespace SmartInventoryArrange.Core;

public sealed class GenerationWork
{
	internal sealed class Exhaustion : Exception
	{
	}

	internal sealed class SliceYield : Exception
	{
	}

	public sealed record Phase(string Stage, long ChargedNs, int Operations, double Ms, long RawNs);

	public sealed record Trace(long AllowanceNs, long ChargedNs, string ExhaustedAt, long DeniedNs, Phase[] Phases);

	internal const long AllowanceNs = 350000000L;

	private readonly int[] _scale;

	private readonly int[] _activation;

	private long _sliceEnd = 350000000L;

	private readonly long[] _charged = new long[12];

	private readonly long[] _raw = new long[12];

	private readonly int[] _operations = new int[12];

	internal long Used { get; private set; }

	internal string ExhaustedAt { get; private set; } = "";

	internal long Denied { get; private set; }

	internal bool Exhausted => ExhaustedAt.Length != 0;

	internal long Remaining => 350000000 - Used;

	internal long SliceRemaining => _sliceEnd - Used;

	internal GenerationWork(int physicalCells)
	{
		bool flag = physicalCells > 512;
		_scale = (flag ? WorkTariff.Wide : WorkTariff.Narrow);
		_activation = WorkTariff.Activation;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal void Debit(WorkStage stage, long ns)
	{
		Spend(stage, (int)stage, ns, ns * _scale[(int)stage] / 100);
	}

	internal void DebitCalibrated(WorkStage stage, long ns, long rawNs)
	{
		Spend(stage, (int)stage, rawNs, ns);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void Spend(WorkStage stage, int i, long raw, long ns)
	{
		if (_operations[i] == 0)
		{
			ns += _activation[i];
		}
		if (ns > _sliceEnd - Used)
		{
			if (_sliceEnd < 350000000)
			{
				throw new SliceYield();
			}
			Deny(stage, ns);
		}
		Used += ns;
		_charged[i] += ns;
		_raw[i] += raw;
		_operations[i]++;
	}

	private void Deny(WorkStage stage, long ns)
	{
		ExhaustedAt = stage.ToString();
		Denied = ns;
		throw new Exhaustion();
	}

	internal long SetSlice(long allowance)
	{
		long sliceEnd = _sliceEnd;
		_sliceEnd = Math.Min(_sliceEnd, Used + allowance);
		return sliceEnd;
	}

	internal void RestoreSlice(long previous)
	{
		_sliceEnd = previous;
	}

	internal long RawFor(WorkStage stage)
	{
		return _raw[(int)stage];
	}

	internal Trace GetTrace()
	{
		return new Trace(350000000L, Used, ExhaustedAt, Denied, Enumerable.Range(0, _charged.Length).Select(delegate(int i)
		{
			WorkStage workStage = (WorkStage)i;
			return new Phase(workStage.ToString(), _charged[i], _operations[i], 0.0, _raw[i]);
		}).ToArray());
	}
}
