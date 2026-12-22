using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Sistem quiz modular. Satu panel soal + 4 tombol dipakai berulang untuk semua soal.
/// Soal diambil dari QuizData (ScriptableObject), jadi menambah soal tidak perlu mengubah scene.
///
/// Alur: tampil soal → pemain pilih → jawaban benar di-highlight → popup Benar/Salah
///       → tombol Lanjut → soal berikutnya → ... → panel hasil.
///
/// Membutuhkan: LeanTween, TextMeshPro, UIPanel (untuk popup), QuizOptionView.
/// Opsional   : TextAnimator (animasi teks soal), AnimatedButton (hover/press tombol).
/// </summary>
public class QuizManager : MonoBehaviour
{
	[Serializable] public class BoolEvent : UnityEvent<bool> { }
	[Serializable] public class IntIntEvent : UnityEvent<int, int> { }

	[Header("Data")]
	[SerializeField] private QuizData data;
	[SerializeField] private bool startOnEnable = true;
	[SerializeField] private bool shuffleQuestions = true;
	[SerializeField] private bool shuffleOptions = true;
	[Tooltip("0 = pakai semua soal. Isi angka untuk mengambil sejumlah soal acak per sesi.")]
	[SerializeField] private int questionsPerRound = 0;

	[Header("Panel soal")]
	[SerializeField] private TMP_Text questionText;
	[Tooltip("Opsional. Kalau diisi, teks soal dianimasikan (typewriter, dll).")]
	[SerializeField] private TextAnimator questionAnimator;
	[SerializeField] private TMP_Text progressText;
	[SerializeField] private TMP_Text scoreText;
	[SerializeField] private string progressFormat = "{0} / {1}";
	[SerializeField] private string scoreFormat = "Skor: {0}";
	[SerializeField] private QuizOptionView[] options = new QuizOptionView[4];
	[SerializeField] private bool animateOptionsIntro = true;

	[Header("Progress Bar (opsional)")]
	[SerializeField] private Slider progressSlider;
	[SerializeField] private Image progressFillImage;
	[SerializeField] private float progressTweenDuration = 0.35f;

	[Header("Streak / Combo (opsional)")]
	[SerializeField] private GameObject streakBadge;
	[SerializeField] private TMP_Text streakText;
	[SerializeField] private int streakThreshold = 2;
	[SerializeField] private string streakFormat = "Hebat! {0}x Beruntun!";
	[SerializeField] private float streakPopScale = 1.25f;
	[SerializeField] private float streakSfxDelay = 0.16f;

	[Header("Popup Benar / Salah")]
	[SerializeField] private UIPanel feedbackPanel;
	[SerializeField] private TMP_Text feedbackTitle;
	[SerializeField] private TMP_Text feedbackExplanation;
	[Tooltip("Image yang diwarnai hijau/merah (mis. latar jendela popup).")]
	[SerializeField] private Image feedbackBackground;
	[SerializeField] private Image feedbackIcon;
	[SerializeField] private Sprite correctIcon;
	[SerializeField] private Sprite wrongIcon;
	[SerializeField] private Button nextButton;
	[SerializeField] private string correctTitle = "Benar!";
	[SerializeField] private string wrongTitle = "Salah!";
	[SerializeField] private Color correctColor = new Color(0.20f, 0.72f, 0.38f);
	[SerializeField] private Color wrongColor = new Color(0.90f, 0.27f, 0.27f);
	[Tooltip("Jeda sebelum popup muncul, supaya pemain sempat melihat highlight jawaban.")]
	[SerializeField] private float popupDelay = 0.8f;
	[Tooltip("0 = menunggu pemain menekan tombol Lanjut. > 0 = lanjut otomatis setelah detik ini.")]
	[SerializeField] private float autoNextDelay = 0f;

