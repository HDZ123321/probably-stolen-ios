using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DialogueHandler : EmptyActionHandler
{
	public static DialogueHandler current;

	[SerializeField]
	public KeyCode key;

	public override List<KeyCode> keyListeners => new KeyCode[2] { key, key2 }.ToList();

	public KeyCode key2 => KeyBindHelper.Get("advance_dialogue");

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private void Awake()
	{
		current = this;
	}

	protected override void OnEventPress(ISet<KeyCode> keysPressed)
	{
		Advance();
	}

	/// <summary>
	/// 推进当前突袭对话。键盘（advance_dialogue 热键）与触摸（MDialogueTapAdvance）共用这一份逻辑。
	/// </summary>
	public void Advance()
	{
		RaidScene raidScene = GameMaster.current.raidScene;
		Dialogue dialogue = raidScene?.currentDialogue;
		if (dialogue == null)
		{
			return;
		}
		if (raidScene.IsCompletedDialogueAnimation() && !dialogue.HasChoices())
		{
			dialogue.ExecuteEndAction();
			if (dialogue.nextDialogue != null && !dialogue.nextDialogue.isDummyChoiceDialogue)
			{
				GameMaster.current.raidScene.UpdateDialogue(dialogue.nextDialogue);
				dialogue.nextDialogue.startAction?.Invoke();
			}
			else
			{
				GameMaster.current.raidManager.EnterRoom(GameMaster.current.raidManager.currentRoom);
			}
		}
		else if (!raidScene.dialogueNew)
		{
			raidScene.CompleteDialogueAnimation();
		}
	}

	/// <summary>
	/// 当前是否可以靠点按推进（有对话、且没有选项待选）。
	/// </summary>
	public static bool CanAdvanceByTap()
	{
		DialogueHandler handler = current;
		if (handler == null || !handler.enabled)
		{
			return false;
		}
		GameMaster master = GameMaster.current;
		RaidScene raidScene = master?.raidScene;
		Dialogue dialogue = raidScene?.currentDialogue;
		return dialogue != null && !dialogue.HasChoices();
	}

	protected override void OnEventRelease(ISet<KeyCode> keysPressed)
	{
	}
}
