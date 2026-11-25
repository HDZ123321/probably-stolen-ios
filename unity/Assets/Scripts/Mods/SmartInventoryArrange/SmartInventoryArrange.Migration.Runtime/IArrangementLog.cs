namespace SmartInventoryArrange.Migration.Runtime;

internal interface IArrangementLog
{
	void Message(string text);

	void Warning(string text);

	void Error(string text);
}
