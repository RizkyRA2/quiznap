using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tool untuk men-generate BGM edukatif lembut dan 7 SFX ramah telinga
/// (low-pass lembut, bebas klik) ke folder Assets/ASSET/Audio/.
/// Akses lewat menu: Tools → Quiznap → Generate Soft Educational SFX & BGM
/// </summary>
public static class QuizSfxGenerator
{
	private const int SampleRate = 44100;
	private const float TargetPeak = 0.7079458f; // -3 dBFS
	private const string OutputFolder = "Assets/ASSET/Audio";

	[MenuItem("Tools/Quiznap/Generate Soft Educational SFX")]
	public static void GenerateAll()
	{
		Directory.CreateDirectory(OutputFolder);

		WriteWav(Path.Combine(OutputFolder, "SFX_ButtonClick.wav"), BuildButtonClick());
		WriteWav(Path.Combine(OutputFolder, "SFX_Correct.wav"), BuildCorrect());
		WriteWav(Path.Combine(OutputFolder, "SFX_Wrong.wav"), BuildWrong());
		WriteWav(Path.Combine(OutputFolder, "SFX_Streak.wav"), BuildStreak());
		WriteWav(Path.Combine(OutputFolder, "SFX_QuizFinish.wav"), BuildQuizFinish());
		WriteWav(Path.Combine(OutputFolder, "SFX_PanelOpen.wav"), BuildPanelOpen());
		WriteWav(Path.Combine(OutputFolder, "SFX_PageSwipe.wav"), BuildPageSwipe());
		WriteWav(Path.Combine(OutputFolder, "BGM_Quiznap_Relax.wav"), BuildRelaxBgm());

		AssetDatabase.Refresh();
		Debug.Log("[QuizSfxGenerator] 7 SFX + 1 BGM edukatif berhasil dibuat di " + OutputFolder);
	}

