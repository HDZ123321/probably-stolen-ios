using UnityEngine;

/// <summary>
/// Turns iPad touch gestures into the mouse and keyboard events Unity cannot
/// emulate by itself.
///
/// Unity already maps a single touch onto the mouse cursor and the left button, so
/// dragging an item around needs no code. This driver adds the rest of what the PC
/// build expects:
///
///   idle
///     single-finger double tap -> control_hints (toggles the tutorial hint overlay)
///     two-finger tap   -> right button press + release (secondary_click)
///     two-finger drag  -> scroll wheel delta (mouseScrollDelta)
///     three-finger tap -> Escape (menu_back)
///
///   while an item is being dragged (left button held)
///     two-finger tap        -> flip_item
///     three-finger tap      -> reset_orientation
///     two-finger hold 0.6s  -> quick_move_inventory (touch stand-in for Ctrl + click)
///     two-finger drag left  -> rotate_ccw, one step per ROTATE_STEP pixels
///     two-finger drag right -> rotate_cw,  one step per ROTATE_STEP pixels
///     two-finger drag up/down -> scroll wheel delta (drag count)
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

	/// <summary>Horizontal two-finger travel per rotation step while dragging.</summary>
	private const float ROTATE_STEP = 55f;

	/// <summary>
	/// How long two fingers must rest on a dragged item before the touch quick-move
	/// fires. Deliberately longer than <see cref="TAP_MAX_DURATION"/>: a two-finger tap
	/// already means flip, and a two-finger drag means rotate, so the hold has to be
	/// unambiguous to avoid stealing either of them.
	/// </summary>
	private const float QUICK_HOLD_DURATION = 0.6f;

	private static MGestureDriver instance;

	private bool twoFingerActive;

	private float twoFingerStartTime;

	private Vector2 twoFingerLastCentroid;

	private float twoFingerTotalScroll;

	private float rotateAccumulator;

	/// <summary>Set once the drag hold has fired, so one hold moves the item only once.</summary>
	private bool quickHoldFired;

	private bool threeFingerActive;

	private float threeFingerStartTime;

	private bool threeFingerFired;

	/// <summary>Set once a single-finger double tap has fired, so the pair is not counted twice.</summary>
	private bool singleTapHandled;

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
			HandleSingleFinger();
			ResetGestures();
		}
	}

	/// <summary>
	/// A single-finger double tap toggles the tutorial hint overlay.
	///
	/// The PC build only exposes that overlay on the <c>control_hints</c> hotkey (O by default),
	/// and once the player closed it there was no way back in on a touch device. Unity reports the
	/// first touch as the mouse cursor plus the left button, and it already runs its own tap
	/// detection (movement and interval thresholds included), so <c>tapCount</c> on the primary
	/// touch is exactly what a double click means here. Injecting the bound key keeps
	/// <c>StoreUIManager.ToggleControlHintOverlay</c> as the single source of truth.
	/// </summary>
	private void HandleSingleFinger()
	{
		if (Input.touchCount != 1)
		{
			if (Input.touchCount == 0)
			{
				singleTapHandled = false;
			}
			return;
		}
		Touch touch = Input.GetTouch(0);
		if (touch.phase != TouchPhase.Began)
		{
			return;
		}
		if (singleTapHandled || touch.tapCount < 2)
		{
			return;
		}
		singleTapHandled = true;
		MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.CONTROL_HINTS));
	}

	/// <summary>
	/// True while the player is holding an item: Unity reports the first touch as the
	/// left mouse button, so this also covers the touch case.
	/// </summary>
	private static bool ItemHeld
	{
		get
		{
			return MInput.GetMouseButton(0);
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
			rotateAccumulator = 0f;
			quickHoldFired = false;
			return;
		}
		Vector2 vector2 = vector - twoFingerLastCentroid;
		twoFingerLastCentroid = vector;
		float num = vector2.y + vector2.x;
		twoFingerTotalScroll += Mathf.Abs(num);
		if (twoFingerTotalScroll <= TAP_MAX_MOVEMENT)
		{
			// Still within tap tolerance: this may be a tap (flip) or, if it lasts,
			// the quick-move hold. Both are decided from the same stationary window.
			if (ItemHeld && !quickHoldFired && Time.unscaledTime - twoFingerStartTime >= QUICK_HOLD_DURATION)
			{
				quickHoldFired = true;
				MQuickTransfer.Transfer(MQuickTransfer.Mode.Inventory);
			}
			return;
		}
		if (ItemHeld)
		{
			HandleDragRotate(vector2.x);
			MInput.AddGestureScroll(new Vector2(0f, vector2.y * SCROLL_SCALE));
			return;
		}
		MInput.AddGestureScroll(new Vector2(0f, num * SCROLL_SCALE));
	}

	/// <summary>
	/// While an item is held, horizontal two-finger travel rotates it one quarter turn
	/// per <see cref="ROTATE_STEP"/> pixels.  Rotating on a scroll delta instead would
	/// also change the drag count, which is what the player does not want mid-rotation.
	/// </summary>
	private void HandleDragRotate(float horizontalDelta)
	{
		rotateAccumulator += horizontalDelta;
		while (rotateAccumulator >= ROTATE_STEP)
		{
			rotateAccumulator -= ROTATE_STEP;
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.ROTATE_CW));
		}
		while (rotateAccumulator <= -ROTATE_STEP)
		{
			rotateAccumulator += ROTATE_STEP;
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.ROTATE_CCW));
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
			MInput.TapVirtual(ItemHeld ? KeyBindHelper.Get(KeyBindHelper.RESET_ORIENTATION) : KeyCode.Escape);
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
				if (ItemHeld)
				{
					MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.FLIP_ITEM));
				}
				else
				{
					MInput.SetRightButton(held: false, down: true, up: true);
				}
			}
			twoFingerActive = false;
			twoFingerTotalScroll = 0f;
			rotateAccumulator = 0f;
			quickHoldFired = false;
		}
		threeFingerActive = false;
		threeFingerFired = false;
	}
}
