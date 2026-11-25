using System.Collections;

namespace SmartInventoryArrange.Migration.Runtime;

internal interface IMainThreadJobHost
{
	void Start(IEnumerator job);
}
