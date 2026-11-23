using UnityEngine;

/// <summary>
/// 场景层级查找工具。
///
/// 移植层有四个组件都要按路径找同一个节点（<c>CanvasScreenLayer2/_ControlOverLay</c> 及其子节点）：
/// <see cref="MDragActionBar"/> 找按钮模板、<see cref="MHintButton"/> 找同一个模板、
/// <see cref="MSafeArea"/> 找需要躲安全区的 HUD 元素、<see cref="MTouchHintText"/> 找提示面板。
/// 原来每个类里都抄了一份逐字节相同的实现，改一处必漏三处，这里收成唯一实现。
///
/// 为什么不用 <c>GameObject.Find</c>：它只返回激活中的对象，而 <c>_ControlOverLay</c> 平时是
/// 关掉的（提示面板没打开时整个父节点 inactive），Find 会直接返回 null。所以这里走
/// <see cref="Resources.FindObjectsOfTypeAll{T}"/> 拿全量（含未激活），再用
/// <c>transform.parent == null &amp;&amp; scene.IsValid()</c> 把场景根对象筛出来
/// —— 后一个条件是必须的，否则 Resources 里的 prefab 资产也会被当成场景节点。
/// </summary>
public static class MUITree
{
	/// <summary>
	/// 按 <c>A/B/C</c> 形式的路径找节点，未激活的也算。找不到返回 null。
	/// </summary>
	public static Transform FindByPath(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}

		string[] segments = path.Split('/');
		GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
		for (int i = 0; i < all.Length; i++)
		{
			GameObject candidate = all[i];
			if (candidate == null || candidate.name != segments[0])
			{
				continue;
			}
			// 场景根对象：没有父节点，且属于一个有效场景（排除 Resources 里的 prefab 资产）
			if (candidate.transform.parent != null || !candidate.scene.IsValid())
			{
				continue;
			}

			Transform found = candidate.transform;
			for (int s = 1; s < segments.Length && found != null; s++)
			{
				found = found.Find(segments[s]);
			}
			if (found != null)
			{
				return found;
			}
		}
		return null;
	}
}
