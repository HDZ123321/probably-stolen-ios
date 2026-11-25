using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SmartInventoryArrange.Migration.Compatibility;

namespace SmartInventoryArrange.Core;

internal static class InsertGeometryKey
{
	internal static string Of(LayoutProblem problem, IReadOnlyList<Placement> before)
	{
		StringBuilder text = new StringBuilder(512 + problem.Items.Count * 100);
		N(problem.Width);
		N(problem.Height);
		bool[,] usable = problem.Usable;
		foreach (bool flag in usable)
		{
			text.Append(flag ? '1' : '0');
		}
		N(problem.CategoryOrder.Count);
		foreach (KeyValuePair<string, int> item in problem.CategoryOrder.OrderBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> p) => p.Key, StringComparer.Ordinal))
		{
			S(item.Key);
			N(item.Value);
		}
		N(problem.Fixed.Count);
		foreach (Placement item2 in problem.Fixed)
		{
			P(item2);
		}
		N(before.Count);
		foreach (Placement item3 in before)
		{
			P(item3);
		}
		N(problem.Items.Count);
		foreach (LayoutItem item4 in problem.Items)
		{
			I(item4);
		}
		return FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(Encoding.UTF8.GetBytes(text.ToString())));
		void I(LayoutItem item)
		{
			S(item.StableId);
			S(item.ItemId);
			S(item.PrimaryCategory);
			N(item.VisualPriority);
			N(item.OriginalX);
			N(item.OriginalY);
			N(item.OriginalOrientation);
			S(item.OriginalMask?.Signature ?? "");
			N(item.Categories.Count);
			foreach (string category in item.Categories)
			{
				S(category);
			}
			N(item.Orientations.Count);
			foreach (Orientation orientation in item.Orientations)
			{
				N(orientation.GameOrientation);
				S(orientation.Mask.Signature);
				N(orientation.Rotated ? 1 : 0);
			}
		}
		void N(long value)
		{
			text.Append(value.ToString(CultureInfo.InvariantCulture)).Append(':');
		}
		void P(Placement q)
		{
			S(q.StableId);
			N(q.X);
			N(q.Y);
			N(q.GameOrientation);
			S(q.Mask.Signature);
			S(q.Category);
			N(q.Rotated ? 1 : 0);
		}
		void S(string value)
		{
			N(value.Length);
			text.Append(value);
		}
	}
}
