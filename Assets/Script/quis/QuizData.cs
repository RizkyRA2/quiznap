using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kumpulan soal. Buat lewat: Project → klik kanan → Create → Quiz → Quiz Data.
/// Satu aset = satu paket soal (mis. "Bab 1", "Hijaiyah", dst).
/// </summary>
[CreateAssetMenu(fileName = "NewQuiz", menuName = "Quiz/Quiz Data")]
public class QuizData : ScriptableObject
{
	public string quizTitle;
	public List<QuizQuestion> questions = new List<QuizQuestion>();

	private void OnValidate()
	{
		if (questions == null) return;

		foreach (QuizQuestion q in questions)
		{
			if (q.options == null) q.options = new string[4];
			if (q.options.Length > 4) Array.Resize(ref q.options, 4);
			q.correctIndex = Mathf.Clamp(q.correctIndex, 0, Mathf.Max(0, q.options.Length - 1));
		}
	}
}

[Serializable]
public class QuizQuestion
{
	[TextArea(2, 4)] public string question;

	[Tooltip("Element 0 = Opsi A, 1 = B, 2 = C, 3 = D. Opsi yang dikosongkan tidak ditampilkan (bisa untuk soal Benar/Salah).")]
	public string[] options = new string[4];

	[Tooltip("Nomor opsi yang benar, dimulai dari 0 (0 = A, 1 = B, 2 = C, 3 = D).")]
	[Range(0, 3)] public int correctIndex;

	[Tooltip("Opsional. Ditampilkan di popup setelah menjawab.")]
	[TextArea(1, 3)] public string explanation;
}