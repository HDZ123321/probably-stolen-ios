using System;
using System.Collections.Generic;

namespace AppraisalAssistant;

internal sealed class WindowBodyPlan
{
	internal readonly List<WindowBodyNode> Nodes = new List<WindowBodyNode>();

	private readonly Stack<int> _heightGroups = new Stack<int>();

	private int _group = -1;

	private string NextId => "psi_body_" + Nodes.Count;

	internal void BeginColumn(float spacing)
	{
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Column,
			Spacing = spacing
		});
		_heightGroups.Push(_group);
		_group = -1;
	}

	internal void BeginRow(float spacing, bool equalHeights = false)
	{
		int count = Nodes.Count;
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Row,
			Spacing = spacing
		});
		_heightGroups.Push(_group);
		_group = (equalHeights ? count : (-1));
	}

	internal void End()
	{
		if (_heightGroups.Count == 0)
		{
			throw new InvalidOperationException("Unbalanced window layout");
		}
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.End
		});
		_group = _heightGroups.Pop();
	}

	internal void AddText(string text, float width, bool rightAligned = false)
	{
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Text,
			Id = NextId,
			Text = text,
			Width = width,
			RightAligned = rightAligned,
			EqualHeightGroup = _group
		});
	}

	internal void AddSpacer(float width)
	{
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Spacer,
			Id = NextId,
			Text = " ",
			Width = width
		});
	}

	internal void AddPair(string label, string amount, float width)
	{
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Pair,
			Id = NextId,
			Text = label,
			RightText = amount,
			Width = width
		});
	}

	internal void AddButton(string text, Action click, string id, float width, float minimumWidth, bool interactable = true, string tooltip = null)
	{
		Nodes.Add(new WindowBodyNode
		{
			Kind = WindowBodyKind.Button,
			Id = id,
			Text = text,
			Width = width,
			MinimumWidth = minimumWidth,
			Click = click,
			Interactable = interactable,
			Tooltip = tooltip,
			EqualHeightGroup = _group
		});
	}

	internal void Validate()
	{
		if (_heightGroups.Count != 0)
		{
			throw new InvalidOperationException("Unclosed window layout");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (WindowBodyNode node in Nodes)
		{
			if (node.Id != null && (!hashSet.Add(node.Id) || (node.Kind == WindowBodyKind.Pair && (!hashSet.Add(node.Id + "_left") || !hashSet.Add(node.Id + "_right")))))
			{
				throw new InvalidOperationException("Duplicate window control id");
			}
		}
	}

	internal bool SameStructure(WindowBodyPlan other)
	{
		if (other == null || Nodes.Count != other.Nodes.Count)
		{
			return false;
		}
		for (int i = 0; i < Nodes.Count; i++)
		{
			WindowBodyNode windowBodyNode = Nodes[i];
			WindowBodyNode windowBodyNode2 = other.Nodes[i];
			if (windowBodyNode.Kind != windowBodyNode2.Kind || windowBodyNode.Id != windowBodyNode2.Id || windowBodyNode.Spacing != windowBodyNode2.Spacing || windowBodyNode.EqualHeightGroup != windowBodyNode2.EqualHeightGroup)
			{
				return false;
			}
		}
		return true;
	}
}
