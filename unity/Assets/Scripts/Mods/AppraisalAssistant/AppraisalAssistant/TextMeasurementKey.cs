using System;

namespace AppraisalAssistant;

internal readonly record struct TextMeasurementKey(string Text, float Width, IntPtr Font, float FontSize, int FontStyle, int FontWeight, int Alignment, bool RichText, bool RightToLeft, float CharacterSpacing, float WordSpacing, float LineSpacing, float ParagraphSpacing, float MarginX, float MarginY, float MarginZ, float MarginW);
