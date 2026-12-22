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
	[SerializeField] private Button restartButton;
	[SerializeField] private string resultFormat = "Skor: {0} / {1}";

	[Header("Events")]
	[Tooltip("true = benar, false = salah. Sambungkan ke suara.")]
	public BoolEvent onAnswered;
	[Tooltip("Parameter: skor, jumlah soal.")]
	public IntIntEvent onFinished;

	public int Score => score;
	public int TotalQuestions => questions.Count;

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
	private bool locked = true;

	// ───────────────────────── Lifecycle ─────────────────────────

	private void Awake()
	{
		for (int i = 0; i < options.Length; i++)
			if (options[i] != null) options[i].Bind(i, OnOptionPicked);

		if (nextButton != null) nextButton.onClick.AddListener(OnNextPressed);
		if (restartButton != null) restartButton.onClick.AddListener(StartQuiz);
	}

	private void OnEnable()
	{
		if (startOnEnable) StartQuiz();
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
		if (progressText != null)
			QuizText.Set(progressText, string.Format(progressFormat, Mathf.Min(current + 1, questions.Count), questions.Count));

		if (scoreText != null)
			QuizText.Set(scoreText, string.Format(scoreFormat, score));
	}

	// ───────────────────────── Menjawab ─────────────────────────

	private void OnOptionPicked(int index)
	{
		if (locked) return;
		locked = true;

		RuntimeQuestion q = questions[current];
		bool correct = index == q.correct;
		if (correct) score++;

		for (int i = 0; i < options.Length && i < q.options.Count; i++)
		{
			if (options[i] == null) continue;

			if (i == q.correct) options[i].SetState(QuizOptionView.State.Correct);
			else if (i == index) options[i].SetState(QuizOptionView.State.Wrong);
			else options[i].SetState(QuizOptionView.State.Dimmed);
		}

		UpdateHud();
		onAnswered?.Invoke(correct);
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

		if (resultText != null)
			QuizText.Set(resultText, string.Format(resultFormat, score, questions.Count));

		if (resultPanel != null) resultPanel.Show();
		onFinished?.Invoke(score, questions.Count);
	}
}