	[Header("Panel hasil")]
	[SerializeField] private UIPanel resultPanel;
	[SerializeField] private TMP_Text resultText;
	[SerializeField] private TMP_Text starsText;
	[SerializeField] private TMP_Text highScoreText;
	[SerializeField] private TMP_Text motivationText;
	[SerializeField] private Button restartButton;
	[SerializeField] private string resultFormat = "Skor: {0} / {1}";
	[SerializeField] private string starsFormat = "Bintang: {0} / 3";
	[SerializeField] private string highScoreFormat = "Skor Terbaik: {0} / {1}";
	[SerializeField] private string newHighScoreSuffix = " (Baru!)";
	[SerializeField] private string motivation3Stars = "MasyaAllah, pemahamanmu luar biasa!";
	[SerializeField] private string motivation2Stars = "Bagus sekali! Terus tingkatkan pemahamanmu.";
	[SerializeField] private string motivation1Star = "Semangat! Coba pelajari kembali materinya, ya.";
	[SerializeField] private string motivation0Stars = "Jangan menyerah, yuk baca materinya lagi!";

	[Header("Juice & Animasi (opsional)")]
	[SerializeField] private QuizJuiceEffects juiceEffects;
	[SerializeField] private RectTransform questionPanelShakeTarget;
	[SerializeField] private Image[] starImages;
	[SerializeField] private Sprite starFilledSprite;
	[SerializeField] private Sprite starEmptySprite;
	[SerializeField] private float scoreCountUpDuration = 0.6f;
	[SerializeField] private float starStaggerDelay = 0.18f;
	[SerializeField] private float starPopScale = 1.35f;

	[Header("Events")]
	[Tooltip("true = benar, false = salah. Sambungkan ke suara.")]
	public BoolEvent onAnswered;
	[Tooltip("Parameter: skor, jumlah soal.")]
	public IntIntEvent onFinished;

	public int Score => score;
	public int TotalQuestions => questions.Count;
	public int CurrentStreak => currentStreak;
	public int BestStreak => bestStreak;
	public int EarnedStars => lastStars;
	public int HighScore => GetSavedHighScore();

	private const string HighScoreKeyPrefix = "quiznap_v1_hs_";
	private const string BestStarsKeyPrefix = "quiznap_v1_stars_";

	private class RuntimeQuestion
	{
		public string text;
		public string explanation;
		public readonly List<string> options = new List<string>();
		public int correct;
	}

	private readonly List<RuntimeQuestion> questions = new List<RuntimeQuestion>();
	private int current;
	private int score;
	private int currentStreak;
	private int bestStreak;
	private int lastStars;
	private float displayedProgress;
	private int progressTweenId = -1;
	private Vector3 streakBaseScale = Vector3.one;
	private bool streakScaleCached;
	private Vector3[] starBaseScales;
	private bool starScalesCached;
	private bool locked = true;

	// ───────────────────────── Lifecycle ─────────────────────────

	private void Awake()
	{
		for (int i = 0; i < options.Length; i++)
			if (options[i] != null) options[i].Bind(i, OnOptionPicked);

		if (nextButton != null) nextButton.onClick.AddListener(OnNextPressed);
		if (restartButton != null) restartButton.onClick.AddListener(StartQuiz);

		CacheStreakScale();
		CacheStarScales();
	}

	private void OnEnable()
	{
		if (startOnEnable) StartQuiz();
	}

	private void OnDisable()
	{
		StopAllCoroutines();
		CancelProgressTween();
		ResetStreakVisual();
		ResetStarScales();
		locked = true;
	}

	private void OnDestroy()
	{
		if (nextButton != null) nextButton.onClick.RemoveListener(OnNextPressed);
		if (restartButton != null) restartButton.onClick.RemoveListener(StartQuiz);
	}

	// ───────────────────────── Public API ─────────────────────────

	public void StartQuiz() => StartQuiz(data);

	/// <summary>Mulai quiz dengan paket soal tertentu (mis. dari menu pilih bab).</summary>
	public void StartQuiz(QuizData quizData)
	{
		StopAllCoroutines();
		data = quizData;

		if (feedbackPanel != null) feedbackPanel.Hide();
		if (resultPanel != null) resultPanel.Hide();

		BuildQuestions();
		if (questions.Count == 0) return;

		score = 0;
		current = 0;
		currentStreak = 0;
		bestStreak = 0;
		lastStars = 0;
		HideStreak();
		SetProgressValue(0f, false);
		ShowQuestion();
	}

