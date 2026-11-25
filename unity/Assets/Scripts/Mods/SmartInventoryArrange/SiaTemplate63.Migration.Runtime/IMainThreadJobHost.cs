using System.Collections;

namespace SiaTemplate63.Migration.Runtime;

internal interface IMainThreadJobHost
{
	void Start(IEnumerator job);
}
