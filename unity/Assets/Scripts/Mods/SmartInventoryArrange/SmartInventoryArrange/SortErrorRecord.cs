using System;
using System.Globalization;
using System.Text;

namespace SmartInventoryArrange;

internal sealed class SortErrorRecord
{
	internal const string SearchToken = "SIA_SORT_ERROR";

	private static readonly string Session = Guid.NewGuid().ToString("N").Substring(0, 8);

	private static long _serial;

	internal readonly string Id = Session + "-" + (++_serial).ToString(CultureInfo.InvariantCulture);

	internal string Stage = "capture";

	private readonly string _mode;

	private readonly string _source;

	private readonly int _index;

	private readonly int _total;

	internal SortErrorRecord(bool preserve = false, int index = 0, int total = 0, string source = "direct")
	{
		_mode = (preserve ? "preserve-containers" : "smart");
		_index = index;
		_total = total;
		_source = source;
	}

	internal void Write(Exception primary, InventoryTransaction? tx = null, Exception? recovery = null, bool warning = false, string category = "failure")
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("SIA_SORT_ERROR").Append(" BEGIN id=").AppendLine(Id);
			stringBuilder.AppendLine("version=3.17.63-mono.1");
			stringBuilder.AppendLine("defaultOrientation=" + SettingsRuntime.DefaultOrientation);
			stringBuilder.Append("category=").Append(category).Append(" stage=")
				.AppendLine(Stage);
			stringBuilder.Append("source=").Append(_source).Append(" mode=")
				.Append(_mode)
				.Append(" batch=")
				.Append(_index)
				.Append('/')
				.AppendLine(_total.ToString(CultureInfo.InvariantCulture));
			if (tx != null)
			{
				stringBuilder.Append("grid=").Append(tx.Width).Append('x')
					.Append(tx.Height)
					.Append(" movable=")
					.Append(tx.MovableCount)
					.Append(" fixed=")
					.AppendLine(tx.FixedCount.ToString(CultureInfo.InvariantCulture));
			}
			stringBuilder.Append("rollback=").AppendLine(tx?.RollbackStatus ?? "not-started");
			stringBuilder.AppendLine("PRIMARY EXCEPTION (complete):").AppendLine(primary.ToString());
			Exception ex = tx?.RollbackException;
			if (ex != null)
			{
				stringBuilder.AppendLine("ROLLBACK EXCEPTION (complete):").AppendLine(ex.ToString());
			}
			if (recovery != null && recovery != ex)
			{
				stringBuilder.AppendLine("RECOVERY EXCEPTION (complete):").AppendLine(recovery.ToString());
			}
			stringBuilder.Append("SIA_SORT_ERROR").Append(" END id=").Append(Id);
			if (warning)
			{
				MonoLog.Warning(stringBuilder.ToString());
			}
			else
			{
				MonoLog.Error(stringBuilder.ToString());
			}
		}
		catch
		{
		}
	}

	internal static void External(string stage, Exception exception, bool warning = false)
	{
		SortErrorRecord sortErrorRecord = new SortErrorRecord(preserve: false, 0, 0, "ui-or-batch");
		sortErrorRecord.Stage = stage;
		sortErrorRecord.Write(exception, null, null, warning, warning ? "recoverable" : "failure");
	}
}
