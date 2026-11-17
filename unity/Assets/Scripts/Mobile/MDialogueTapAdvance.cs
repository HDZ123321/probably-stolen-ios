using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 让突袭（Raid）场景的对话窗口可以点按推进。
///
/// PC 版只靠 <see cref="DialogueHandler"/> 监听 advance_dialogue 热键（默认空格）推进对话，
/// 触摸版没有键盘，所以在对话窗口的 GameObject 上挂这个组件，点一下就调
/// <see cref="DialogueHandler.Advance"/>。
///
/// 挂载点：<c>RaidScene</c> 构造 <c>dialogueWindow</c> 之后，见 RaidScene.cs 的
/// <c>dialogueWindow.Attach(dialogueElement)</c> 后面那一行。
///
/// 与窗口自身的拖拽/滚动不冲突：TreeNodeRender 实现了 IBeginDragHandler，拖动手势不会
/// 触发 IPointerClickHandler。
/// </summary>
public class MDialogueTapAdvance : MonoBehaviour, IPointerClickHandler
{
	public static MDialogueTapAdvance Attach(GameObject target)
	{
		if (target == null)
		{
			return null;
		}
		MDialogueTapAdvance component = target.GetComponent<MDialogueTapAdvance>();
		if (component == null)
		{
			component = target.AddComponent<MDialogueTapAdvance>();
		}
		return component;
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (eventData.button != PointerEventData.InputButton.Left)
		{
			return;
		}
		if (!DialogueHandler.CanAdvanceByTap())
		{
			return;
		}
		DialogueHandler.current.Advance();
	}
}
