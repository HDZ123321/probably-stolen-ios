using System;

namespace SmartInventoryArrange;

[Flags]
internal enum InputModifier
{
	None = 0,
	LeftCtrl = 1,
	RightCtrl = 2,
	LeftAlt = 4,
	RightAlt = 8,
	LeftShift = 0x10,
	RightShift = 0x20,
	LeftWin = 0x40,
	RightWin = 0x80,
	Ctrl = 3,
	Alt = 0xC,
	Shift = 0x30,
	Win = 0xC0
}
