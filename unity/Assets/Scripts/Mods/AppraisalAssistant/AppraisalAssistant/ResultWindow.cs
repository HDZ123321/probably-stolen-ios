using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalAssistant;

internal sealed class ResultWindow
{
	private readonly string id;

	private readonly Vector2 initialPosition;

	private float width;

	private readonly float height;

	private CustomUIWindow window;

	private object target;

	private bool dismissed;

	private bool expanded;

	private Vector2? position;

	private float retryAfter;

	private ModEntry owner;

	private WindowChrome chrome;

	private DemoWindowPlans plans;

	private readonly DemoContentRenderer renderer = new DemoContentRenderer();

	private ConfigEntry<float> posX;

	private ConfigEntry<float> posY;

	internal ResultWindow(string suffix, Vector2 location, float width, float height)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		id = "kale.appraisal_assistant." + suffix;
		initialPosition = location;
		this.width = width;
		this.height = height;
	}

	internal void Initialize(ModEntry entry, WindowChrome style)
	{
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		owner = entry;
		chrome = style;
		plans = new DemoWindowPlans(owner);
		posX = (owner.Config.Get(id + ".x") as ConfigEntry<float>) ?? owner.Config.Define(id + ".x", -100000f, "Window positions", (Func<string>)(() => id + " X"), (float?)null, (float?)null, (Func<string>)null, false);
		posY = (owner.Config.Get(id + ".y") as ConfigEntry<float>) ?? owner.Config.Define(id + ".y", -100000f, "Window positions", (Func<string>)(() => id + " Y"), (float?)null, (float?)null, (Func<string>)null, false);
		if (posX.Value > -99999f && posY.Value > -99999f && !float.IsNaN(posX.Value) && !float.IsInfinity(posX.Value) && !float.IsNaN(posY.Value) && !float.IsInfinity(posY.Value))
		{
			position = new Vector2(posX.Value, posY.Value);
		}
	}

	internal void Update(object currentTarget, bool visible, string title, string text, Func<float, bool, Action, WindowBodyPlan> makeBody = null)
	{
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		if (target != currentTarget)
		{
			target = currentTarget;
			dismissed = false;
			Close();
			retryAfter = 0f;
		}
		if (!visible || currentTarget == null)
		{
			Close();
		}
		else
		{
			if (dismissed || Time.unscaledTime < retryAfter)
			{
				return;
			}
			if (window == null || !window.IsAlive || window.IsVisible)
			{
				Vector3? val = ((window != null && window.IsAlive) ? new Vector3?(TopLeft(window.Rect)) : ((Vector3?)null));
				bool flag = window == null || !window.IsAlive;
				if (flag)
				{
					CustomUIBuilder val2 = CustomUIManager.Window(id, title, "overlay");
					window = val2.Handle;
					val2.SetSize(width, height).SetPosition((Vector2)(position ?? initialPosition)).SetDraggable(true)
						.SetCloseOnEscape(false)
						.OnClose((Action)delegate
						{
							SavePosition();
							dismissed = true;
						})
						.Show();
					chrome.Attach(window);
					Debug.Log((object)("[Appraisal Assistant] Opened " + id));
				}
				window.SetTitle(title);
				Rect val3 = WindowChrome.ScreenBounds(window.Rect);
				float num = Math.Max(1f, (val3.width - 16f) / chrome.RequestedScale);
				float num2 = Math.Min(width, num);
				for (int num3 = 0; num3 < 2; num3++)
				{
					float arg = DemoContentRenderer.BodyWidth(window, num2);
					CustomUIWindow boundWindow = window;
					WindowBodyPlan plan = ((makeBody != null) ? makeBody(arg, expanded, delegate
					{
						if (window == boundWindow)
						{
							expanded = !expanded;
						}
					}) : plans.Simple(arg, text));
					renderer.Update(window, plan, owner.Locale);
					window.SetSize(num2, height);
					chrome.FitTitle(window);
					CustomUIBuilder.RebuildLayout(window.Rect);
					float num4 = Mathf.Ceil(LayoutUtility.GetPreferredHeight(window.Rect));
					if (num4 <= 0f || float.IsNaN(num4) || float.IsInfinity(num4))
					{
						throw new InvalidOperationException("Inspector window height is invalid: " + id);
					}
					if (num3 == 0 && num4 > (val3.height - 16f) / chrome.RequestedScale && num2 < num - 1f)
					{
						num2 = num;
						continue;
					}
					window.SetSize(num2, num4);
					CustomUIBuilder.RebuildLayout(window.Rect);
					chrome.ResizeAll();
					if (val.HasValue)
					{
						RectTransform rect = window.Rect;
						((Transform)rect).position = ((Transform)rect).position + (val.Value - TopLeft(window.Rect));
					}
					chrome.Clamp(window);
					if (flag)
					{
						LogGeometry();
					}
					return;
				}
				throw new InvalidOperationException("Inspector layout did not finish");
			}
			dismissed = true;
			Close();
		}
	}

	private void LogGeometry()
	{
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		Canvas componentInParent = ((Component)window.Rect).GetComponentInParent<Canvas>();
		string[] obj = new string[14]
		{
			"[Appraisal Assistant] UI geometry ",
			id,
			" screen=",
			Screen.width.ToString(),
			"x",
			Screen.height.ToString(),
			" canvasScale=",
			(((Object)(object)componentInParent != (Object)null) ? componentInParent.scaleFactor : 0f).ToString(),
			" window=",
			null,
			null,
			null,
			null,
			null
		};
		Rect rect = window.Rect.rect;
		obj[9] = ((object)rect.size/*cast due to constrained. prefix*/).ToString();
		obj[10] = " localScale=";
		obj[11] = ((object)((Transform)window.Rect).localScale/*cast due to constrained. prefix*/).ToString();
		obj[12] = " titleFont=";
		obj[13] = (((Object)(object)window.frame != (Object)null && (Object)(object)window.frame.titleText != (Object)null) ? ((TMP_Text)window.frame.titleText).fontSize : 0f).ToString();
		Debug.Log((object)string.Concat(obj));
	}

	private static Vector3 TopLeft(RectTransform rect)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		Rect rect2 = rect.rect;
		float xMin = rect2.xMin;
		rect2 = rect.rect;
		return ((Transform)rect).TransformPoint(new Vector3(xMin, rect2.yMax, 0f));
	}

	internal void SetWidth(float value)
	{
		if (Mathf.Abs(width - value) > 0.1f)
		{
			Close();
			width = value;
		}
	}

	internal void SavePosition()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		if (window != null && !((Object)(object)window.Rect == (Object)null))
		{
			position = window.Rect.anchoredPosition;
			if (posX != null && (Mathf.Abs(posX.Value - position.Value.x) > 0.5f || Mathf.Abs(posY.Value - position.Value.y) > 0.5f))
			{
				posX.Set(position.Value.x);
				posY.Set(position.Value.y);
			}
		}
	}

	internal void Close()
	{
		CustomUIWindow val = window;
		if (val != null)
		{
			val.onClose = null;
			try
			{
				SavePosition();
				if (val.IsAlive)
				{
					val.Close();
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[Appraisal Assistant] Window cleanup: " + ex.Message));
			}
		}
		window = null;
		renderer.Reset();
	}

	internal void Reset(bool resetExpansion = true)
	{
		Close();
		target = null;
		dismissed = false;
		retryAfter = 0f;
		if (resetExpansion)
		{
			expanded = false;
		}
	}

	internal void Backoff()
	{
		Close();
		retryAfter = Time.unscaledTime + 2f;
	}
}
