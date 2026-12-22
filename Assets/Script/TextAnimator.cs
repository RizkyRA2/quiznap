using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Animasi teks per-karakter untuk TextMeshPro (UGUI maupun 3D).
///
/// Gaya muncul : Typewriter, Fade, SlideUp, Pop
/// Efek lanjutan: Wave, Shake, Rainbow (jalan terus setelah teks tampil penuh)
/// Skip        : tap/klik di mana saja → langsung selesai (atau dipercepat dulu)
/// Dialog      : array "lines" – tap saat animasi = skip, tap saat selesai = baris berikutnya
///
/// Semua animasi memakai Time.unscaledDeltaTime, jadi tetap jalan saat game di-pause.
/// Jangan ubah tmp.text secara manual saat animasi berjalan; pakai Play("...").
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class TextAnimator : MonoBehaviour
{
	public enum RevealStyle { Typewriter, Fade, SlideUp, Pop }
	public enum LoopEffect { None, Wave, Shake, Rainbow }
	public enum SkipBehavior { Instant, SpeedUpThenInstant }

	[Header("Reveal")]
	[SerializeField] private RevealStyle revealStyle = RevealStyle.SlideUp;
	[SerializeField] private float charactersPerSecond = 35f;
	[Tooltip("Lama animasi tiap huruf (diabaikan untuk Typewriter).")]
	[SerializeField] private float charEffectDuration = 0.35f;
	[Tooltip("Jarak huruf naik dari bawah (khusus SlideUp), dalam satuan mesh teks.")]
	[SerializeField] private float slideDistance = 18f;
	[SerializeField] private float commaPause = 0.12f;
	[SerializeField] private float sentencePause = 0.30f;

	[Header("Efek setelah muncul")]
	[SerializeField] private LoopEffect loopEffect = LoopEffect.None;
	[SerializeField] private float loopAmplitude = 4f;
	[SerializeField] private float loopFrequency = 6f;

	[Header("Skip")]
	[SerializeField] private bool listenToScreenTap = true;
	[Tooltip("Abaikan tap saat menekan tombol/kontrol UI (Button, Slider, dll) agar tidak bentrok dengan skip teks.")]
	[SerializeField] private bool ignoreTapOverButtons = true;
	[SerializeField] private SkipBehavior skipBehavior = SkipBehavior.Instant;
	[SerializeField] private float skipSpeedMultiplier = 6f;

	[Header("Dialog (opsional)")]
	[SerializeField] private bool playOnEnable = true;
	[SerializeField] private bool advanceLinesOnTap = true;
	[SerializeField, TextArea(2, 5)] private string[] lines;

	[Header("Events")]
	[Tooltip("Dipanggil maks. 1x per frame saat huruf baru muncul. Sambungkan ke suara 'tik'.")]
	public UnityEvent onTypeTick;
	[Tooltip("Dipanggil saat satu teks selesai tampil penuh (bisa dipakai untuk memunculkan ikon ▼).")]
	public UnityEvent onComplete;
	public UnityEvent onAllLinesFinished;

	public bool IsPlaying => playing;

	private TMP_Text tmp;
	private TMP_TextInfo info;
	private TMP_MeshInfo[] cachedMeshInfo;
	private float[] appear;
	private float totalTime;
	private float elapsed;
	private float loopTime;
	private float speed = 1f;
	private int tickIndex;
	private bool playing;
	private bool prepared;

	private int lineIndex = -1;
	private bool allLinesDone;
	private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
	private PointerEventData pointerData;

	private float EffectDuration => revealStyle == RevealStyle.Typewriter ? 0f : charEffectDuration;

	// ───────────────────────── Lifecycle ─────────────────────────

	private void Awake()
	{
		tmp = GetComponent<TMP_Text>();
	}

	private void OnEnable()
	{
		TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);

		if (!playOnEnable) return;
		if (lines != null && lines.Length > 0) StartLines();
		else PlayCurrent();
	}

	private void OnDisable()
	{
		TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
		playing = false;
		prepared = false;
	}

	// Kalau TMP membangun ulang mesh (mis. layout berubah), ambil ulang data aslinya.
	private void OnTextChanged(Object obj)
	{
		if (obj != tmp || !prepared) return;
		info = tmp.textInfo;
		cachedMeshInfo = info.CopyMeshInfoVertexData();
	}

	// ───────────────────────── Public API ─────────────────────────

	/// <summary>Ganti teks lalu animasikan.</summary>
	public void Play(string text)
	{
		if (tmp == null) tmp = GetComponent<TMP_Text>();
		tmp.text = text;
		StartPlayback();
	}

	/// <summary>Animasikan teks yang sudah ada di komponen TMP.</summary>
	public void PlayCurrent()
	{
		if (tmp == null) tmp = GetComponent<TMP_Text>();
		StartPlayback();
	}

	/// <summary>Skip animasi. Dipanggil otomatis saat layar di-tap (jika listenToScreenTap aktif).</summary>
	public void Skip()
	{
		if (!playing) return;
		if (skipBehavior == SkipBehavior.Instant || speed > 1f) CompleteNow();
		else speed = skipSpeedMultiplier;
	}

	/// <summary>Langsung tampilkan semua teks.</summary>
	public void CompleteNow()
	{
		if (!playing) return;
		elapsed = totalTime + EffectDuration;
		tickIndex = info.characterCount; // jangan bunyikan tick beruntun
		ApplyFrame();
		Finish();
	}

	public void StartLines()
	{
		allLinesDone = false;
		lineIndex = -1;
		NextLine();
	}

	public void PlayLines(string[] newLines)
	{
		lines = newLines;
		StartLines();
	}

	public void NextLine()
	{
		if (lines == null || lines.Length == 0) return;

		if (lineIndex >= lines.Length - 1)
		{
			if (!allLinesDone)
			{
				allLinesDone = true;
				onAllLinesFinished?.Invoke();
			}
			return;
		}

		lineIndex++;
		Play(lines[lineIndex]);
	}

	/// <summary>Untuk dihubungkan ke Button full-screen kalau tidak memakai listenToScreenTap.</summary>
	public void OnTap()
	{
		if (playing)
		{
			Skip();
		}
		else if (advanceLinesOnTap && lines != null && lines.Length > 0 && lineIndex >= 0)
		{
			NextLine();
		}
	}

	// ───────────────────────── Playback ─────────────────────────

	private void StartPlayback()
	{
		prepared = false;
		Prepare();

		elapsed = 0f;
		loopTime = 0f;
		tickIndex = 0;
		speed = 1f;
		playing = info.characterCount > 0;

		ApplyFrame(); // huruf yang belum muncul langsung disembunyikan (tidak ada kedipan)

		if (!playing) Finish();
	}

	private void Prepare()
	{
		tmp.ForceMeshUpdate(true);
		info = tmp.textInfo;
		cachedMeshInfo = info.CopyMeshInfoVertexData();

		int count = info.characterCount;
		appear = new float[count];

		float perChar = 1f / Mathf.Max(1f, charactersPerSecond);
		float t = 0f;
		for (int i = 0; i < count; i++)
		{
			appear[i] = t;
			t += perChar + PauseFor(info.characterInfo[i].character);
		}

		totalTime = count > 0 ? appear[count - 1] : 0f;
		prepared = true;
	}

	private float PauseFor(char c)
	{
		switch (c)
		{
		case '.':
		case '!':
		case '?':
		case '…':
			return sentencePause;
		case ',':
		case ';':
		case ':':
			return commaPause;
		case '\n':
			return sentencePause * 0.5f;
		default:
			return 0f;
		}
	}

	private void Finish()
	{
		playing = false;
		speed = 1f;
		onComplete?.Invoke();
	}

	private void Update()
	{
		if (listenToScreenTap && TapThisFrame() && (!ignoreTapOverButtons || !IsPointerOverSelectable())) OnTap();

		if (!prepared) return;
		if (!playing && loopEffect == LoopEffect.None) return;

		float dt = Time.unscaledDeltaTime;
		loopTime += dt;

		bool reachedEnd = false;
		if (playing)
		{
			elapsed += dt * speed;
			FireTicks();

			float end = totalTime + EffectDuration;
			if (elapsed >= end)
			{
				elapsed = end;
				reachedEnd = true;
			}
		}

		ApplyFrame();

		if (reachedEnd) Finish();
	}

	private void FireTicks()
	{
		bool ticked = false;
		int count = info.characterCount;
		while (tickIndex < count && elapsed >= appear[tickIndex])
		{
			if (!ticked && info.characterInfo[tickIndex].isVisible)
			{
				onTypeTick?.Invoke();
				ticked = true;
			}
			tickIndex++;
		}
	}

	// ───────────────────────── Vertex animation ─────────────────────────

	private void ApplyFrame()
	{
		int count = info.characterCount;
		float effectDur = EffectDuration;

		for (int i = 0; i < count; i++)
		{
			TMP_CharacterInfo ci = info.characterInfo[i];
			if (!ci.isVisible) continue;

			// progres animasi huruf ini (0..1)
			float p = effectDur <= 0f
				? (elapsed >= appear[i] ? 1f : 0f)
				: Mathf.Clamp01((elapsed - appear[i]) / effectDur);

			float alpha = 1f;
			float scale = 1f;
			Vector3 offset = Vector3.zero;

			switch (revealStyle)
			{
			case RevealStyle.Typewriter:
			case RevealStyle.Fade:
				alpha = p;
				break;
			case RevealStyle.SlideUp:
				alpha = p;
				offset.y = -(1f - EaseOutCubic(p)) * slideDistance;
				break;
			case RevealStyle.Pop:
				alpha = Mathf.Clamp01(p * 3f);
				scale = EaseOutBack(p);
				break;
			}

			// efek lanjutan hanya untuk huruf yang sudah tampil penuh
			if (p >= 1f)
			{
				switch (loopEffect)
				{
				case LoopEffect.Wave:
					offset.y += Mathf.Sin(loopTime * loopFrequency + i * 0.5f) * loopAmplitude;
					break;
				case LoopEffect.Shake:
					offset.x += (Mathf.PerlinNoise(i * 7.1f, loopTime * 20f) - 0.5f) * 2f * loopAmplitude;
					offset.y += (Mathf.PerlinNoise(i * 3.3f + 50f, loopTime * 20f) - 0.5f) * 2f * loopAmplitude;
					break;
				}
			}

			int m = ci.materialReferenceIndex;
			int v = ci.vertexIndex;

			Vector3[] srcV = cachedMeshInfo[m].vertices;
			Vector3[] dstV = info.meshInfo[m].vertices;
			Vector3 center = (srcV[v] + srcV[v + 2]) * 0.5f;

			for (int j = 0; j < 4; j++)
				dstV[v + j] = center + (srcV[v + j] - center) * scale + offset;

			Color32[] srcC = cachedMeshInfo[m].colors32;
			Color32[] dstC = info.meshInfo[m].colors32;

			Color32 rainbow = default;
			if (loopEffect == LoopEffect.Rainbow)
				rainbow = Color.HSVToRGB(Mathf.Repeat(loopTime * 0.3f + i * 0.04f, 1f), 0.55f, 1f);

			for (int j = 0; j < 4; j++)
			{
				Color32 c = srcC[v + j];
				if (loopEffect == LoopEffect.Rainbow && p >= 1f)
				{
					c.r = rainbow.r;
					c.g = rainbow.g;
					c.b = rainbow.b;
				}
				c.a = (byte)(c.a * alpha);
				dstC[v + j] = c;
			}
		}

		tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
	}

	private static float EaseOutCubic(float t)
	{
		float u = 1f - t;
		return 1f - u * u * u;
	}

	private static float EaseOutBack(float t)
	{
		const float c1 = 1.70158f;
		const float c3 = c1 + 1f;
		float u = t - 1f;
		return 1f + c3 * u * u * u + c1 * u * u;
	}

	// ───────────────────────── Input ─────────────────────────

	private static bool TapThisFrame()
	{
#if ENABLE_INPUT_SYSTEM
		var pointer = UnityEngine.InputSystem.Pointer.current;
		return pointer != null && pointer.press.wasPressedThisFrame;
#else
		return Input.GetMouseButtonDown(0)
		|| (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
#endif
	}

	private bool IsPointerOverSelectable()
	{
		EventSystem es = EventSystem.current;
		if (es == null) return false;

		if (!TryGetPointerPosition(out Vector2 pos)) return false;

		if (pointerData == null) pointerData = new PointerEventData(es);
		pointerData.position = pos;

		uiHits.Clear();
		es.RaycastAll(pointerData, uiHits);

		for (int i = 0; i < uiHits.Count; i++)
		{
			GameObject hit = uiHits[i].gameObject;
			if (hit != null && hit.GetComponentInParent<Selectable>() != null)
				return true;
		}
		return false;
	}

	private static bool TryGetPointerPosition(out Vector2 position)
	{
#if ENABLE_INPUT_SYSTEM
		var pointer = UnityEngine.InputSystem.Pointer.current;
		if (pointer != null)
		{
			position = pointer.position.ReadValue();
			return true;
		}
		position = default;
		return false;
#else
		if (Input.touchCount > 0)
		{
			position = Input.GetTouch(0).position;
			return true;
		}
		position = Input.mousePosition;
		return true;
#endif
	}
}