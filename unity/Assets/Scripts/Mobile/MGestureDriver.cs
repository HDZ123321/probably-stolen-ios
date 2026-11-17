using UnityEngine;

/// <summary>
/// Turns iPad touch gestures into the mouse events Unity cannot emulate by itself.
///
/// Unity already maps a single touch onto the mouse cursor and the left button, so
/// that part needs no code. This driver adds the rest of what the PC build expects:
///   - two-finger tap   -> right button press + release (secondary_click)
///   - two-finger drag  -> scroll wheel delta (mouseScrollDelta)
///   - three-finger tap -> Escape (menu_back)
///
/// Everything runs in LateUpdate so every one-frame edge lives exactly one frame:
/// the edges raised during frame N are still readable by gameplay Update() in frame
/// N+1, and the driver clears them before raising new ones.
/// </summary>
[DefaultExecutionOrder(32000)]
public class MGestureDriver : MonoBehaviour
{
	private const float TAP_MAX_DURATION = 0.35f;

	private const float TAP_MAX_MOVEMENT = 40f;

	private const float SCROLL_SCALE = 0.06f;

	private static MGestureDriver instance;

	private bool twoFingerActive;

	private float twoFingerStartTime;

	private Vector2 twoFingerLastCentroid;

	private float twoFingerTotalScroll;

	private bool threeFingerActive;

	private float threeFingerStartTime;

	private bool threeFingerFired;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MGestureDriver");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MGestureDriver>();
	}

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		instance = this;
		MInput.MarkTouchEnabled();
	}

	private void LateUpdate()
	{
		MInput.EndFrame();
		int touchCount = Input.touchCount;
		if (touchCount >= 3)
		{
			HandleThreeFinger();
		}
		else if (touchCount == 2)
		{
			HandleTwoFinger();
		}
		else
		{
			ResetGestures();
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			MInput.ReleaseAllVirtual();
			ResetGestures();
		}
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			MInput.ReleaseAllVirtual();
			ResetGestures();
		}
	}

	private void HandleTwoFinger()
	{
		Vector2 vector = (Input.GetTouch(0).position + Input.GetTouch(1).position) * 0.5f;
		if (!twoFingerActive)
		{
			twoFingerActive = true;
			twoFingerStartTime = Time.unscaledTime;
			twoFingerLastCentroid = vector;
			twoFingerTotalScroll = 0f;
			return;
		}
		Vector2 vector2 = vector - twoFingerLastCentroid;
		twoFingerLastCentroid = vector;
		float num = vector2.y + vector2.x;
		twoFingerTotalScroll += Mathf.Abs(num);
		if (twoFingerTotalScroll > TAP_MAX_MOVEMENT)
		{
			MInput.AddGestureScroll(new Vector2(0f, num * SCROLL_SCALE));
		}
	}

	private void HandleThreeFinger()
	{
		if (twoFingerActive)
		{
			ResetGestures();
		}
		if (!threeFingerActive)
		{
			threeFingerActive = true;
			threeFingerStartTime = Time.unscaledTime;
			threeFingerFired = false;
		}
		if (!threeFingerFired && Time.unscaledTime - threeFingerStartTime <= TAP_MAX_DURATION)
		{
			threeFingerFired = true;
			MInput.TapVirtual(KeyCode.Escape);
		}
	}

	private void ResetGestures()
	{
		if (twoFingerActive)
		{
			bool flag = Time.unscaledTime - twoFingerStartTime <= TAP_MAX_DURATION;
			bool flag2 = twoFingerTotalScroll <= TAP_MAX_MOVEMENT;
			if (flag && flag2)
			{
				MInput.SetRightButton(held: false, down: true, up: true);
			}
			twoFingerActive = false;
			twoFingerTotalScroll = 0f;
		}
		threeFingerActive = false;
		threeFingerFired = false;
	}
}
