using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;

/// <summary>
/// Pengelola BGM dan SFX edukatif untuk quiznap (singleton + DontDestroyOnLoad).
/// Mendukung:
/// - BGM loop lembut dengan ducking otomatis saat SFX penting (Benar/Salah/Selesai) berbunyi
/// - Routing opsional ke AudioMixerGroup (BGM & SFX)
/// - Variasi pitch/volume halus untuk klik tombol agar tidak monoton
/// - Mute & volume terpisah untuk BGM dan SFX (tersimpan di PlayerPrefs)
/// </summary>
[DisallowMultipleComponent]
public class QuizAudioManager : MonoBehaviour
{
	private const string PrefMutedKey = "quiznap_v1_audio_muted";
	private const string PrefVolumeKey = "quiznap_v1_sfx_volume";
	private const string PrefBgmMutedKey = "quiznap_v1_bgm_muted";
	private const string PrefBgmVolumeKey = "quiznap_v1_bgm_volume";

	public static QuizAudioManager Instance { get; private set; }

	[Header("SFX Output")]
	[SerializeField] private AudioSource sfxSource;
	[SerializeField] private AudioMixerGroup sfxMixerGroup;
	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.85f;

	[Header("BGM Output")]
	[SerializeField] private AudioSource bgmSource;
	[SerializeField] private AudioMixerGroup bgmMixerGroup;
	[SerializeField] private AudioClip bgmClip;
	[Range(0f, 1f)]
	[SerializeField] private float bgmVolume = 0.22f;
	[Range(0f, 1f)]
	[SerializeField] private float bgmDuckVolume = 0.10f;
	[SerializeField] private bool autoPlayBgm = true;

	[Header("SFX Clips")]
	[SerializeField] private AudioClip buttonClickClip;
	[SerializeField] private AudioClip correctClip;
	[SerializeField] private AudioClip wrongClip;
	[SerializeField] private AudioClip streakClip;
	[SerializeField] private AudioClip quizFinishClip;
	[SerializeField] private AudioClip panelOpenClip;
	[SerializeField] private AudioClip pageSwipeClip;

	[Header("Variasi SFX Tombol")]
	[SerializeField] private float clickPitchMin = 0.97f;
	[SerializeField] private float clickPitchMax = 1.03f;
	[SerializeField] private float clickVolumeMin = 0.90f;
	[SerializeField] private float clickVolumeMax = 1.00f;

	[Header("Events")]
	[Tooltip("Dipanggil saat status mute SFX berubah (true = muted).")]
	public UnityEvent<bool> onMuteChanged;
	[Tooltip("Dipanggil saat status mute BGM berubah (true = muted).")]
	public UnityEvent<bool> onBgmMuteChanged;

	public bool IsMuted => isSfxMuted;
	public bool IsSfxMuted => isSfxMuted;
	public bool IsBgmMuted => isBgmMuted;
	public float Volume => sfxVolume;
	public float BgmVolume => bgmVolume;

	private bool isSfxMuted;
	private bool isBgmMuted;
	private float basePitch = 1f;
	private float duckFactor = 1f;
	private Coroutine duckCoroutine;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		DontDestroyOnLoad(gameObject);

