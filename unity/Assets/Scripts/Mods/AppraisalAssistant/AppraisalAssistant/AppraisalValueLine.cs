namespace AppraisalAssistant;

internal sealed class AppraisalValueLine
{
	internal readonly string Zh;

	internal readonly string En;

	internal readonly int Amount;

	internal readonly bool IsBase;

	internal readonly string NoteZh;

	internal readonly string NoteEn;

	internal AppraisalValueLine(string zh, string en, int amount, bool isBase = false, string noteZh = null, string noteEn = null)
	{
		Zh = zh;
		En = en;
		Amount = amount;
		IsBase = isBase;
		NoteZh = noteZh;
		NoteEn = noteEn;
	}
}
