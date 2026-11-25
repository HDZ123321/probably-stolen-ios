using System.Collections;

namespace SiaCanon63.Migration.Runtime;

internal interface IMainThreadJobHost
{
	void Start(IEnumerator job);
}