	private static float[] BuildButtonClick()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.085f)];
		for (int i = 0; i < buf.Length; i++)
		{
			float t = i / (float)SampleRate;
			float env = SmoothAttack(t, 0.004f) * Mathf.Exp(-t * 48f);
			float freq = Mathf.Lerp(540f, 380f, Mathf.Clamp01(t / 0.06f));
			float s = Mathf.Sin(2f * Mathf.PI * freq * t)
				+ 0.22f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
			buf[i] = s * env;
		}
		ApplyLowPass(buf, 2200f, 2);
		ApplyFadeEdges(buf, 0.003f, 0.012f);
		Normalize(buf, TargetPeak * 0.85f);
		return buf;
	}

	private static float[] BuildCorrect()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.42f)];
		AddBellNote(buf, 0.00f, 523.25f, 0.30f, 0.70f); // C5
		AddBellNote(buf, 0.07f, 659.25f, 0.32f, 0.85f); // E5
		AddBellNote(buf, 0.14f, 783.99f, 0.28f, 0.90f); // G5
		ApplyLowPass(buf, 2600f, 2);
		ApplyFadeEdges(buf, 0.005f, 0.04f);
		Normalize(buf, TargetPeak);
		return buf;
	}

	private static float[] BuildWrong()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.36f)];
		AddSoftTone(buf, 0.00f, 329.63f, 0.19f, 0.85f); // E4
		AddSoftTone(buf, 0.13f, 261.63f, 0.22f, 0.90f); // C4
		ApplyLowPass(buf, 1100f, 2);
		ApplyFadeEdges(buf, 0.006f, 0.04f);
		Normalize(buf, TargetPeak * 0.85f);
		return buf;
	}

	private static float[] BuildStreak()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.56f)];
		AddBellNote(buf, 0.00f, 523.25f, 0.26f, 0.70f); // C5
		AddBellNote(buf, 0.07f, 659.25f, 0.28f, 0.80f); // E5
		AddBellNote(buf, 0.14f, 783.99f, 0.30f, 0.88f); // G5
		AddBellNote(buf, 0.21f, 1046.50f, 0.34f, 0.95f); // C6
		ApplyLowPass(buf, 3000f, 2);
		ApplyFadeEdges(buf, 0.005f, 0.06f);
		Normalize(buf, TargetPeak);
		return buf;
	}

	private static float[] BuildQuizFinish()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 1.05f)];
		AddBellNote(buf, 0.00f, 523.25f, 0.45f, 0.68f); // C5
		AddBellNote(buf, 0.11f, 659.25f, 0.45f, 0.74f); // E5
		AddBellNote(buf, 0.22f, 783.99f, 0.50f, 0.80f); // G5
		AddBellNote(buf, 0.33f, 987.77f, 0.50f, 0.72f); // B5
		AddBellNote(buf, 0.44f, 1046.50f, 0.58f, 0.95f); // C6
		AddBellNote(buf, 0.44f, 523.25f, 0.56f, 0.40f);
		AddBellNote(buf, 0.44f, 659.25f, 0.56f, 0.35f);
		ApplyLowPass(buf, 2800f, 2);
		ApplyFadeEdges(buf, 0.008f, 0.10f);
		Normalize(buf, TargetPeak);
		return buf;
	}

	private static float[] BuildPanelOpen()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.26f)];
		var rng = new System.Random(42);
		for (int i = 0; i < buf.Length; i++)
		{
			float t = i / (float)SampleRate;
			float x = t / 0.26f;
			float env = Mathf.Sin(Mathf.PI * x);
			env *= env;
			float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
			float wood = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 420f, x) * t) * 0.28f;
			buf[i] = (noise * 0.35f + wood) * env;
		}
		ApplyLowPass(buf, 1150f, 3);
		ApplyFadeEdges(buf, 0.01f, 0.04f);
		Normalize(buf, TargetPeak * 0.72f);
		return buf;
	}

	private static float[] BuildPageSwipe()
	{
		float[] buf = new float[Mathf.RoundToInt(SampleRate * 0.22f)];
		var rng = new System.Random(108);
		for (int i = 0; i < buf.Length; i++)
		{
			float t = i / (float)SampleRate;
			float x = t / 0.22f;
			float env = Mathf.Sin(Mathf.PI * Mathf.Pow(x, 0.85f));
			float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
			float paper = noise * 0.55f + 0.10f * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(480f, 290f, x) * t);
			buf[i] = paper * env;
		}
		ApplyLowPass(buf, 1600f, 3);
		ApplyFadeEdges(buf, 0.008f, 0.03f);
		Normalize(buf, TargetPeak * 0.68f);
		return buf;
	}

	private static float[] BuildRelaxBgm()
	{
		// 19.2 detik @ 100 BPM = 8 birama 4/4 (seamless loop dengan tail crossfade)
		const float loopSec = 19.2f;
		const float tailSec = 2.0f;
		int loopLen = Mathf.RoundToInt(SampleRate * loopSec);
		float[] full = new float[Mathf.RoundToInt(SampleRate * (loopSec + tailSec))];

		// Skala hangat pentatonik / nuansa akustik Timur Tengah ringan (D minor/Bayati-ish lembut)
		float[] bass = { 146.83f, 146.83f, 116.54f, 116.54f, 130.81f, 130.81f, 110.00f, 110.00f }; // D3, Bb2, C3, A2
		float[][] pads =
		{
			new[] { 293.66f, 349.23f, 440.00f }, // Dm
			new[] { 293.66f, 349.23f, 440.00f }, // Dm
			new[] { 233.08f, 293.66f, 349.23f }, // Bb
			new[] { 233.08f, 293.66f, 349.23f }, // Bb
			new[] { 261.63f, 329.63f, 392.00f }, // C
			new[] { 261.63f, 329.63f, 392.00f }, // C
			new[] { 220.00f, 261.63f, 329.63f }, // Am
			new[] { 220.00f, 293.66f, 329.63f }, // Asus/Dm resolve
		};
		// Melodi kalimba/marimba lembut (beat offset dalam 0.6s/beat)
		float[] scale = { 293.66f, 329.63f, 349.23f, 440.00f, 466.16f, 523.25f, 587.33f, 659.25f };
		int[] melNotes = { 0, 2, 3, 5, 3, 2, 1, 0,  2, 3, 6, 5, 3, 2, 3, 1,
		                   0, 3, 4, 3, 2, 0, 1, 2,  3, 5, 6, 7, 5, 3, 2, 0 };

		float barDur = 2.4f;
		float beatDur = 0.6f;

		for (int bar = 0; bar < 8; bar++)
		{
			float barStart = bar * barDur;
			AddPadNote(full, barStart, bass[bar], barDur + 0.8f, 0.22f);
			foreach (float f in pads[bar])
				AddPadNote(full, barStart, f, barDur + 1.0f, 0.09f);
		}

		for (int i = 0; i < melNotes.Length; i++)
		{
			float start = i * beatDur;
			// Beri ruang bernapas di beberapa ketukan
			if (i % 8 == 7) continue;
			float f = scale[melNotes[i]];
			float amp = (i % 4 == 0) ? 0.30f : 0.21f;
			AddKalimbaNote(full, start, f, 1.35f, amp);
		}

		// Bungkus ekor (tail) ke awal agar loop mulus tanpa patahan
		float[] buf = new float[loopLen];
		for (int i = 0; i < loopLen; i++)
			buf[i] = full[i];
		for (int i = loopLen; i < full.Length; i++)
		{
			int w = i - loopLen;
			if (w < loopLen) buf[w] += full[i];
		}

		ApplyLowPass(buf, 1800f, 2);
		// Crossfade halus 20 ms di batas loop
		int cf = Mathf.RoundToInt(SampleRate * 0.02f);
		for (int i = 0; i < cf; i++)
		{
			float k = i / (float)cf;
			buf[i] = buf[i] * k + buf[loopLen - cf + i] * (1f - k);
		}
		Normalize(buf, 0.5011872f); // -6 dBFS agar headroom lega di bawah SFX
		return buf;
	}

	private static void AddKalimbaNote(float[] buf, float startSec, float freq, float durSec, float amp)
	{
		int start = Mathf.RoundToInt(startSec * SampleRate);
		int count = Mathf.RoundToInt(durSec * SampleRate);
		for (int i = 0; i < count; i++)
		{
			int idx = start + i;
			if (idx >= buf.Length) break;
			float t = i / (float)SampleRate;
			float env = SmoothAttack(t, 0.010f) * Mathf.Exp(-t * 3.1f);
			float wave = Mathf.Sin(2f * Mathf.PI * freq * t)
				+ 0.18f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * Mathf.Exp(-t * 7f)
				+ 0.06f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * Mathf.Exp(-t * 13f);
			buf[idx] += wave * env * amp;
		}
	}

	private static void AddPadNote(float[] buf, float startSec, float freq, float durSec, float amp)
	{
		int start = Mathf.RoundToInt(startSec * SampleRate);
		int count = Mathf.RoundToInt(durSec * SampleRate);
		for (int i = 0; i < count; i++)
		{
			int idx = start + i;
			if (idx >= buf.Length) break;
			float t = i / (float)SampleRate;
			float x = t / durSec;
			float env = Mathf.Sin(Mathf.PI * x);
			buf[idx] += Mathf.Sin(2f * Mathf.PI * freq * t) * env * amp;
		}
	}

	private static void AddBellNote(float[] buf, float startSec, float freq, float durSec, float amp)
	{
		int start = Mathf.RoundToInt(startSec * SampleRate);
		int count = Mathf.RoundToInt(durSec * SampleRate);
		for (int i = 0; i < count; i++)
		{
			int idx = start + i;
			if (idx >= buf.Length) break;
			float t = i / (float)SampleRate;
			float env = SmoothAttack(t, 0.012f) * Mathf.Exp(-t * (4.8f / Mathf.Max(0.15f, durSec)));
			float wave = Mathf.Sin(2f * Mathf.PI * freq * t)
				+ 0.24f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * Mathf.Exp(-t * 9f)
				+ 0.08f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * Mathf.Exp(-t * 14f);
			buf[idx] += wave * env * amp;
		}
	}

	private static void AddSoftTone(float[] buf, float startSec, float freq, float durSec, float amp)
	{
		int start = Mathf.RoundToInt(startSec * SampleRate);
		int count = Mathf.RoundToInt(durSec * SampleRate);
		for (int i = 0; i < count; i++)
		{
			int idx = start + i;
			if (idx >= buf.Length) break;
			float t = i / (float)SampleRate;
			float env = SmoothAttack(t, 0.018f) * Mathf.Exp(-t * (3.6f / Mathf.Max(0.12f, durSec)));
			float wave = Mathf.Sin(2f * Mathf.PI * freq * t)
				+ 0.14f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t);
			buf[idx] += wave * env * amp;
		}
	}

	private static float SmoothAttack(float t, float attackSec)
	{
		float x = Mathf.Clamp01(t / Mathf.Max(0.001f, attackSec));
		return x * x * (3f - 2f * x);
	}

	private static void ApplyLowPass(float[] buf, float cutoffHz, int passes)
	{
		float dt = 1f / SampleRate;
		float rc = 1f / (2f * Mathf.PI * cutoffHz);
		float alpha = dt / (rc + dt);

		for (int p = 0; p < passes; p++)
		{
			float y = 0f;
			for (int i = 0; i < buf.Length; i++)
			{
				y += alpha * (buf[i] - y);
				buf[i] = y;
			}
		}
	}

	private static void ApplyFadeEdges(float[] buf, float fadeInSec, float fadeOutSec)
	{
		int fadeIn = Mathf.Min(buf.Length / 2, Mathf.RoundToInt(fadeInSec * SampleRate));
		int fadeOut = Mathf.Min(buf.Length / 2, Mathf.RoundToInt(fadeOutSec * SampleRate));

		for (int i = 0; i < fadeIn; i++)
			buf[i] *= i / (float)Mathf.Max(1, fadeIn);

		for (int i = 0; i < fadeOut; i++)
		{
			int idx = buf.Length - 1 - i;
			buf[idx] *= i / (float)Mathf.Max(1, fadeOut);
		}
	}

	private static void Normalize(float[] buf, float peak)
	{
		float max = 0f;
		for (int i = 0; i < buf.Length; i++)
		{
			float a = Mathf.Abs(buf[i]);
			if (a > max) max = a;
		}
		if (max <= 0.00001f) return;

		float gain = peak / max;
		for (int i = 0; i < buf.Length; i++)
			buf[i] = Mathf.Clamp(buf[i] * gain, -1f, 1f);
	}

	private static void WriteWav(string path, float[] samples)
	{
		int byteCount = samples.Length * 2;
		using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
		using var bw = new BinaryWriter(fs);

		bw.Write(new[] { 'R', 'I', 'F', 'F' });
		bw.Write(36 + byteCount);
		bw.Write(new[] { 'W', 'A', 'V', 'E' });
		bw.Write(new[] { 'f', 'm', 't', ' ' });
		bw.Write(16);
		bw.Write((short)1); // PCM
		bw.Write((short)1); // Mono
		bw.Write(SampleRate);
		bw.Write(SampleRate * 2);
		bw.Write((short)2);
		bw.Write((short)16);
		bw.Write(new[] { 'd', 'a', 't', 'a' });
		bw.Write(byteCount);

		for (int i = 0; i < samples.Length; i++)
		{
			short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), short.MinValue, short.MaxValue);
			bw.Write(pcm);
		}
	}
}
