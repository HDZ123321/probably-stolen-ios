using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Febucci.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace AppraisalAssistant;

internal sealed class AugObserver
{
	private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

	private static readonly FieldInfo IdleOwner = typeof(StoreClientMono).GetField("idleDecisionClient", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo IdleAnimatorField = typeof(StoreClientMono).GetField("idleAnimator", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo IdleSuppressed = typeof(StoreClientMono).GetField("idleSuppressed", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo IdleShake = typeof(StoreClientMono).GetField("idleShakeHorizontal", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo AnimatorPlaying = typeof(IdleAnimator).GetField("playing", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo CachedTextAnimator = typeof(TypewriterCore).GetField("_textAnimator", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly string[] PoolNames = new string[34]
	{
		"augLowerMaleEntries", "augLowerFemaleEntries", "lowerMaleEntries", "lowerFemaleEntries", "augUpperMaleEntries", "augUpperFemaleEntries", "upperMaleEntries", "upperFemaleEntries", "augBmMaleEntries", "augBmFemaleEntries",
		"bmMaleEntries", "bmFemaleEntries", "secMaleEntries", "secFemaleEntries", "secCorpoMaleEntries", "secCorpoFemaleEntries", "secOffMaleEntries", "secOffFemaleEntries", "medMaleEntries", "medFemaleEntries",
		"engMaleEntries", "engFemaleEntries", "revMaleEntries", "revFemaleEntries", "chefMaleEntries", "chefFemaleEntries", "farmerMaleEntries", "farmerFemaleEntries", "mercMaleEntries", "mercFemaleEntries",
		"sciMaleEntries", "sciFemaleEntries", "scavMaleEntries", "scavFemaleEntries"
	};

	private static readonly string[] PoolStyles = new string[34]
	{
		"lower", "lower", "lower", "lower", "upper", "upper", "upper", "upper", "bm", "bm",
		"bm", "bm", "security", "security", "security", "security", "security", "security", "medical", "medical",
		"engineer", "engineer", "revolution", "revolution", "chef", "chef", "farmer", "farmer", "merc", "merc",
		"science", "science", "scav", "scav"
	};

	private static readonly FieldInfo[] Pools = MakePools();

	private StoreClientInstance target;

	private StoreClient blueprint;

	private TypewriterCore writer;

	private UnityEvent showed;

	private UnityAction completed;

	private Action<Exception> report;

	private bool dialogueFailed;

	private Dictionary<string, string> identityNames;

	private string identityLocale;

	private readonly List<AugReason> dialogue = new List<AugReason>();

	internal AugReadings CurrentReadings { get; private set; }

	internal List<AugReason> CurrentReasons { get; private set; }

	private static FieldInfo[] MakePools()
	{
		FieldInfo[] array = new FieldInfo[PoolNames.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = typeof(SpriteDict).GetField(PoolNames[i], BindingFlags.Instance | BindingFlags.NonPublic);
		}
		return array;
	}

	internal string Read(StoreClientInstance current, string locale, Action<Exception> reportFailure)
	{
		report = reportFailure;
		try
		{
			if (target != current || (current != null && blueprint != current.GetClientBlueprint()))
			{
				Reset();
				report = reportFailure;
				target = current;
				blueprint = ((current != null) ? current.GetClientBlueprint() : null);
			}
			if (current == null || blueprint == null)
			{
				return ResultText.Pick(locale, "等待顾客到达柜台。", "Waiting for the client to reach the counter.");
			}
			AugReadings augReadings = ReadFeatures(blueprint);
			BindWriter();
			ObserveCompletedDialogue();
			augReadings.DialogueFailed = dialogueFailed;
			List<AugReason> list = AugExplainer.Explain(augReadings, dialogue);
			CurrentReadings = augReadings;
			CurrentReasons = list;
			StringBuilder stringBuilder = new StringBuilder(ResultText.Pick(locale, "检测依据：", "Detection evidence:"));
			foreach (AugReason item in list)
			{
				stringBuilder.Append("\n<color=#E4A7A0>").Append(Localization.Pick(locale, item.Zh, item.En)).Append("</color>");
			}
			if (list.Count == 0)
			{
				stringBuilder.Append("\n").Append(ResultText.Pick(locale, "暂未发现可核实的明显异常；身份依据为游戏内部判定。", "No obvious clue verified so far; identity is confirmed by the game's internal verdict."));
			}
			if (augReadings.Motion == AugMotion.Disabled)
			{
				stringBuilder.Append("\n<color=#BDB6B0>").Append(ResultText.Pick(locale, "顾客待机动画已关闭，动作特征暂无法观察。", "Client idle animation is disabled; movement clues cannot be observed.")).Append("</color>");
			}
			if (augReadings.MotionFailed || augReadings.PortraitFailed || augReadings.IdentityFailed || augReadings.DialogueFailed)
			{
				stringBuilder.Append("\n").Append(ResultText.Pick(locale, "部分外观或动作数据暂无法核验。", "Some appearance or movement data could not be verified."));
			}
			return stringBuilder.ToString();
		}
		catch (Exception obj)
		{
			reportFailure?.Invoke(obj);
			return ResultText.Pick(locale, "线索读取暂不可用；身份结论不受影响。", "Clues are unavailable; the identity verdict is unchanged.");
		}
	}

	private bool IsCurrent(StoreClient client, out StoreClientMono mono)
	{
		mono = StoreClientMono.Instance;
		if (!PlayerStore.HasInstance || target == null || client == null || (Object)(object)mono == (Object)null)
		{
			return false;
		}
		PlayerStore instance = PlayerStore.Instance;
		if (instance.isClientArrived && instance.currentClientInstance == target && target.GetClientBlueprint() == client && IdleOwner?.GetValue(mono) == client)
		{
			return !mono.IsMoving();
		}
		return false;
	}

	private AugReadings ReadFeatures(StoreClient client)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		AugReadings augReadings = new AugReadings();
		if (!IsCurrent(client, out var mono))
		{
			return augReadings;
		}
		try
		{
			object? obj = IdleAnimatorField?.GetValue(mono);
			IdleAnimator val = (IdleAnimator)((obj is IdleAnimator) ? obj : null);
			if ((Object)(object)val == (Object)null || IdleSuppressed == null || IdleShake == null || AnimatorPlaying == null)
			{
				throw new InvalidOperationException("Idle observation unavailable");
			}
			Vector3 axis = val.axis;
			bool horizontal = Math.Abs(axis.x) > 0.9f && Math.Abs(axis.y) < 0.01f && Math.Abs(axis.z) < 0.01f && val.amplitude > 0f && val.frequency > 0f;
			augReadings.Motion = AugExplainer.ResolveMotion(bound: true, moving: false, IdleAnimator.GloballyEnabled, ((Behaviour)val).isActiveAndEnabled, (bool)AnimatorPlaying.GetValue(val), (bool)IdleSuppressed.GetValue(mono), (bool)IdleShake.GetValue(mono), horizontal);
		}
		catch (Exception obj2)
		{
			augReadings.MotionFailed = true;
			report?.Invoke(obj2);
		}
		try
		{
			augReadings.Portrait = AugPortraitRead.Unknown;
			SpriteRenderer image = mono.image;
			Sprite val2 = (((Object)(object)image != (Object)null && ((Renderer)image).enabled && ((Component)image).gameObject.activeInHierarchy) ? image.sprite : null);
			SpriteDict instance = SpriteDict.Instance;
			if ((Object)(object)val2 != (Object)null && (Object)(object)instance != (Object)null && instance.spriteDictionary != null && client.spriteName != null && instance.spriteDictionary.TryGetValue(client.spriteName, out var value) && (Object)(object)value == (Object)(object)val2)
			{
				for (int i = 0; i < Pools.Length; i++)
				{
					if (!(Pools[i]?.GetValue(instance) is List<SpriteEntry> { Count: <=2048 } list))
					{
						continue;
					}
					foreach (SpriteEntry item in list)
					{
						if (item != null && !(item.key != client.spriteName) && !((Object)(object)item.sprite != (Object)(object)val2))
						{
							augReadings.Portrait = AugPortraitRead.Known;
							augReadings.PortraitKey = client.spriteName;
							augReadings.OutfitStyle = PoolStyles[i];
							break;
						}
					}
					if (augReadings.Portrait == AugPortraitRead.Known)
					{
						break;
					}
				}
				if (augReadings.Portrait == AugPortraitRead.Unknown || augReadings.OutfitStyle == "scav")
				{
					string text = AugExplainer.SpecialOutfitStyle(client.spriteName);
					if (text != null)
					{
						augReadings.Portrait = AugPortraitRead.Known;
						augReadings.PortraitKey = client.spriteName;
						augReadings.OutfitStyle = text;
					}
				}
			}
		}
		catch (Exception obj3)
		{
			augReadings.PortraitFailed = true;
			report?.Invoke(obj3);
		}
		try
		{
			augReadings.DisplayName = client.displayName;
			string currentLocaleCode = LocHelper.GetCurrentLocaleCode();
			if (identityNames == null || identityLocale != currentLocaleCode)
			{
				Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
				foreach (KeyValuePair<string, string> identityStyle in AugExplainer.IdentityStyles)
				{
					string text2 = AugExplainer.Plain(LocHelper.GetLocalizedClientName(identityStyle.Key));
					if (text2.Length != 0 && !(text2 == identityStyle.Key))
					{
						dictionary[text2] = (dictionary.TryGetValue(text2, out var value2) ? (value2 + "|" + identityStyle.Value) : identityStyle.Value);
					}
				}
				identityNames = dictionary;
				identityLocale = currentLocaleCode;
			}
			identityNames.TryGetValue(AugExplainer.Plain(augReadings.DisplayName), out augReadings.IdentityStyle);
		}
		catch (Exception obj4)
		{
			augReadings.IdentityFailed = true;
			report?.Invoke(obj4);
		}
		return augReadings;
	}

	private void BindWriter()
	{
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected O, but got Unknown
		DialogUIManager instance = DialogUIManager.Instance;
		TypewriterCore val = (TypewriterCore)(object)(((Object)(object)instance != (Object)null && (Object)(object)instance.clientBubble != (Object)null) ? instance.clientBubble.typewriter : null);
		if ((Object)(object)val != (Object)null && (Object)(object)writer == (Object)(object)val && showed != null)
		{
			return;
		}
		UnbindWriter();
		if (!((Object)(object)val == (Object)null))
		{
			writer = val;
			showed = val.onTextShowed;
			UnityEvent source = showed;
			completed = (UnityAction)delegate
			{
				ObserveCompletedDialogue(source);
			};
			UnityEvent obj = showed;
			if (obj != null)
			{
				obj.AddListener(completed);
			}
		}
	}

	private bool OwnsLine(Dialogue current)
	{
		Dialogue[] obj = new Dialogue[9] { blueprint.mainDialogue, blueprint.acceptDealDialogue, blueprint.allDoneDialogue, blueprint.repeatDialogue, blueprint.placedWrongItemWhenSellingToDialogue, blueprint.placeRightItemWhenSellingToDialogue, blueprint.interogationDialogue, blueprint.glasseDialogue, blueprint.customOnArrestDialogue };
		HashSet<Dialogue> hashSet = new HashSet<Dialogue>();
		Dialogue[] array = (Dialogue[])(object)obj;
		for (int i = 0; i < array.Length; i++)
		{
			Dialogue val = array[i];
			while (val != null && hashSet.Count < 128 && hashSet.Add(val))
			{
				if (val == current)
				{
					return true;
				}
				val = val.nextDialogue;
			}
		}
		return false;
	}

	private void ObserveCompletedDialogue(UnityEvent completedEvent = null)
	{
		dialogueFailed = false;
		try
		{
			if (!IsCurrent(blueprint, out var _))
			{
				return;
			}
			DialogUIManager instance = DialogUIManager.Instance;
			if ((Object)(object)instance == (Object)null || instance.isSecMonologuePlaying || (Object)(object)instance.clientBubble == (Object)null || (Object)(object)instance.clientNameTMP == (Object)null)
			{
				return;
			}
			TextBubble clientBubble = instance.clientBubble;
			if (!((Component)clientBubble).gameObject.activeInHierarchy || (Object)(object)clientBubble.textfield == (Object)null || (Object)(object)writer == (Object)null || (Object)(object)clientBubble.typewriter != (Object)(object)writer || writer.isHidingText)
			{
				return;
			}
			Dialogue currentDialog = instance.currentDialog;
			if (currentDialog == null || currentDialog.title == "PLAYER" || currentDialog.title == "SEC" || !OwnsLine(currentDialog))
			{
				return;
			}
			object? obj = CachedTextAnimator?.GetValue(writer);
			TAnimCore val = (TAnimCore)((obj is TAnimCore) ? obj : null);
			if ((Object)(object)val == (Object)null || !AugExplainer.DialogueCompleted(val.allLettersShown, completedEvent, writer.onTextShowed) || AugExplainer.Plain(((TMP_Text)instance.clientNameTMP).text) != AugExplainer.Plain(blueprint.displayName))
			{
				return;
			}
			string text = AugExplainer.Plain(val.textWithoutAnyTag);
			if (text.Length != 0 && !(text != AugExplainer.Plain(((TMP_Text)clientBubble.textfield).text)) && !(text != AugExplainer.Plain(currentDialog.plainText)))
			{
				string text2 = Localization.Normalize(LocHelper.GetCurrentLocaleCode());
				if (text2 != "en" && text2 != "zh" && !AugDialogueLocalization.IsAvailable(text2))
				{
					dialogueFailed = true;
				}
				else
				{
					AugExplainer.RememberDialogue(dialogue, text, text2);
				}
			}
		}
		catch (Exception obj2)
		{
			dialogueFailed = true;
			report?.Invoke(obj2);
		}
	}

	private void UnbindWriter()
	{
		try
		{
			if (showed != null && completed != null)
			{
				showed.RemoveListener(completed);
			}
		}
		catch (Exception obj)
		{
			report?.Invoke(obj);
		}
		showed = null;
		writer = null;
	}

	internal void Reset()
	{
		UnbindWriter();
		target = null;
		blueprint = null;
		dialogue.Clear();
		dialogueFailed = false;
		identityNames = null;
		identityLocale = null;
		report = null;
		CurrentReadings = null;
		CurrentReasons = null;
		AugDialogueLocalization.Reset();
	}
}
