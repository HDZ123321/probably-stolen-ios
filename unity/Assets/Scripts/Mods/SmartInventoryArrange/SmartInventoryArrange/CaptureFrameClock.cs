using System;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class CaptureFrameClock
{
	private static readonly double[] Idle = new double[21];

	private static readonly double[] Scratch = new double[21];

	private static int _frame = int.MinValue;

	private static int _lastIdle = int.MinValue;

	private static int _count;

	private static int _next;

	private static double _last;

	internal static bool Valid(double value)
	{
		if (value > 0.0 && !double.IsNaN(value))
		{
			return !double.IsInfinity(value);
		}
		return false;
	}

	internal static double Delta()
	{
		int frameCount = Time.frameCount;
		if (_frame != frameCount)
		{
			_frame = frameCount;
			_last = (double)Time.unscaledDeltaTime * 1000.0;
		}
		return _last;
	}

	internal static void SampleIdle()
	{
		if (SmartArrangeMod.Busy || PostInsertArrange.Active || ArrangeUndo.Running || ArrangeUndo.NativeSorting || !Application.isFocused)
		{
			return;
		}
		double num = Delta();
		if (_lastIdle != _frame && Valid(num))
		{
			_lastIdle = _frame;
			Idle[_next] = num;
			_next = (_next + 1) % Idle.Length;
			if (_count < Idle.Length)
			{
				_count++;
			}
		}
	}

	internal static double Baseline()
	{
		Array.Copy(Idle, Scratch, _count);
		return Median(Scratch, _count);
	}

	internal static double Median(double[] buffer, int count)
	{
		if (count == 0)
		{
			return 0.0;
		}
		Array.Sort(buffer, 0, count);
		return (buffer[(count - 1) / 2] + buffer[count / 2]) / 2.0;
	}

	internal static void Reset()
	{
		_lastIdle = (_frame = int.MinValue);
		_count = (_next = 0);
		_last = 0.0;
	}
}
