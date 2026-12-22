using System;
using UnityEngine;

/// <summary>
/// Panel UI dengan transisi muncul/hilang memakai LeanTween.
///
/// Struktur yang disarankan:
///   SettingsPanel        (UIPanel + CanvasGroup, full-screen, nonaktif di scene)
///     ├─ Dim             (Image hitam alpha ~0.6, full-screen  → ikut fade)
///     └─ Window          (RectTransform jendela setting       → ini yang slide/zoom, isi ke field "content")
///
/// Panel harus NONAKTIF di Hierarchy; Show() akan mengaktifkannya.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIPanel : MonoBehaviour
{
	public enum TransitionType
	{
		Fade,
		ScalePop,
		SlideFromLeft,
		SlideFromRight,
		SlideFromBottom,
		SlideFromTop,
		ZoomRotate
	}

	[Header("Target")]
	[Tooltip("Jendela yang dianimasikan. Kosongkan untuk menganimasikan panel itu sendiri.")]
	[SerializeField] private RectTransform content;

	[Header("Transition")]
	[SerializeField] private TransitionType transition = TransitionType.SlideFromBottom;
	[SerializeField] private float showDuration = 0.45f;
	[SerializeField] private float hideDuration = 0.28f;
	[SerializeField] private LeanTweenType showEase = LeanTweenType.easeOutBack;
	[SerializeField] private LeanTweenType hideEase = LeanTweenType.easeInBack;
	[Tooltip("Durasi fade untuk background/dim saat show (tipe Fade memakai showDuration).")]
	[SerializeField] private float fadeDuration = 0.25f;

	[Header("Stagger (opsional)")]
	[Tooltip("Item (tombol, slider, dll) yang muncul satu per satu setelah jendela terbuka.")]
	[SerializeField] private Transform[] staggerItems;
	[SerializeField] private float staggerDelay = 0.07f;
	[SerializeField] private float staggerItemDuration = 0.3f;

	[Header("Back")]
	[SerializeField] private bool closeOnBack = true;

	[Header("Audio")]
	[SerializeField] private bool playOpenSfx = true;

	public bool IsOpen { get; private set; }
	public bool CloseOnBack => closeOnBack;

	private CanvasGroup cg;
	private RectTransform canvasRect;
	private bool initialized;

	private Vector2 restPos;
	private Vector3 restScale;
	private Quaternion restRot;

	private Vector2 hiddenPos;
	private Vector3 hiddenScale;
	private float hiddenRotZ;

	private Vector3[] itemScales;
	private float currentK = 1f; // 0 = posisi normal, 1 = posisi tersembunyi

	// ───────────────────────── Init ─────────────────────────

	private void Init()
	{
		if (initialized) return;
		initialized = true;

		cg = GetComponent<CanvasGroup>();
		if (content == null) content = (RectTransform)transform;

		restPos = content.anchoredPosition;
		restScale = content.localScale;
		restRot = content.localRotation;

		var canvas = GetComponentInParent<Canvas>();
		canvasRect = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;

		itemScales = new Vector3[staggerItems != null ? staggerItems.Length : 0];
		for (int i = 0; i < itemScales.Length; i++)
			if (staggerItems[i] != null) itemScales[i] = staggerItems[i].localScale;
	}

	private void ComputeHiddenState()
	{
		hiddenPos = restPos;
		hiddenScale = restScale;
		hiddenRotZ = 0f;

		float w = 0f, h = 0f;
		if (canvasRect != null)
		{
			w = (canvasRect.rect.width + content.rect.width) * 0.5f;
			h = (canvasRect.rect.height + content.rect.height) * 0.5f;
		}

		switch (transition)
		{
		case TransitionType.ScalePop:
			hiddenScale = restScale * 0.6f;
			break;
		case TransitionType.SlideFromLeft:
			hiddenPos = restPos + new Vector2(-w, 0f);
			break;
		case TransitionType.SlideFromRight:
			hiddenPos = restPos + new Vector2(w, 0f);
			break;
		case TransitionType.SlideFromBottom:
			hiddenPos = restPos + new Vector2(0f, -h);
			break;
		case TransitionType.SlideFromTop:
			hiddenPos = restPos + new Vector2(0f, h);
			break;
		case TransitionType.ZoomRotate:
			hiddenScale = restScale * 0.4f;
			hiddenRotZ = -14f;
			break;
		}
	}

	// k = 0 → posisi normal, k = 1 → tersembunyi. LerpUnclamped agar efek "Back" (overshoot) terlihat.
	private void SetState(float k)
	{
		currentK = k;
		content.anchoredPosition = Vector2.LerpUnclamped(restPos, hiddenPos, k);
		content.localScale = Vector3.LerpUnclamped(restScale, hiddenScale, k);
		content.localRotation = restRot * Quaternion.Euler(0f, 0f, hiddenRotZ * k);
	}

	// ───────────────────────── Public API ─────────────────────────

	public void Show() => Show(null);
	public void Toggle() { if (IsOpen) Hide(); else Show(); }
	public void Hide() => Hide(null);

	public void Show(Action onComplete)
	{
		Init();
		if (IsOpen) return;

		CancelTweens();
		IsOpen = true;
		if (playOpenSfx) QuizAudioManager.Instance?.PlayPanelOpen();

		bool wasVisible = gameObject.activeSelf && cg.alpha > 0.01f; // sedang di tengah animasi hide
		gameObject.SetActive(true);
		transform.SetAsLastSibling(); // tampil di atas panel lain

		ComputeHiddenState();
		cg.blocksRaycasts = true;
		cg.interactable = false;

		float from = wasVisible ? currentK : 1f;
		SetState(from);
		if (!wasVisible) cg.alpha = 0f;

		float fadeTime = transition == TransitionType.Fade ? showDuration : fadeDuration;
		LeanTween.alphaCanvas(cg, 1f, fadeTime)
			.setEase(LeanTweenType.easeOutQuad)
			.setIgnoreTimeScale(true);

		LeanTween.value(gameObject, SetState, from, 0f, showDuration)
			.setEase(showEase)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				SetState(0f);
				cg.interactable = true;
				onComplete?.Invoke();
			});

		PlayStagger();
	}

	public void Hide(Action onComplete)
	{
		Init();
		if (!IsOpen) return;

		CancelTweens();
		IsOpen = false;
		cg.interactable = false;

		ComputeHiddenState();

		float fadeTime = transition == TransitionType.Fade ? hideDuration : hideDuration * 0.9f;
		LeanTween.alphaCanvas(cg, 0f, fadeTime)
			.setEase(LeanTweenType.easeInQuad)
			.setIgnoreTimeScale(true);

		LeanTween.value(gameObject, SetState, currentK, 1f, hideDuration)
			.setEase(hideEase)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				cg.blocksRaycasts = false;
				cg.alpha = 0f;
				SetState(0f);          // kembalikan ke posisi normal untuk pemakaian berikutnya
				ResetStaggerItems();
				gameObject.SetActive(false);
				onComplete?.Invoke();
			});
	}

	// ───────────────────────── Stagger ─────────────────────────

	private void PlayStagger()
	{
		if (staggerItems == null) return;

		for (int i = 0; i < staggerItems.Length; i++)
		{
			Transform item = staggerItems[i];
			if (item == null) continue;

			LeanTween.cancel(item.gameObject);
			item.localScale = Vector3.zero;

			Transform captured = item;
			LeanTween.scale(item.gameObject, itemScales[i], staggerItemDuration)
				.setDelay(showDuration * 0.3f + i * staggerDelay)
				.setEase(LeanTweenType.easeOutBack)
				.setIgnoreTimeScale(true)
				.setOnComplete(() =>
				{
					// nyalakan lagi idle animation tombol setelah item muncul
					if (captured != null && captured.TryGetComponent(out AnimatedButton btn))
						btn.ResetAndPlayIdle();
				});
		}
	}

	private void ResetStaggerItems()
	{
		if (staggerItems == null) return;
		for (int i = 0; i < staggerItems.Length; i++)
		{
			if (staggerItems[i] == null) continue;
			LeanTween.cancel(staggerItems[i].gameObject);
			staggerItems[i].localScale = itemScales[i];
		}
	}

	private void OnDisable()
	{
		if (IsOpen)
		{
			IsOpen = false;
			CancelTweens();
		}
	}

	private void CancelTweens()
	{
		LeanTween.cancel(gameObject); // value tween + alphaCanvas (CanvasGroup ada di GameObject ini)
		if (staggerItems == null) return;
		foreach (var item in staggerItems)
			if (item != null) LeanTween.cancel(item.gameObject);
	}
}