	// ───────────────────────── Menyiapkan soal ─────────────────────────

	private void BuildQuestions()
	{
		questions.Clear();

		if (data == null || data.questions == null || data.questions.Count == 0)
		{
			Debug.LogWarning("[Quiz] QuizData kosong atau belum diisi.", this);
			return;
		}

		var pool = new List<QuizQuestion>(data.questions);
		if (shuffleQuestions) Shuffle(pool);

		int take = questionsPerRound > 0 ? Mathf.Min(questionsPerRound, pool.Count) : pool.Count;
		for (int i = 0; i < take; i++)
		{
			RuntimeQuestion rq = ToRuntime(pool[i]);
			if (rq != null) questions.Add(rq);
		}

		if (questions.Count == 0)
			Debug.LogWarning("[Quiz] Tidak ada soal yang valid (cek opsi & correctIndex).", this);
	}

	private RuntimeQuestion ToRuntime(QuizQuestion src)
	{
		var indices = new List<int>();
		if (src.options != null)
		{
			for (int i = 0; i < src.options.Length && indices.Count < options.Length; i++)
				if (!string.IsNullOrWhiteSpace(src.options[i])) indices.Add(i);
		}

		if (indices.Count < 2 || !indices.Contains(src.correctIndex))
		{
			Debug.LogWarning($"[Quiz] Soal dilewati (opsi < 2 atau jawaban benar kosong): \"{src.question}\"", this);
			return null;
		}

		if (shuffleOptions) Shuffle(indices);

		var rq = new RuntimeQuestion { text = src.question, explanation = src.explanation };
		for (int k = 0; k < indices.Count; k++)
		{
			rq.options.Add(src.options[indices[k]]);
			if (indices[k] == src.correctIndex) rq.correct = k;
		}
		return rq;
	}

	private static void Shuffle<T>(IList<T> list)
	{
		for (int i = list.Count - 1; i > 0; i--)
		{
			int j = UnityEngine.Random.Range(0, i + 1);
			T tmp = list[i];
			list[i] = list[j];
			list[j] = tmp;
		}
	}

	// ───────────────────────── Menampilkan soal ─────────────────────────

	private void ShowQuestion()
	{
		locked = false;
		RuntimeQuestion q = questions[current];

		QuizText.Set(questionText, q.text);
		if (questionAnimator != null) questionAnimator.PlayCurrent();

		for (int i = 0; i < options.Length; i++)
		{
			QuizOptionView view = options[i];
			if (view == null) continue;

			if (i < q.options.Count)
			{
				view.gameObject.SetActive(true);
				view.SetContent(q.options[i]);
				view.SetState(QuizOptionView.State.Normal);
				if (animateOptionsIntro) view.PlayIntro(0.1f + i * 0.08f);
			}
			else
			{
				view.gameObject.SetActive(false); // soal Benar/Salah → tombol C & D disembunyikan
			}
		}

		UpdateHud();
	}

	private void UpdateHud()
	{
		int total = questions.Count;
		int displayIndex = Mathf.Min(current + 1, total);

		if (progressText != null)
			QuizText.Set(progressText, string.Format(progressFormat, displayIndex, total));

		if (scoreText != null)
			QuizText.Set(scoreText, string.Format(scoreFormat, score));

		float targetProgress = total > 0 ? displayIndex / (float)total : 0f;
		SetProgressValue(targetProgress, true);
	}

