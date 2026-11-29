using System;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SmartInsertStatusGui
{
	private static long _serial;

	private static long _watermark;

	private static bool _selectedInsert;

	private static GUIStyle? _label;

	private static GUIStyle? _closeLabel;

	private static bool _drawErrorLogged;

	internal static Rect LastBounds { get; private set; }

	internal static long NewOrder()
	{
		return ++_serial;
	}

	internal static string SelectText(double now)
	{
		if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
		{
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if (gui == null || !gui.Model.IsOpen)
			{
				string text = InputRecovery.Hint(now);
				if (text.Length != 0)
				{
					return text;
				}
				SmartInsertFeedback.Attempt attempt = SmartInsertFeedback.Current ?? SmartInsertFeedback.Completed;
				bool flag = SettingsRuntime.ShowSmartInsertStatus && attempt != null && SmartInsertFeedback.Visible(attempt);
				bool num = SettingsRuntime.ShowArrangeNotifications || ArrangeFeedback.ExplicitUndoNotice || ArrangeFeedback.ExplicitPlacementNotice;
				long num2 = (flag ? attempt.DisplayOrder : 0);
				long num3 = (num ? ArrangeFeedback.DisplayOrder : 0);
				bool flag2 = flag && SmartInsertFeedback.Current != null;
				bool flag3 = num && ArrangeFeedback.Running;
				bool flag4 = ((flag2 != flag3) ? flag2 : (num2 > num3));
				long num4 = (flag4 ? num2 : num3);
				(string, long)? tuple = SmartInsertFeedback.FacilityFailureText(now);
				if (tuple.HasValue)
				{
					(string, long) valueOrDefault = tuple.GetValueOrDefault();
					if (valueOrDefault.Item2 >= Math.Max(_watermark, num4))
					{
						_watermark = valueOrDefault.Item2;
						_selectedInsert = false;
						return valueOrDefault.Item1;
					}
				}
				if (num4 == 0L || num4 < _watermark)
				{
					return "";
				}
				_watermark = num4;
				_selectedInsert = flag4;
				string text2 = (flag4 ? SmartInsertFeedback.StatusText(now) : ArrangeFeedback.OverlayText(now));
				if (text2.Length == 0)
				{
					return "";
				}
				if (flag4 && attempt != null && attempt.NamedRoutingResult)
				{
					if (!GameLanguage.Russian)
					{
						return GameLanguage.Text("选页 · ", "Storage tabs · ") + text2;
					}
					return "Выбор вкладки · " + text2;
				}
				return GameLanguage.Text(flag4 ? "腾位 · " : "排列 · ", flag4 ? "Make room · " : "Arrange · ") + text2;
			}
		}
		return "";
	}

	internal static void Draw()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_0423: Unknown result type (might be due to invalid IL or missing references)
		//IL_042a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Invalid comparison between Unknown and I4
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Expected O, but got Unknown
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Expected O, but got Unknown
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Expected O, but got Unknown
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		LastBounds = default(Rect);
		Event current = Event.current;
		if (current == null || (int)current.type != 7)
		{
			return;
		}
		double now = SmartInsertFeedback.Now;
		string text = SelectText(now);
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		if (text.Length > 0)
		{
			OrientationIntro.Preempt();
			SettingsIntro.Preempt();
			ReleaseNotice.Preempt();
		}
		else
		{
			text = SettingsIntro.TryGetText(now);
			flag2 = text.Length > 0;
			if (!flag2)
			{
				text = OrientationIntro.TryGetText(now);
			}
			if (text.Length > 0)
			{
				ReleaseNotice.Preempt();
			}
			else
			{
				text = ReleaseNotice.TryGetText(now);
				flag3 = text.Length > 0;
			}
			flag = text.Length > 0;
		}
		if (text.Length == 0)
		{
			return;
		}
		bool enabled = GUI.enabled;
		Matrix4x4 matrix = GUI.matrix;
		int depth = GUI.depth;
		Color color = GUI.color;
		Color contentColor = GUI.contentColor;
		try
		{
			if (_label == null)
			{
				_label = new GUIStyle(GUI.skin.label)
				{
					wordWrap = true,
					fontSize = 16,
					alignment = (TextAnchor)3
				};
				SmartGuiFont.Apply(_label);
			}
			float num = Math.Max(1, Math.Min(570, Screen.width - 20));
			float num2 = Math.Max(1f, num - 24f);
			float num3 = (flag ? IntroNoticeVisual.Measure(text, num, Screen.height - 20, flag2, flag3) : Math.Max(1f, Math.Min(Math.Max(44f, _label.CalcHeight(new GUIContent(text), num2) + 16f), Screen.height - 20)));
			Rect val = default(Rect);
			val = new Rect(((float)Screen.width - num) / 2f, Math.Min(24f, Math.Max(0f, (float)Screen.height - num3)), num, num3);
			GUI.enabled = true;
			GUI.matrix = Matrix4x4.identity;
			GUI.depth = -20000;
			GUI.contentColor = Color.white;
			GUI.color = new Color(0.3f, 0.4f, 0.45f, 1f);
			GUI.DrawTexture(val, (Texture)(object)Texture2D.whiteTexture);
			GUI.color = new Color(0.09f, 0.11f, 0.13f, 1f);
			GUI.DrawTexture(new Rect(val.x + 1f, val.y + 1f, val.width - 2f, val.height - 2f), (Texture)(object)Texture2D.whiteTexture);
			GUI.color = Color.white;
			_label.normal.textColor = new Color(0.9f, 0.94f, 0.96f, 1f);
			LastBounds = val;
			if (flag)
			{
				IntroNoticeVisual.Draw(val, flag3 ? ReleaseNotice.RemainingFraction : (flag2 ? SettingsIntro.RemainingFraction : OrientationIntro.RemainingFraction));
				if (_closeLabel == null)
				{
					_closeLabel = new GUIStyle(GUI.skin.label)
					{
						fontSize = 16,
						alignment = (TextAnchor)4
					};
					SmartGuiFont.Apply(_closeLabel);
				}
				_closeLabel.normal.textColor = new Color(0.9f, 0.94f, 0.96f, 1f);
				Rect val2 = default(Rect);
				val2 = new Rect(val.x + val.width - 28f, val.y + 4f, 22f, 22f);
				GUI.Label(val2, "×", _closeLabel);
				if (flag3)
				{
					ReleaseNotice.Painted(val2);
				}
				else if (flag2)
				{
					SettingsIntro.Painted(val2);
				}
				else
				{
					OrientationIntro.Painted(val2);
				}
			}
			else
			{
				GUI.Label(new Rect(val.x + 12f, val.y + 4f, num2, val.height - 8f), text, _label);
				if (_selectedInsert)
				{
					SmartInsertFeedback.Painted(now);
				}
			}
		}
		catch (Exception ex)
		{
			if (flag3)
			{
				ReleaseNotice.Preempt();
			}
			else if (flag2)
			{
				SettingsIntro.Preempt();
			}
			else if (flag)
			{
				OrientationIntro.Preempt();
			}
			if (!_drawErrorLogged)
			{
				_drawErrorLogged = true;
				MonoLog.Warning("Automatic insertion status: " + ex.GetType().Name);
			}
		}
		finally
		{
			GUI.enabled = enabled;
			GUI.matrix = matrix;
			GUI.depth = depth;
			GUI.color = color;
			GUI.contentColor = contentColor;
		}
	}

	internal static void Reset()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		_label = (_closeLabel = null);
		IntroNoticeVisual.Reset();
		LastBounds = default(Rect);
		_drawErrorLogged = false;
		_watermark = 0L;
	}
}
