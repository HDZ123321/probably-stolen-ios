using System;

namespace AppraisalAssistant;

internal sealed class WindowBodyNode
{
	internal WindowBodyKind Kind;

	internal string Id;

	internal string Text;

	internal string RightText;

	internal string Tooltip;

	internal float Width;

	internal float Spacing;

	internal float MinimumWidth;

	internal bool RightAligned;

	internal bool Interactable = true;

	internal int EqualHeightGroup = -1;

	internal Action Click;
}