		EnsureAudioSources();
		LoadPreferences();
		ApplyAudioState();
	}

	private void Start()
	{
		if (autoPlayBgm) PlayBgm();
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
	}

	private void EnsureAudioSources()
	{
		if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
		if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

		sfxSource.playOnAwake = false;
		sfxSource.loop = false;
		sfxSource.spatialBlend = 0f;
		if (sfxMixerGroup != null) sfxSource.outputAudioMixerGroup = sfxMixerGroup;
		basePitch = sfxSource.pitch;

		if (bgmSource == null)
		{
			var sources = GetComponents<AudioSource>();
			if (sources.Length > 1)
			{
				bgmSource = sources[0] == sfxSource ? sources[1] : sources[0];
			}
			else
			{
				bgmSource = gameObject.AddComponent<AudioSource>();
			}
		}

		bgmSource.playOnAwake = false;
		bgmSource.loop = true;
		bgmSource.spatialBlend = 0f;
		if (bgmMixerGroup != null) bgmSource.outputAudioMixerGroup = bgmMixerGroup;
		if (bgmClip != null && bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
	}

	private void LoadPreferences()
	{
		isSfxMuted = PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
		sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolumeKey, sfxVolume));
		isBgmMuted = PlayerPrefs.GetInt(PrefBgmMutedKey, 0) == 1;
		bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolumeKey, bgmVolume));
	}

	private void ApplyAudioState()
	{
		if (sfxSource != null)
		{
			sfxSource.mute = isSfxMuted;
			sfxSource.volume = EffectiveSfxGain();
		}

		if (bgmSource != null)
		{
			bgmSource.mute = isBgmMuted;
			bgmSource.volume = EffectiveBgmGain() * duckFactor;
		}
	}

	private float EffectiveSfxGain()
	{
		float clamped = Mathf.Clamp01(sfxVolume);
		return clamped * clamped;
	}

	private float EffectiveBgmGain()
	{
		return Mathf.Clamp01(bgmVolume);
	}

	// ───────────────────────── BGM API ─────────────────────────

	public void PlayBgm()
	{
		EnsureAudioSources();
		if (bgmClip == null || bgmSource == null) return;
		if (bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
		bgmSource.loop = true;
		ApplyAudioState();
		if (!bgmSource.isPlaying) bgmSource.Play();
	}

	public void StopBgm()
	{
		if (bgmSource != null && bgmSource.isPlaying) bgmSource.Stop();
	}

	private void TriggerDuck(float holdSeconds)
	{
		if (bgmSource == null || isBgmMuted || bgmVolume <= 0.001f) return;

		float targetRatio = Mathf.Clamp01(bgmDuckVolume / Mathf.Max(0.01f, bgmVolume));
		if (duckCoroutine != null) StopCoroutine(duckCoroutine);
		duckCoroutine = StartCoroutine(DuckRoutine(targetRatio, holdSeconds));
	}

	private IEnumerator DuckRoutine(float targetRatio, float holdSeconds)
	{
		// Turun halus (attack ~0.08s)
		float start = duckFactor;
		const float attack = 0.08f;
		float t = 0f;
		while (t < attack)
		{
			t += Time.unscaledDeltaTime;
			duckFactor = Mathf.Lerp(start, targetRatio, Mathf.Clamp01(t / attack));
			ApplyAudioState();
			yield return null;
		}
		duckFactor = targetRatio;
		ApplyAudioState();

		yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, holdSeconds));

		// Naik kembali halus (release ~0.40s)
		const float release = 0.40f;
		t = 0f;
		while (t < release)
		{
			t += Time.unscaledDeltaTime;
			duckFactor = Mathf.Lerp(targetRatio, 1f, Mathf.Clamp01(t / release));
			ApplyAudioState();
			yield return null;
		}
		duckFactor = 1f;
		ApplyAudioState();
		duckCoroutine = null;
	}

	// ───────────────────────── SFX Playback API ─────────────────────────

	public void PlayButtonClick()
	{
		if (buttonClickClip == null) return;
		float pitch = Random.Range(clickPitchMin, clickPitchMax);
		float volScale = Random.Range(clickVolumeMin, clickVolumeMax);
		PlayClip(buttonClickClip, volScale, pitch);
	}

	public void PlayCorrect()
	{
		TriggerDuck(0.45f);
		PlayClip(correctClip, 1f, 1f);
	}

	public void PlayWrong()
	{
		TriggerDuck(0.40f);
		PlayClip(wrongClip, 0.9f, 1f);
	}

	public void PlayStreak()
	{
		TriggerDuck(0.50f);
		PlayClip(streakClip, 1f, 1f);
	}

	public void PlayQuizFinish()
	{
		TriggerDuck(1.05f);
		PlayClip(quizFinishClip, 1f, 1f);
	}

	public void PlayPanelOpen()
	{
		PlayClip(panelOpenClip, 0.85f, Random.Range(0.97f, 1.03f));
	}

	public void PlayPageSwipe()
	{
		PlayClip(pageSwipeClip, 0.85f, Random.Range(0.96f, 1.04f));
	}

	/// <summary>Cocok disambungkan langsung ke QuizManager.onAnswered (bool).</summary>
	public void PlayAnswerFeedback(bool isCorrect)
	{
		if (isCorrect) PlayCorrect();
		else PlayWrong();
	}

	/// <summary>Cocok disambungkan langsung ke QuizManager.onFinished (int, int).</summary>
	public void PlayQuizFinish(int score, int total) => PlayQuizFinish();

	private void PlayClip(AudioClip clip, float volumeScale, float pitch)
	{
		if (clip == null || isSfxMuted) return;
		EnsureAudioSources();

		float gain = EffectiveSfxGain() * Mathf.Clamp01(volumeScale);
		if (gain <= 0.0001f) return;

		sfxSource.pitch = basePitch * pitch;
		sfxSource.PlayOneShot(clip, gain);
	}

	// ───────────────────────── Settings API ─────────────────────────

	public void ToggleMute() => ToggleSfxMute();

	public void SetMuted(bool muted) => SetSfxMuted(muted);

	public void SetVolume(float slider01) => SetSfxVolume(slider01);

	public void ToggleSfxMute() => SetSfxMuted(!isSfxMuted);

	public void SetSfxMuted(bool muted)
	{
		isSfxMuted = muted;
		ApplyAudioState();
		PlayerPrefs.SetInt(PrefMutedKey, muted ? 1 : 0);
		PlayerPrefs.Save();
		onMuteChanged?.Invoke(isSfxMuted);
	}

	public void SetSfxVolume(float slider01)
	{
		sfxVolume = Mathf.Clamp01(slider01);
		ApplyAudioState();
		PlayerPrefs.SetFloat(PrefVolumeKey, sfxVolume);
		PlayerPrefs.Save();
	}

	public void ToggleBgmMute() => SetBgmMuted(!isBgmMuted);

	public void SetBgmMuted(bool muted)
	{
		isBgmMuted = muted;
		ApplyAudioState();
		PlayerPrefs.SetInt(PrefBgmMutedKey, muted ? 1 : 0);
		PlayerPrefs.Save();
		onBgmMuteChanged?.Invoke(isBgmMuted);
	}

	public void SetBgmVolume(float slider01)
	{
		bgmVolume = Mathf.Clamp01(slider01);
		ApplyAudioState();
		PlayerPrefs.SetFloat(PrefBgmVolumeKey, bgmVolume);
		PlayerPrefs.Save();
	}
}
