using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;

/// <summary>
/// Pengelola SFX edukatif untuk quiznap (singleton + DontDestroyOnLoad).
/// Mendukung:
/// - Routing opsional ke AudioMixerGroup (jika diisi)
/// - Variasi pitch/volume halus untuk klik tombol agar tidak terdengar monoton
/// - Mute & volume dengan kurva kuadratik yang disimpan di PlayerPrefs
/// </summary>
[DisallowMultipleComponent]
public class QuizAudioManager : MonoBehaviour
{
	private const string PrefMutedKey = "quiznap_v1_audio_muted";
	private const string PrefVolumeKey = "quiznap_v1_sfx_volume";

	public static QuizAudioManager Instance { get; private set; }

	[Header("Output")]
	[SerializeField] private AudioSource sfxSource;
	[SerializeField] private AudioMixerGroup sfxMixerGroup;
	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.85f;

	[Header("Clips")]
	[SerializeField] private AudioClip buttonClickClip;
	[SerializeField] private AudioClip correctClip;
	[SerializeField] private AudioClip wrongClip;
	[SerializeField] private AudioClip streakClip;
	[SerializeField] private AudioClip quizFinishClip;

	[Header("Variasi SFX Tombol")]
	[SerializeField] private float clickPitchMin = 0.97f;
	[SerializeField] private float clickPitchMax = 1.03f;
	[SerializeField] private float clickVolumeMin = 0.90f;
	[SerializeField] private float clickVolumeMax = 1.00f;

	[Header("Events")]
	[Tooltip("Dipanggil saat status mute berubah (true = muted).")]
	public UnityEvent<bool> onMuteChanged;

	public bool IsMuted { get; private set; }
	public float Volume => sfxVolume;

	private float basePitch = 1f;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		DontDestroyOnLoad(gameObject);

		EnsureAudioSource();
		LoadPreferences();
		ApplyAudioState();
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
	}

	private void EnsureAudioSource()
	{
		if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
		if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

		sfxSource.playOnAwake = false;
		sfxSource.loop = false;
		sfxSource.spatialBlend = 0f;
		if (sfxMixerGroup != null) sfxSource.outputAudioMixerGroup = sfxMixerGroup;
		basePitch = sfxSource.pitch;
	}

	private void LoadPreferences()
	{
		IsMuted = PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
		sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolumeKey, sfxVolume));
	}

	private void ApplyAudioState()
	{
		if (sfxSource == null) return;
		sfxSource.mute = IsMuted;
		sfxSource.volume = EffectiveGain();
	}

	// Kurva kuadratik agar perubahan slider volume terasa merata di telinga manusia
	private float EffectiveGain()
	{
		float clamped = Mathf.Clamp01(sfxVolume);
		return clamped * clamped;
	}

	// ───────────────────────── Playback API ─────────────────────────

	public void PlayButtonClick()
	{
		if (buttonClickClip == null) return;
		float pitch = Random.Range(clickPitchMin, clickPitchMax);
		float volScale = Random.Range(clickVolumeMin, clickVolumeMax);
		PlayClip(buttonClickClip, volScale, pitch);
	}

	public void PlayCorrect() => PlayClip(correctClip, 1f, 1f);

	public void PlayWrong() => PlayClip(wrongClip, 0.9f, 1f);

	public void PlayStreak() => PlayClip(streakClip, 1f, 1f);

	public void PlayQuizFinish() => PlayClip(quizFinishClip, 1f, 1f);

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
		if (clip == null || IsMuted) return;
		EnsureAudioSource();

		float gain = EffectiveGain() * Mathf.Clamp01(volumeScale);
		if (gain <= 0.0001f) return;

		sfxSource.pitch = basePitch * pitch;
		sfxSource.PlayOneShot(clip, gain);
	}

	// ───────────────────────── Settings API ─────────────────────────

	public void ToggleMute() => SetMuted(!IsMuted);

	public void SetMuted(bool muted)
	{
		IsMuted = muted;
		ApplyAudioState();
		PlayerPrefs.SetInt(PrefMutedKey, muted ? 1 : 0);
		PlayerPrefs.Save();
		onMuteChanged?.Invoke(IsMuted);
	}

	public void SetVolume(float slider01)
	{
		sfxVolume = Mathf.Clamp01(slider01);
		ApplyAudioState();
		PlayerPrefs.SetFloat(PrefVolumeKey, sfxVolume);
		PlayerPrefs.Save();
	}
}
