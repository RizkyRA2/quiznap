using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang di tiap tombol opsi (A/B/C/D). Mengurus teks, warna highlight, dan animasinya.
/// Kalau tombol juga memakai AnimatedButton, set Idle Style = None.
/// AnimatedButton otomatis dimatikan saat jawaban ditampilkan dan dinyalakan lagi di soal berikutnya.
/// </summary>
[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public class QuizOptionView : MonoBehaviour
{
	public enum State { Normal, Correct, Wrong, Dimmed }

	[SerializeField] private TMP_Text label;
	[Tooltip("Image yang diwarnai. Kosong = Image di objek ini.")]
	[SerializeField] private Image background;

	[Header("Warna")]
	[SerializeField] private Color correctColor = new Color(0.20f, 0.72f, 0.38f);
	[SerializeField] private Color wrongColor = new Color(0.90f, 0.27f, 0.27f);
	[SerializeField, Range(0f, 1f)] private float dimmedAlpha = 0.45f;
	[SerializeField] private float colorTime = 0.25f;

	private Button button;
	private CanvasGroup group;
	private AnimatedButton animated;
	private Color normalColor = Color.white;
	private Vector3 baseScale = Vector3.one;
	private Action<int> callback;
	private int index;
	private bool initialized;

	private void Awake() => Init();

	private void OnDisable() => LeanTween.cancel(gameObject);

	private void Init()
	{
		if (initialized) return;
		initialized = true;

		button = GetComponent<Button>();
		group = GetComponent<CanvasGroup>();
		animated = GetComponent<AnimatedButton>();

		if (background == null) background = GetComponent<Image>();
		if (background != null) normalColor = background.color;
		if (label == null) label = GetComponentInChildren<TMP_Text>(true);

		baseScale = transform.localScale;
	}

	// ───────────────────────── Dipanggil QuizManager ─────────────────────────

	public void Bind(int optionIndex, Action<int> onClicked)
	{
		Init();
		index = optionIndex;
		callback = onClicked;
		button.onClick.RemoveListener(HandleClick);
		button.onClick.AddListener(HandleClick);
	}

	public void SetContent(string text)
	{
		Init();
		QuizText.Set(label, text);
	}

	public void SetState(State state)
	{
		Init();

		// AnimatedButton hanya aktif saat Normal agar tidak berebut scale dengan highlight.
		if (animated != null) animated.enabled = state == State.Normal;

		LeanTween.cancel(gameObject);
		transform.localRotation = Quaternion.identity;
		transform.localScale = baseScale;

		switch (state)
		{
		case State.Normal:
			if (background != null) background.color = normalColor;
			group.alpha = 1f;
			break;

		case State.Correct:
			group.alpha = 1f;
			TweenColor(correctColor);
			PopAndGlow();
			break;

		case State.Wrong:
			group.alpha = 1f;
			TweenColor(wrongColor);
			Shake();
			break;

		case State.Dimmed:
			if (background != null) background.color = normalColor;
			LeanTween.alphaCanvas(group, dimmedAlpha, colorTime)
				.setEase(LeanTweenType.easeOutQuad)
				.setIgnoreTimeScale(true);
			break;
		}
	}

	/// <summary>Animasi pop-in saat soal baru muncul.</summary>
	public void PlayIntro(float delay)
	{
		Init();
		transform.localScale = Vector3.zero;
		LeanTween.scale(gameObject, baseScale, 0.35f)
			.setDelay(delay)
			.setEase(LeanTweenType.easeOutBack)
			.setIgnoreTimeScale(true);
	}

	// ───────────────────────── Animasi ─────────────────────────

	private void HandleClick() => callback?.Invoke(index);

	private void TweenColor(Color target)
	{
		if (background == null) return;

		LeanTween.value(gameObject, c => background.color = c, background.color, target, colorTime)
			.setEase(LeanTweenType.easeOutQuad)
			.setIgnoreTimeScale(true);
	}

	// membesar → kembali membal → berdenyut pelan selama soal belum diganti
	private void PopAndGlow()
	{
		LeanTween.scale(gameObject, baseScale * 1.1f, 0.18f)
			.setEase(LeanTweenType.easeOutQuad)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				LeanTween.scale(gameObject, baseScale, 0.3f)
					.setEase(LeanTweenType.easeOutBack)
					.setIgnoreTimeScale(true)
					.setOnComplete(() =>
					{
						LeanTween.scale(gameObject, baseScale * 1.04f, 0.5f)
							.setEase(LeanTweenType.easeInOutSine)
							.setLoopPingPong()
							.setIgnoreTimeScale(true);
					});
			});
	}

	// goyang lewat rotasi (aman dipakai di dalam Layout Group)
	private void Shake()
	{
		LeanTween.value(gameObject,
			t => transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 8f) * (1f - t) * 6f),
			0f, 1f, 0.45f)
			.setIgnoreTimeScale(true)
			.setOnComplete(() => transform.localRotation = Quaternion.identity);
	}
}