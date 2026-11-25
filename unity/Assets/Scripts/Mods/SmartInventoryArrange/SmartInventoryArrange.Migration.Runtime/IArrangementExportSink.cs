namespace SmartInventoryArrange.Migration.Runtime;

internal interface IArrangementExportSink
{
	void WriteText(string relativePath, string content);
}
