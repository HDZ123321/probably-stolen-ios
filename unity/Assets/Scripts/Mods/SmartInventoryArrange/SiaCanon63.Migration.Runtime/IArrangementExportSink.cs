namespace SiaCanon63.Migration.Runtime;

internal interface IArrangementExportSink
{
	void WriteText(string relativePath, string content);
}
