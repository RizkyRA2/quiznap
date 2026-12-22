using TMPro;

/// <summary>
/// Satu pintu untuk mengisi teks TMP.
/// Kalau memakai RTLTMPro (teks Arab), tambahkan Scripting Define Symbol: QUIZ_RTLTMPRO
/// (Project Settings → Player → Other Settings → Scripting Define Symbols).
/// Dengan itu teks akan diisi lewat properti RTLTextMeshPro.text sehingga huruf Arab disambung dengan benar.
/// </summary>
public static class QuizText
{
	public static void Set(TMP_Text target, string value)
	{
		if (target == null) return;

#if QUIZ_RTLTMPRO
		if (target is RTLTMPro.RTLTextMeshPro rtl)
		{
		rtl.text = value;
		return;
		}
#endif

		target.text = value;
	}
}