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
///     single-finger hold 0.7s on an item or an empty slot
///                      -> right button press + release (secondary_click)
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
/// While <see cref="MDragActionBar.Visible"/> the two-finger flip and the two-finger
/// rotation are switched off: those gestures exist to reach the same four actions the
/// drag bar offers as buttons, and a finger resting on a button must not also be read as
/// a two-finger tap (one tap would then flip twice). The bar is the primary path; the
/// gestures stay as a fallback only when the bar is not on screen.
///
/// Everything runs in LateUpdate so every one-frame edge lives exactly one frame:
/// the edges raised during frame N are still readable by gameplay Update() in frame
/// N+1, and the driver clears them before raising new ones.
///
/// A single-finger double tap used to toggle the tutorial hint overlay here. That is
/// gone: the same double tap is also how the game opens a trash can or a display case,
/// so every such double tap flipped the hint panel as a side effect. The overlay now has
/// a permanent button instead (see MHintButton), and a single finger is left entirely to
/// the engine's own touch-to-mouse mapping.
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

	/// <summary>
	/// How long a single finger must rest without moving before it counts as a right
	/// click. Longer than <see cref="TAP_MAX_DURATION"/> because the same finger is also
	/// how the game drags an item, and the drag threshold is crossed by a much smaller
	/// movement than <see cref="LONG_PRESS_MAX_MOVEMENT"/>: a hold that fires too early
	/// would steal the start of a slow drag.
	/// </summary>
	private const float LONG_PRESS_DURATION = 0.7f;

	/// <summary>
	/// How far a single finger may drift and still count as a long press. Kept below
	/// <c>ItemMouseDragHandler.dragThreshold</c> (serialized as 10 screen pixels): once
	/// that threshold is crossed the item is already being dragged and a right click
	/// would land in the middle of the drag.
	/// </summary>
	private const float LONG_PRESS_MAX_MOVEMENT = 8f;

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

	private bool singleFingerActive;

	private float singleFingerStartTime;

	private Vector2 singleFingerStartPos;

	/// <summary>Set once the long press has fired or been ruled out, so one touch resolves once.</summary>
	private bool singlePressResolved;

	/// <summary>
	/// Set at touch-down when the finger landed on a UGUI button. The hint toggle and the
	/// drag action bar are buttons: holding one of those is the player pressing it, and a
	/// right click on top of that would open a context menu behind the button.
	/// </summary>
	private bool singlePressBlocked;

	/// <summary>True while the long press has the left button muted, see <see cref="HandleSingleFinger"/>.</summary>
	private bool mouseMuted;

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
			ReleaseMute();
			MInput.ReleaseAllVirtual();
			ResetGestures();
		}
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			ReleaseMute();
			MInput.ReleaseAllVirtual();
			ResetGestures();
		}
	}

	/// <summary>
	/// Gives the left button back after a long press muted it. Called when the finger lifts
	/// and when the app loses focus: without the focus path a long press followed by a
	/// switch away from the game would leave the left button dead for the rest of the session.
	/// </summary>
	private void ReleaseMute()
	{
		if (mouseMuted)
		{
			mouseMuted = false;
			MInput.SetMouseSuppressed(value: false);
		}
	}

	/// <summary>
	/// Turns a single finger resting in place into a right click.
	///
	/// The same finger is also how the game drags an item, so this only fires while
	/// nothing is being dragged and the finger has stayed inside
	/// <see cref="LONG_PRESS_MAX_MOVEMENT"/> — well under the drag threshold, so a drag
	/// always wins the race. Once it fires, the left button is muted until the finger
	/// lifts: without that the same touch would also be read as a left click on release,
	/// and the context menu would be replaced by "open this item" in the same gesture.
	/// </summary>
	private void HandleSingleFinger()
	{
		int touchCount = Input.touchCount;
		if (touchCount != 1)
		{
			if (touchCount == 0)
			{
				singleFingerActive = false;
				singlePressResolved = false;
				singlePressBlocked = false;
				// 抬起这一帧的 Update 已经跑过了（本类是 32000 号，Update 之后），
				// 所以现在恢复左键不会把同一次触摸的抬起漏成一次点击。
				ReleaseMute();
			}
			else
			{
				// A second finger arrived: this touch is no longer a long press.
				singleFingerActive = false;
				singlePressResolved = true;
			}
			return;
		}
		Touch touch = Input.GetTouch(0);
		if (touch.phase == TouchPhase.Began)
		{
			singleFingerActive = true;
			singlePressResolved = false;
			singleFingerStartTime = Time.unscaledTime;
			singleFingerStartPos = touch.position;
			// 手指落在按钮上就是在按按钮，不能再顺手开一个右键菜单出来。
			singlePressBlocked = MDragActionBar.HitTest(touch.position) || MHintButton.HitTest(touch.position);
			return;
		}
		if (!singleFingerActive || singlePressResolved)
		{
			return;
		}
		if (ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem)
		{
			singlePressResolved = true;
			return;
		}
		Vector2 vector = touch.position - singleFingerStartPos;
		if (vector.sqrMagnitude > LONG_PRESS_MAX_MOVEMENT * LONG_PRESS_MAX_MOVEMENT)
		{
			singlePressResolved = true;
			return;
		}
		if (singlePressBlocked || touch.phase == TouchPhase.Canceled)
		{
			singlePressResolved = true;
			return;
		}
		if (Time.unscaledTime - singleFingerStartTime < LONG_PRESS_DURATION)
		{
			return;
		}
		singlePressResolved = true;
		MInput.SetRightButton(held: false, down: true, up: true);
		MInput.SetMouseSuppressed(value: true);
		mouseMuted = true;
	}

	private void HandleTwoFinger()
	{
		// 长按刚开过右键菜单、左键还压着的时候，第二根手指是去点菜单的。
		// 这里整段让开，否则一次点击会再开一个菜单出来。
		if (mouseMuted)
		{
			return;
		}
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
			// 操作条在屏幕上时，那第二根手指可能正按在「左转/右转」按钮上，不能同时算旋转。
			if (!MDragActionBar.Visible)
			{
				HandleDragRotate(vector2.x);
			}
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
			// mouseMuted 说明这一轮是长按开的菜单，抬起不能再补一次右键。
			if (flag && flag2 && !mouseMuted)
			{
				if (ItemHeld)
				{
					// 操作条在屏幕上时让出：一次点击不该既按到按钮又翻一次物品。
					if (!MDragActionBar.Visible)
					{
						MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.FLIP_ITEM));
					}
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
