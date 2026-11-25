using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class RealTimeClockView : MonoBehaviour
{
	private const string RootPath = "--Interactable";

	private const string PcName = "PC";

	private const float PixelsPerUnit = 100f;

	private const int SceneW = 960;

	private const int SceneH = 540;

	private const float InFront = -0.01f;

	private static readonly string[] PcParts = new string[2] { "shadow", "connecting wire" };

	public int Index;

	private Texture2D _tex;

	private Sprite _sprite;

	private Color32[] _px = (Color32[])(object)new Color32[8704];

	private long _lastDrawn = -1L;

	private int _lastVersion = -1;

	private float _shakeOffset;

	private SpriteRenderer _clock;

	private GameObject _standIn;

	private GameObject _anchor;

	private float _nextLookup;

	private Transform _pc;

	private static readonly List<RealTimeClockView> Views = new List<RealTimeClockView>();

	public static int LastClock = -1;

	private static int _lastClickFrame = -1;

	private static int _cacheFrame = -1;

	private static DateTime _frameNow;

	private static bool _frameOutside;

	private static bool _outsideUnavailable;

	private void Awake()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		_tex = new Texture2D(136, 64, (TextureFormat)4, false);
		((Texture)_tex).filterMode = (FilterMode)0;
		((Texture)_tex).wrapMode = (TextureWrapMode)1;
		_sprite = Sprite.Create(_tex, new Rect(0f, 0f, 136f, 64f), new Vector2(0f, 1f), 200f);
	}

	private void OnDestroy()
	{
		Detach();
		if ((Object)(object)_sprite != (Object)null)
		{
			Object.Destroy((Object)(object)_sprite);
		}
		if ((Object)(object)_tex != (Object)null)
		{
			Object.Destroy((Object)(object)_tex);
		}
	}

	private void Update()
	{
		if (!ClockSettings.Spots[Index])
		{
			if ((Object)(object)_clock != (Object)null)
			{
				Detach();
			}
			return;
		}
		if (((Object)(object)_clock == (Object)null || (Object)(object)_standIn != (Object)null) && Time.unscaledTime >= _nextLookup)
		{
			_nextLookup = Time.unscaledTime + 1f;
			Attach();
		}
		if ((Object)(object)_clock == (Object)null)
		{
			return;
		}
		FrameCache();
		bool flag = !_frameOutside && ((Object)(object)_anchor == (Object)null || _anchor.activeInHierarchy);
		GameObject val = (((Object)(object)_standIn != (Object)null) ? _standIn : ((Component)_clock).gameObject);
		if (val.activeSelf != flag)
		{
			val.SetActive(flag);
		}
		if (flag)
		{
			ClockAlarm.ClockShownFrame = Time.frameCount;
			if (ClockAlarm.Enabled && MInput.GetMouseButtonDown(0) && ClickedOnClock())
			{
				OnClockClicked(Index);
			}
			DateTime frameNow = _frameNow;
			DateTime? ringAt = ClockAlarm.RingAt[Index];
			int num = (ClockAlarm.Ringing[Index] ? 2 : ((ringAt.HasValue && frameNow.Second % 20 >= 5 && frameNow.Second % 20 < 10) ? 1 : 0));
			int num2 = (ClockSettings.Hour12 ? 1 : 0) | (ClockSettings.SecondsBar ? 2 : 0) | (ClockSettings.DateMode[Index] << 2) | (num << 4);
			long num3 = ((num == 1) ? (ringAt.Value.Hour * 100 + ringAt.Value.Minute) : 0);
			long num4 = (num3 * 1000000 + frameNow.Hour * 10000 + frameNow.Minute * 100 + frameNow.Second) * 64 + num2;
			int version = ClockSpot.All[Index].Version;
			if (num4 != _lastDrawn || version != _lastVersion)
			{
				_lastDrawn = num4;
				_lastVersion = version;
				Redraw(frameNow, num, ringAt);
			}
			Shake();
		}
	}

	private void Shake()
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f;
		if (ClockAlarm.Ringing[Index])
		{
			float num2 = (Time.unscaledTime - ClockAlarm.RingStartedAt[Index]) % 1f;
			if (num2 < 0.35f)
			{
				num = (((int)(num2 / 0.05f) % 2 == 0) ? 1f : (-1f)) / 100f;
			}
		}
		if (num != _shakeOffset)
		{
			Transform transform = ((Component)_clock).transform;
			transform.localPosition += new Vector3(num - _shakeOffset, 0f, 0f);
			_shakeOffset = num;
		}
	}

	private void OnEnable()
	{
		if (!Views.Contains(this))
		{
			Views.Add(this);
		}
	}

	private void OnDisable()
	{
		Views.Remove(this);
	}

	public static int PickClock()
	{
		int num = -1;
		foreach (RealTimeClockView view in Views)
		{
			if (!((Object)(object)view._clock == (Object)null) && ((Component)view._clock).gameObject.activeInHierarchy)
			{
				if (view.ClickedOnClock())
				{
					return view.Index;
				}
				if (num < 0 || view.Index < num)
				{
					num = view.Index;
				}
			}
		}
		if (LastClock >= 0 && LastClock < ClockSettings.Spots.Length && ClockSettings.Spots[LastClock])
		{
			return LastClock;
		}
		return num;
	}

	private bool ClickedOnClock()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		Camera main = Camera.main;
		if ((Object)(object)main == (Object)null)
		{
			return false;
		}
		Vector3 val = main.ScreenToWorldPoint(MInput.mousePosition);
		Vector3 val2 = ((Component)_clock).transform.InverseTransformPoint(val);
		int num = Mathf.FloorToInt(val2.x * 100f * 2f);
		int num2 = Mathf.FloorToInt((0f - val2.y) * 100f * 2f);
		if (num < 0 || num >= 136 || num2 < 0 || num2 >= 64)
		{
			return false;
		}
		if (_px[(63 - num2) * 136 + num].a < 200)
		{
			return false;
		}
		try
		{
			EventSystem current = EventSystem.current;
			if ((Object)(object)current != (Object)null && current.IsPointerOverGameObject())
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		return true;
	}

	private static void OnClockClicked(int index)
	{
		if (Time.frameCount == _lastClickFrame)
		{
			return;
		}
		_lastClickFrame = Time.frameCount;
		if (ClockAlarm.Ringing[index])
		{
			ClockAlarm.Stop(index);
			return;
		}
		try
		{
			if (AlarmWindow.IsOpen)
			{
				return;
			}
			GameOptionUIManager instance = GameOptionUIManager.Instance;
			if (!((Object)(object)instance != (Object)null) || !instance.IsOpen)
			{
				StoreUIManager instance2 = StoreUIManager.Instance;
				if (!((Object)(object)instance2 != (Object)null) || !instance2.IsTyping())
				{
					LastClock = index;
					AlarmWindow.Open(index);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 打開鬧鐘視窗失敗：" + ex.Message));
		}
	}

	private void Detach()
	{
		if ((Object)(object)_clock != (Object)null)
		{
			Object.Destroy((Object)(object)((Component)_clock).gameObject);
		}
		if ((Object)(object)_standIn != (Object)null)
		{
			Object.Destroy((Object)(object)_standIn);
		}
		_clock = null;
		_standIn = null;
		_anchor = null;
		_nextLookup = 0f;
	}

	private static void FrameCache()
	{
		if (_cacheFrame != Time.frameCount)
		{
			_cacheFrame = Time.frameCount;
			_frameNow = DateTime.Now;
			_frameOutside = IsOutside();
		}
	}

	internal static bool IsOutside()
	{
		if (_outsideUnavailable)
		{
			return false;
		}
		try
		{
			return ModHelper.IsOutsideStore();
		}
		catch (Exception)
		{
			_outsideUnavailable = true;
			return false;
		}
	}

	private void Attach()
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		ClockSpot clockSpot = ClockSpot.All[Index];
		if (clockSpot.RefPath == null)
		{
			AttachToTv();
		}
		else
		{
			if ((Object)(object)_clock != (Object)null)
			{
				return;
			}
			GameObject val = GameObject.Find(clockSpot.RefPath);
			if (!((Object)(object)val == (Object)null))
			{
				SpriteRenderer component = val.GetComponent<SpriteRenderer>();
				if (!((Object)(object)component == (Object)null))
				{
					Place(null, ((Renderer)component).sortingLayerID, ((Renderer)component).sortingOrder + clockSpot.OrderOffset);
					SceneManager.MoveGameObjectToScene(((Component)_clock).gameObject, val.scene);
					((Component)_clock).transform.position = ScenePoint(clockSpot, val.transform.position.z + -0.01f);
					_anchor = val;
				}
			}
		}
	}

	private static Vector3 ScenePoint(ClockSpot spot, float z)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		return new Vector3(((float)spot.X - 480f) / 100f, (270f - (float)spot.Y) / 100f, z);
	}

	private void AttachToTv()
	{
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_pc == (Object)null)
		{
			GameObject val = GameObject.Find("--Interactable");
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			_pc = val.transform.Find("PC");
			if ((Object)(object)_pc == (Object)null)
			{
				return;
			}
		}
		Transform pc = _pc;
		GameObject gameObject = ((Component)pc.parent).gameObject;
		SpriteRenderer component = ((Component)pc).GetComponent<SpriteRenderer>();
		if ((Object)(object)component == (Object)null)
		{
			return;
		}
		Transform parent;
		if (((Component)pc).gameObject.activeInHierarchy)
		{
			Detach();
			parent = pc;
		}
		else
		{
			if (!((Object)(object)_clock == (Object)null))
			{
				return;
			}
			_standIn = BuildStandIn(pc, component);
			_anchor = gameObject;
			parent = _standIn.transform;
		}
		Place(parent, ((Renderer)component).sortingLayerID, ((Renderer)component).sortingOrder - 1);
		((Component)_clock).transform.localPosition = ScenePoint(ClockSpot.All[Index], -0.01f);
	}

	private static GameObject BuildStandIn(Transform pc, SpriteRenderer pcRenderer)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected O, but got Unknown
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Expected O, but got Unknown
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("RealTimeClock TV");
		SceneManager.MoveGameObjectToScene(val, ((Component)pc).gameObject.scene);
		val.transform.position = pc.position;
		val.transform.rotation = pc.rotation;
		val.transform.localScale = pc.lossyScale;
		CopySprite(pcRenderer, val);
		string[] pcParts = PcParts;
		foreach (string text in pcParts)
		{
			Transform val2 = pc.Find(text);
			if (!((Object)(object)val2 == (Object)null))
			{
				SpriteRenderer component = ((Component)val2).GetComponent<SpriteRenderer>();
				if (!((Object)(object)component == (Object)null))
				{
					GameObject val3 = new GameObject(text);
					val3.transform.SetParent(val.transform, false);
					val3.transform.localPosition = val2.localPosition;
					val3.transform.localRotation = val2.localRotation;
					val3.transform.localScale = val2.localScale;
					CopySprite(component, val3);
				}
			}
		}
		return val;
	}

	private static void CopySprite(SpriteRenderer from, GameObject to)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		SpriteRenderer val = to.AddComponent<SpriteRenderer>();
		val.sprite = from.sprite;
		((Renderer)val).sharedMaterial = ((Renderer)from).sharedMaterial;
		val.color = from.color;
		val.flipX = from.flipX;
		val.flipY = from.flipY;
		((Renderer)val).sortingLayerID = ((Renderer)from).sortingLayerID;
		((Renderer)val).sortingOrder = ((Renderer)from).sortingOrder;
	}

	private void Place(Transform parent, int sortingLayerID, int sortingOrder)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected O, but got Unknown
		GameObject val = new GameObject("RealTimeClock");
		val.transform.SetParent(parent, false);
		_clock = val.AddComponent<SpriteRenderer>();
		_clock.sprite = _sprite;
		((Renderer)_clock).sortingLayerID = sortingLayerID;
		((Renderer)_clock).sortingOrder = sortingOrder;
		_lastDrawn = -1L;
		_shakeOffset = 0f;
	}

	private void Redraw(DateTime now, int alarmMode, DateTime? ringAt)
	{
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		ClockSpot spot = ClockSpot.All[Index];
		bool showDate = ClockSettings.DateMode[Index] switch
		{
			1 => now.Second % 20 >= 15, 
			2 => true, 
			_ => false, 
		};
		DateTime dateTime = ((alarmMode == 1) ? ringAt.Value : now);
		uint[] array = ClockArt.Render(dateTime.Hour, dateTime.Minute, now.Second, now.Month, now.Day, ClockSettings.Hour12, ClockSettings.SecondsBar, showDate, spot, alarmMode != 0);
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 136; j++)
			{
				uint num = array[i * 136 + j];
				ref Color32 reference = ref _px[(63 - i) * 136 + j];
				reference = new Color32((byte)(num >> 16), (byte)(num >> 8), (byte)num, (byte)(num >> 24));
			}
		}
		_tex.SetPixels32(_px);
		_tex.Apply();
	}
}
