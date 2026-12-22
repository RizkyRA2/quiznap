using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Penampil slide materi ayat reusable (Assets/ASSET/ayat/Slide*.PNG).
/// Mendukung:
/// - Tombol Sebelumnya / Berikutnya
/// - Swipe kiri / kanan dengan jari di layar sentuh Android (maupun drag mouse di Editor)
/// - Transisi geser + fade halus dengan LeanTween (unscaled time)
/// - Indikator halaman ("Halaman 1 / 10")
/// - Status "Materi Selesai Dibaca" tersimpan di PlayerPrefs
/// </summary>
public class MaterialSlideViewer : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
	private const string CompletedKeyPrefix = "quiznap_v1_materi_done_";

	[Header("Identitas Materi (untuk PlayerPrefs)")]
	[SerializeField] private string materialId = "ayat_toleransi";

	[Header("Data Slide")]
	[SerializeField] private Sprite[] slides;

	[Header("UI")]
	[SerializeField] private Image slideImage;
	[Tooltip("Opsional. Untuk efek fade halus saat berpindah slide.")]
	[SerializeField] private CanvasGroup slideCanvasGroup;
	[SerializeField] private TMP_Text pageIndicatorText;
	[SerializeField] private string pageFormat = "Halaman {0} / {1}";
	[SerializeField] private Button prevButton;
	[SerializeField] private Button nextButton;
	[SerializeField] private bool resetToFirstOnEnable = false;

	[Header("Status Selesai Dibaca (opsional)")]
	[SerializeField] private GameObject completedBadge;
	[SerializeField] private TMP_Text completedStatusText;
	[SerializeField] private string completedLabel = "Materi Selesai Dibaca";

	[Header("Swipe & Animasi")]
	[SerializeField] private bool enableSwipe = true;
	[SerializeField] private float swipeThresholdPx = 80f;
	[SerializeField] private float slideDistance = 120f;
	[SerializeField] private float transitionDuration = 0.28f;

	[Header("Events")]
	public UnityEvent onMaterialCompleted;

	public int CurrentIndex => currentIndex;
	public int SlideCount => slides != null ? slides.Length : 0;
	public bool IsCompleted => isCompleted;

	private int currentIndex;
	private bool isCompleted;
	private bool isTransitioning;
	private Vector2 dragStartPos;
	private RectTransform slideRect;
	private Vector2 restAnchoredPos;
	private bool rectCached;

	private void Awake()
	{
		CacheRect();

		if (prevButton != null) prevButton.onClick.AddListener(PreviousSlide);
		if (nextButton != null) nextButton.onClick.AddListener(NextSlide);

		LoadCompletion();
	}

	private void OnEnable()
	{
		CacheRect();
		LoadCompletion();

		if (SlideCount == 0)
		{
			UpdateUi();
			return;
		}

		if (resetToFirstOnEnable) currentIndex = 0;
		else currentIndex = Mathf.Clamp(currentIndex, 0, SlideCount - 1);

		ApplySlideImmediate(currentIndex);
		CheckCompletion();
	}

	private void OnDisable()
	{
		CancelTweens();
		isTransitioning = false;
		if (rectCached && slideRect != null)
			slideRect.anchoredPosition = restAnchoredPos;
		if (slideCanvasGroup != null)
			slideCanvasGroup.alpha = 1f;
	}

	private void OnDestroy()
	{
		if (prevButton != null) prevButton.onClick.RemoveListener(PreviousSlide);
		if (nextButton != null) nextButton.onClick.RemoveListener(NextSlide);
	}

	private void CacheRect()
	{
		if (rectCached || slideImage == null) return;
		slideRect = slideImage.rectTransform;
		restAnchoredPos = slideRect.anchoredPosition;
		rectCached = true;
	}

	// ───────────────────────── Navigasi ─────────────────────────

	public void NextSlide()
	{
		if (SlideCount == 0 || currentIndex >= SlideCount - 1) return;
		GoToSlide(currentIndex + 1, 1);
	}

	public void PreviousSlide()
	{
		if (SlideCount == 0 || currentIndex <= 0) return;
		GoToSlide(currentIndex - 1, -1);
	}

	public void GoToSlide(int index)
	{
		if (SlideCount == 0) return;
		index = Mathf.Clamp(index, 0, SlideCount - 1);
		if (index == currentIndex) return;
		GoToSlide(index, index > currentIndex ? 1 : -1);
	}

	private void GoToSlide(int targetIndex, int direction)
	{
		if (isTransitioning || SlideCount == 0) return;

		targetIndex = Mathf.Clamp(targetIndex, 0, SlideCount - 1);
		if (targetIndex == currentIndex) return;

		currentIndex = targetIndex;
		QuizAudioManager.Instance?.PlayPageSwipe();

		if (slideRect == null || transitionDuration <= 0f || !isActiveAndEnabled)
		{
			ApplySlideImmediate(currentIndex);
			CheckCompletion();
			return;
		}

		isTransitioning = true;
		CancelTweens();

		float halfDur = transitionDuration * 0.45f;
		Vector2 exitPos = restAnchoredPos + new Vector2(-direction * slideDistance, 0f);
		Vector2 enterPos = restAnchoredPos + new Vector2(direction * slideDistance, 0f);

		LeanTween.value(gameObject, pos => slideRect.anchoredPosition = pos, slideRect.anchoredPosition, exitPos, halfDur)
			.setEase(LeanTweenType.easeInCubic)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				ApplySlideImmediate(currentIndex);
				slideRect.anchoredPosition = enterPos;

				LeanTween.value(gameObject, pos => slideRect.anchoredPosition = pos, enterPos, restAnchoredPos, transitionDuration * 0.55f)
					.setEase(LeanTweenType.easeOutCubic)
					.setIgnoreTimeScale(true)
					.setOnComplete(() =>
					{
						slideRect.anchoredPosition = restAnchoredPos;
						isTransitioning = false;
						CheckCompletion();
					});

				if (slideCanvasGroup != null)
				{
					slideCanvasGroup.alpha = 0f;
					LeanTween.alphaCanvas(slideCanvasGroup, 1f, transitionDuration * 0.55f)
						.setEase(LeanTweenType.easeOutQuad)
						.setIgnoreTimeScale(true);
				}
			});

		if (slideCanvasGroup != null)
		{
			LeanTween.alphaCanvas(slideCanvasGroup, 0f, halfDur)
				.setEase(LeanTweenType.easeInQuad)
				.setIgnoreTimeScale(true);
		}
	}

	private void ApplySlideImmediate(int index)
	{
		if (slideImage != null && SlideCount > 0 && index >= 0 && index < SlideCount)
		{
			slideImage.sprite = slides[index];
			slideImage.preserveAspect = true;
		}
		UpdateUi();
	}

	private void UpdateUi()
	{
		int total = SlideCount;
		if (pageIndicatorText != null)
		{
			int display = total > 0 ? currentIndex + 1 : 0;
			pageIndicatorText.text = string.Format(pageFormat, display, total);
		}

		if (prevButton != null) prevButton.interactable = currentIndex > 0;
		if (nextButton != null) nextButton.interactable = total > 0 && currentIndex < total - 1;

		UpdateCompletionUi();
	}

	// ───────────────────────── Swipe Touch / Drag ─────────────────────────

	public void OnBeginDrag(PointerEventData eventData)
	{
		if (!enableSwipe) return;
		dragStartPos = eventData.position;
	}

	public void OnDrag(PointerEventData eventData)
	{
		// Wajib ada agar Unity EventSystem mengirim OnBeginDrag/OnEndDrag secara konsisten
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		if (!enableSwipe || isTransitioning || SlideCount <= 1) return;

		float deltaX = eventData.position.x - dragStartPos.x;
		float deltaY = Mathf.Abs(eventData.position.y - dragStartPos.y);

		// Hanya proses swipe horizontal yang cukup panjang dan dominan
		if (Mathf.Abs(deltaX) < swipeThresholdPx || Mathf.Abs(deltaX) <= deltaY) return;

		if (deltaX < 0f) NextSlide();
		else PreviousSlide();
	}

	// ───────────────────────── Status Selesai (PlayerPrefs) ─────────────────────────

	private string PrefKey
	{
		get
		{
			string id = string.IsNullOrWhiteSpace(materialId) ? "default" : materialId.Trim().ToLowerInvariant().Replace(' ', '_');
			return CompletedKeyPrefix + id;
		}
	}

	private void LoadCompletion()
	{
		isCompleted = PlayerPrefs.GetInt(PrefKey, 0) == 1;
	}

	private void CheckCompletion()
	{
		if (SlideCount == 0 || currentIndex < SlideCount - 1) return;
		if (isCompleted) return;

		isCompleted = true;
		PlayerPrefs.SetInt(PrefKey, 1);
		PlayerPrefs.Save();
		UpdateCompletionUi();
		onMaterialCompleted?.Invoke();
	}

	private void UpdateCompletionUi()
	{
		if (completedBadge != null) completedBadge.SetActive(isCompleted);
		if (completedStatusText != null)
		{
			completedStatusText.gameObject.SetActive(isCompleted);
			if (isCompleted) completedStatusText.text = completedLabel;
		}
	}

	public void ResetProgress()
	{
		isCompleted = false;
		PlayerPrefs.DeleteKey(PrefKey);
		PlayerPrefs.Save();
		UpdateCompletionUi();
	}

	private void CancelTweens()
	{
		LeanTween.cancel(gameObject);
		if (slideCanvasGroup != null) LeanTween.cancel(slideCanvasGroup.gameObject);
	}
}