	private void SetProgressValue(float target, bool animate)
	{
		target = Mathf.Clamp01(target);
		if (progressSlider == null && progressFillImage == null)
		{
			displayedProgress = target;
			return;
		}

		CancelProgressTween();

		if (!animate || progressTweenDuration <= 0f || !isActiveAndEnabled)
		{
			ApplyProgressValue(target);
			return;
		}

		float from = displayedProgress;
		progressTweenId = LeanTween.value(gameObject, ApplyProgressValue, from, target, progressTweenDuration)
			.setEase(LeanTweenType.easeOutCubic)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				progressTweenId = -1;
				ApplyProgressValue(target);
			})
			.id;
	}

	private void ApplyProgressValue(float value)
	{
		displayedProgress = value;
		if (progressSlider != null) progressSlider.value = value;
		if (progressFillImage != null) progressFillImage.fillAmount = value;
	}

	private void CancelProgressTween()
	{
		if (progressTweenId != -1)
		{
			LeanTween.cancel(progressTweenId);
			progressTweenId = -1;
		}
	}

	private void CacheStreakScale()
	{
		if (streakScaleCached) return;
		Transform t = GetStreakTarget();
		if (t != null)
		{
			streakBaseScale = t.localScale;
			streakScaleCached = true;
		}
	}

	private Transform GetStreakTarget()
	{
		if (streakBadge != null) return streakBadge.transform;
		if (streakText != null) return streakText.transform;
		return null;
	}

	private void ShowStreak()
	{
		if (streakText != null)
			QuizText.Set(streakText, string.Format(streakFormat, currentStreak));

		if (streakBadge != null) streakBadge.SetActive(true);
		else if (streakText != null) streakText.gameObject.SetActive(true);

		Transform t = GetStreakTarget();
		if (t == null) return;

		CacheStreakScale();
		LeanTween.cancel(t.gameObject);
		t.localScale = streakBaseScale * streakPopScale;
		LeanTween.scale(t.gameObject, streakBaseScale, 0.32f)
			.setEase(LeanTweenType.easeOutBack)
			.setIgnoreTimeScale(true);
	}

	private void HideStreak()
	{
		ResetStreakVisual();
		if (streakBadge != null) streakBadge.SetActive(false);
		else if (streakText != null) streakText.gameObject.SetActive(false);
	}

	private void ResetStreakVisual()
	{
		Transform t = GetStreakTarget();
		if (t == null) return;
		LeanTween.cancel(t.gameObject);
		if (streakScaleCached) t.localScale = streakBaseScale;
	}

	private IEnumerator DelayedStreakSfx()
	{
		if (streakSfxDelay > 0f) yield return new WaitForSecondsRealtime(streakSfxDelay);
		QuizAudioManager.Instance?.PlayStreak();
	}

	// ───────────────────────── Menjawab ─────────────────────────

	private void OnOptionPicked(int index)
	{
		if (locked) return;
		locked = true;

		RuntimeQuestion q = questions[current];
		bool correct = index == q.correct;
		bool triggeredStreak = false;
		if (correct)
		{
			score++;
			currentStreak++;
			if (currentStreak > bestStreak) bestStreak = currentStreak;
			if (currentStreak >= Mathf.Max(2, streakThreshold))
			{
				triggeredStreak = true;
				ShowStreak();
			}
			if (scoreText != null && juiceEffects != null)
				juiceEffects.PlayPunchScale(scoreText.transform, 1.22f, 0.22f);
			if (juiceEffects != null)
				juiceEffects.PlayConfettiBurst(Vector2.zero, 12);
		}
		else
		{
			currentStreak = 0;
			HideStreak();
			if (juiceEffects != null && questionPanelShakeTarget != null)
				juiceEffects.PlayPanelShake(questionPanelShakeTarget, 8f, 0.25f);
		}

		for (int i = 0; i < options.Length && i < q.options.Count; i++)
		{
			if (options[i] == null) continue;

			if (i == q.correct) options[i].SetState(QuizOptionView.State.Correct);
			else if (i == index) options[i].SetState(QuizOptionView.State.Wrong);
			else options[i].SetState(QuizOptionView.State.Dimmed);
		}

		UpdateHud();
		onAnswered?.Invoke(correct);
		if (triggeredStreak) StartCoroutine(DelayedStreakSfx());
		StartCoroutine(FeedbackRoutine(correct, q));
	}

	private IEnumerator FeedbackRoutine(bool correct, RuntimeQuestion q)
	{
		yield return new WaitForSecondsRealtime(popupDelay);

		if (feedbackPanel == null)
		{
			yield return new WaitForSecondsRealtime(1f);
			Advance();
			yield break;
		}

		FillFeedback(correct, q);
		feedbackPanel.Show();

		if (autoNextDelay > 0f)
		{
			yield return new WaitForSecondsRealtime(autoNextDelay);
			if (feedbackPanel.IsOpen) OnNextPressed();
		}
	}

	private void FillFeedback(bool correct, RuntimeQuestion q)
	{
		QuizText.Set(feedbackTitle, correct ? correctTitle : wrongTitle);

		if (feedbackExplanation != null)
		{
			bool hasExplanation = !string.IsNullOrWhiteSpace(q.explanation);
			feedbackExplanation.gameObject.SetActive(hasExplanation);
			if (hasExplanation) QuizText.Set(feedbackExplanation, q.explanation);
		}

		if (feedbackBackground != null)
			feedbackBackground.color = correct ? correctColor : wrongColor;

		if (feedbackIcon != null)
		{
			Sprite icon = correct ? correctIcon : wrongIcon;
			feedbackIcon.gameObject.SetActive(icon != null);
			if (icon != null) feedbackIcon.sprite = icon;
		}
	}

	// ───────────────────────── Lanjut / selesai ─────────────────────────

	private void OnNextPressed()
	{
		if (feedbackPanel == null || !feedbackPanel.IsOpen) return;
		feedbackPanel.Hide(Advance);
	}

	private void Advance()
	{
		current++;

		if (current >= questions.Count) Finish();
		else ShowQuestion();
	}

	private void Finish()
	{
		locked = true;
		SetProgressValue(1f, true);

		int total = questions.Count;
		float percent = total > 0 ? (score * 100f / total) : 0f;
		lastStars = CalculateStars(percent);

		int previousBest = GetSavedHighScore();
		bool isNewBest = score > previousBest;
		int highScore = isNewBest ? score : previousBest;
		if (isNewBest || lastStars > GetSavedBestStars())
		{
			SaveProgress(highScore, Mathf.Max(lastStars, GetSavedBestStars()));
		}

		string starLine = string.Format(starsFormat, lastStars);
		string highScoreLine = string.Format(highScoreFormat, highScore, total) + (isNewBest ? newHighScoreSuffix : string.Empty);
		string motivation = GetMotivation(lastStars);
		bool combinedResult = starsText == null && highScoreText == null && motivationText == null;

		if (starsText != null) QuizText.Set(starsText, starLine);
		if (highScoreText != null) QuizText.Set(highScoreText, highScoreLine);
		if (motivationText != null) QuizText.Set(motivationText, motivation);

		if (resultText != null)
		{
			string initialMain = string.Format(resultFormat, scoreCountUpDuration > 0f ? 0 : score, total);
			QuizText.Set(resultText, combinedResult ? $"{initialMain}\n{starLine}\n{highScoreLine}\n{motivation}" : initialMain);
		}

		PrepareStarsForReveal();

		if (resultPanel != null) resultPanel.Show();
		onFinished?.Invoke(score, total);

		if (scoreCountUpDuration > 0f && resultText != null && isActiveAndEnabled)
			StartCoroutine(CountUpScoreRoutine(score, total, combinedResult, starLine, highScoreLine, motivation));

		if (starImages != null && starImages.Length > 0 && isActiveAndEnabled)
			StartCoroutine(StaggerStarsRoutine(lastStars));

		if (lastStars >= 2 && juiceEffects != null)
			juiceEffects.PlayConfettiBurst(new Vector2(0f, 80f), 18);
	}

	private void CacheStarScales()
	{
		if (starScalesCached || starImages == null || starImages.Length == 0) return;
		starBaseScales = new Vector3[starImages.Length];
		for (int i = 0; i < starImages.Length; i++)
			starBaseScales[i] = starImages[i] != null ? starImages[i].transform.localScale : Vector3.one;
		starScalesCached = true;
	}

	private void ResetStarScales()
	{
		if (!starScalesCached || starImages == null) return;
		for (int i = 0; i < starImages.Length; i++)
		{
			if (starImages[i] == null) continue;
			LeanTween.cancel(starImages[i].gameObject);
			starImages[i].transform.localScale = starBaseScales[i];
		}
	}

	private void PrepareStarsForReveal()
	{
		if (starImages == null || starImages.Length == 0) return;
		CacheStarScales();
		for (int i = 0; i < starImages.Length; i++)
		{
			Image img = starImages[i];
			if (img == null) continue;
			LeanTween.cancel(img.gameObject);
			if (starEmptySprite != null) img.sprite = starEmptySprite;
			img.transform.localScale = starBaseScales[i] * 0.6f;
		}
	}

	private IEnumerator CountUpScoreRoutine(int targetScore, int total, bool combined, string starLine, string highScoreLine, string motivation)
	{
		float t = 0f;
		float dur = Mathf.Max(0.05f, scoreCountUpDuration);
		int lastShown = -1;

		while (t < dur)
		{
			t += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(t / dur);
			float eased = 1f - (1f - k) * (1f - k) * (1f - k); // easeOutCubic
			int shown = Mathf.RoundToInt(Mathf.Lerp(0f, targetScore, eased));
			if (shown != lastShown)
			{
				lastShown = shown;
				string mainLine = string.Format(resultFormat, shown, total);
				QuizText.Set(resultText, combined ? $"{mainLine}\n{starLine}\n{highScoreLine}\n{motivation}" : mainLine);
			}
			yield return null;
		}

		string finalLine = string.Format(resultFormat, targetScore, total);
		QuizText.Set(resultText, combined ? $"{finalLine}\n{starLine}\n{highScoreLine}\n{motivation}" : finalLine);
	}

	private IEnumerator StaggerStarsRoutine(int earned)
	{
		yield return new WaitForSecondsRealtime(0.25f);
		for (int i = 0; i < starImages.Length; i++)
		{
			Image img = starImages[i];
			if (img == null) continue;

			bool filled = i < earned;
			if (filled && starFilledSprite != null) img.sprite = starFilledSprite;
			else if (!filled && starEmptySprite != null) img.sprite = starEmptySprite;

			if (filled)
			{
				img.transform.localScale = starBaseScales[i] * starPopScale;
				LeanTween.scale(img.gameObject, starBaseScales[i], 0.30f)
					.setEase(LeanTweenType.easeOutBack)
					.setIgnoreTimeScale(true);
				QuizAudioManager.Instance?.PlayStreak();
				yield return new WaitForSecondsRealtime(starStaggerDelay);
			}
			else
			{
				LeanTween.scale(img.gameObject, starBaseScales[i], 0.22f)
					.setEase(LeanTweenType.easeOutQuad)
					.setIgnoreTimeScale(true);
			}
		}
	}

	private static int CalculateStars(float percent)
	{
		if (percent >= 85f) return 3;
		if (percent >= 60f) return 2;
		if (percent >= 30f) return 1;
		return 0;
	}

	private string GetMotivation(int stars)
	{
		switch (stars)
		{
		case 3: return motivation3Stars;
		case 2: return motivation2Stars;
		case 1: return motivation1Star;
		default: return motivation0Stars;
		}
	}

	private string GetQuizKeySuffix()
	{
		string title = data != null ? data.quizTitle : null;
		if (string.IsNullOrWhiteSpace(title)) return "default";
		return title.Trim().ToLowerInvariant().Replace(' ', '_');
	}

	private int GetSavedHighScore()
	{
		return Mathf.Max(0, PlayerPrefs.GetInt(HighScoreKeyPrefix + GetQuizKeySuffix(), 0));
	}

	private int GetSavedBestStars()
	{
		return Mathf.Clamp(PlayerPrefs.GetInt(BestStarsKeyPrefix + GetQuizKeySuffix(), 0), 0, 3);
	}

	private void SaveProgress(int highScore, int bestStars)
	{
		string suffix = GetQuizKeySuffix();
		PlayerPrefs.SetInt(HighScoreKeyPrefix + suffix, Mathf.Max(0, highScore));
		PlayerPrefs.SetInt(BestStarsKeyPrefix + suffix, Mathf.Clamp(bestStars, 0, 3));
		PlayerPrefs.Save();
	}
}