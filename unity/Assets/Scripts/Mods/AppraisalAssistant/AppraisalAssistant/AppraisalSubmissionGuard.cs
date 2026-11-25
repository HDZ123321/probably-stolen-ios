using System.Runtime.CompilerServices;

namespace AppraisalAssistant;

internal sealed class AppraisalSubmissionGuard
{
	private ConditionalWeakTable<GameItem, object> submitted = new ConditionalWeakTable<GameItem, object>();

	internal bool Busy { get; private set; }

	internal bool IsBlocked(GameItem item)
	{
		object value;
		if (!Busy && item != null)
		{
			return submitted.TryGetValue(item, out value);
		}
		return true;
	}

	internal bool TryBegin(GameItem item)
	{
		if (IsBlocked(item))
		{
			return false;
		}
		submitted.Add(item, new object());
		Busy = true;
		return true;
	}

	internal void Complete()
	{
		Busy = false;
	}

	internal void Reset()
	{
		submitted = new ConditionalWeakTable<GameItem, object>();
		Busy = false;
	}
}
