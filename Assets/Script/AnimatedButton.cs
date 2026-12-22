using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Animasi tombol UI dengan LeanTween:
/// - Idle   : Pulse / Heartbeat / Wiggle (loop terus saat tidak disentuh)
/// - Hover  : zoom in halus (otomatis dimatikan di HP karena tidak ada hover)
/// - Press  : mengecil saat ditekan
/// - Release: "pop" membal (easeOutBack) saat dilepas
/// Pasang di GameObject Button (atau Image/UI apa pun yang bisa di-raycast).
/// </summary>
[DisallowMultipleComponent]
public class AnimatedButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
	public enum IdleStyle { None, Pulse, Heartbeat, Wiggle }

	[Header("Idle")]
	[SerializeField] private IdleStyle idleStyle = IdleStyle.Pulse;
	[SerializeField] private float idleScaleAmount = 1.06f;
	[SerializeField] private float idleDuration = 0.8f;
	[SerializeField] private float wiggleAngle = 4f;
	[Tooltip("Supaya banyak tombol tidak berdenyut serempak.")]
	[SerializeField] private bool randomizeStartDelay = true;

	[Header("Hover / Press")]
	[SerializeField] private float hoverScale = 1.12f;
	[SerializeField] private float hoverTime = 0.18f;
	[SerializeField] private float pressScale = 0.92f;
	[SerializeField] private float pressTime = 0.08f;
	[SerializeField] private float releaseTime = 0.35f;
	[SerializeField] private bool ignoreHoverOnMobile = true;

	[Header("Audio")]
	[Tooltip("Putar SFX klik tombol melalui QuizAudioManager saat tombol ditekan.")]
	[SerializeField] private bool playClickSfx = true;

	public bool PlayClickSfx => playClickSfx;

	private Vector3 baseScale;
	private Quaternion baseRot;
	private Selectable selectable;
	private bool hovering;
	private bool pressed;

	private bool Interactable => selectable == null || selectable.IsInteractable();

	private void Awake()
	{
		baseScale = transform.localScale;
		baseRot = transform.localRotation;
		selectable = GetComponent<Selectable>();
	}

	private void OnEnable() => ResetAndPlayIdle();

	private void OnDisable()
	{
		LeanTween.cancel(gameObject);
		ResetTransform();
	}

	/// <summary>Dipanggil juga oleh UIPanel setelah animasi stagger selesai.</summary>
	public void ResetAndPlayIdle()
	{
		hovering = false;
		pressed = false;
		LeanTween.cancel(gameObject);
		ResetTransform();
		StartIdle(randomizeStartDelay ? Random.Range(0f, idleDuration) : 0f);
	}

	private void ResetTransform()
	{
		transform.localScale = baseScale;
		transform.localRotation = baseRot;
	}

	// ───────────────────────── Idle ─────────────────────────

	private void StartIdle(float delay)
	{
		switch (idleStyle)
		{
		case IdleStyle.Pulse:
			LeanTween.scale(gameObject, baseScale * idleScaleAmount, idleDuration)
				.setDelay(delay)
				.setEase(LeanTweenType.easeInOutSine)
				.setLoopPingPong()
				.setIgnoreTimeScale(true);
			break;

		case IdleStyle.Heartbeat:
			HeartbeatLoop(delay);
			break;

		case IdleStyle.Wiggle:
			LeanTween.value(gameObject,
				v => transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, v),
				-wiggleAngle, wiggleAngle, idleDuration * 0.5f)
				.setDelay(delay)
				.setEase(LeanTweenType.easeInOutSine)
				.setLoopPingPong()
				.setIgnoreTimeScale(true);
			break;
		}
	}

	// "dug-dug ... jeda ... dug-dug"
	private void HeartbeatLoop(float delay)
	{
		Vector3 up1 = baseScale * idleScaleAmount;
		Vector3 up2 = baseScale * (1f + (idleScaleAmount - 1f) * 0.6f);
		float t = idleDuration * 0.12f;

		ScaleTo(up1, t, LeanTweenType.easeOutQuad).setDelay(delay).setOnComplete(() =>
		{
			ScaleTo(baseScale, t, LeanTweenType.easeInQuad).setOnComplete(() =>
			{
				ScaleTo(up2, t, LeanTweenType.easeOutQuad).setOnComplete(() =>
				{
					ScaleTo(baseScale, t * 1.5f, LeanTweenType.easeInQuad)
						.setOnComplete(() => HeartbeatLoop(idleDuration));
				});
			});
		});
	}

	// ───────────────────── Pointer events ─────────────────────

	public void OnPointerEnter(PointerEventData e)
	{
		if (!Interactable) return;
		if (ignoreHoverOnMobile && Application.isMobilePlatform) return;
		hovering = true;
		if (!pressed) Refresh(false);
	}

	public void OnPointerExit(PointerEventData e)
	{
		if (!hovering) return;
		hovering = false;
		if (!pressed) Refresh(false);
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (!Interactable) return;
		pressed = true;
		Refresh(false);
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (!pressed) return;
		pressed = false;
		Refresh(true); // pop membal
	}

	public void OnPointerClick(PointerEventData e)
	{
		if (!Interactable || !playClickSfx) return;
		QuizAudioManager.Instance?.PlayButtonClick();
	}

	private void Refresh(bool bounce)
	{
		LeanTween.cancel(gameObject);
		transform.localRotation = baseRot;

		if (pressed)
		{
			ScaleTo(baseScale * pressScale, pressTime, LeanTweenType.easeOutQuad);
		}
		else if (hovering)
		{
			ScaleTo(baseScale * hoverScale,
				bounce ? releaseTime : hoverTime,
				bounce ? LeanTweenType.easeOutBack : LeanTweenType.easeOutQuad);
		}
		else
		{
			ScaleTo(baseScale,
				bounce ? releaseTime : hoverTime,
				bounce ? LeanTweenType.easeOutBack : LeanTweenType.easeOutQuad)
				.setOnComplete(() => StartIdle(0f));
		}
	}

	private LTDescr ScaleTo(Vector3 target, float time, LeanTweenType ease)
	{
		return LeanTween.scale(gameObject, target, time)
			.setEase(ease)
			.setIgnoreTimeScale(true);
	}
}