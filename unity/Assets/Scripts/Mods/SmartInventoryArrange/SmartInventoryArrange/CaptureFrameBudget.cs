using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SmartInventoryArrange;

internal sealed class CaptureFrameBudget
{
	private readonly Stopwatch _slice = new Stopwatch();

	private double _budgetMs;

	private int _deferred;

	private readonly double _baseline;

	private readonly double[]? _recent;

	private int _count;

	private double _feedbackBudget = 4.0;

	internal double BudgetMs => _budgetMs;

	internal CaptureFrameBudget()
	{
	}

	internal CaptureFrameBudget(double baseline)
	{
		_baseline = baseline;
		_recent = new double[9];
	}

	internal bool BeginFrame(double previousFrameMs, bool dragging, bool scrolling)
	{
		if (_recent != null)
		{
			if (dragging)
			{
				return false;
			}
			if (CaptureFrameClock.Valid(previousFrameMs))
			{
				_recent[_count++] = previousFrameMs;
				if (_count == _recent.Length)
				{
					if (_baseline > 0.0 && CaptureFrameClock.Median(_recent, _count) > 1.2 * _baseline)
					{
						_feedbackBudget = Math.Max(1.0, _feedbackBudget / 2.0);
					}
					_count = 0;
				}
			}
			_budgetMs = _feedbackBudget;
			_slice.Restart();
			return true;
		}
		if (dragging || ((scrolling || previousFrameMs >= 25.0) && _deferred++ < 3))
		{
			return false;
		}
		_deferred = 0;
		_budgetMs = ((scrolling || previousFrameMs >= 20.0) ? 1 : ((previousFrameMs >= 15.0) ? 2 : 3));
		_slice.Restart();
		return true;
	}

	internal bool RunSlice(IEnumerator<int> steps)
	{
		bool flag;
		do
		{
			flag = !steps.MoveNext();
		}
		while (!flag && steps.Current != 1 && CanContinue());
		return flag;
	}

	internal bool CanContinue()
	{
		return _slice.Elapsed.TotalMilliseconds < _budgetMs;
	}

	internal void EndFrame()
	{
		_slice.Stop();
	}
}
