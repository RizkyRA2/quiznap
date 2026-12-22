using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek juice 2D ringan khusus UI mobile Android (object-pooled, zero-GC saat burst, LeanTween unscaled time):
/// - Confetti/bintang burst UI (12–18 Image kecil)
/// - Micro-shake halus pada panel soal saat jawaban salah
/// - Punch scale dengan cache baseScale agar tidak pernah drift
/// </summary>
[DisallowMultipleComponent]
public class QuizJuiceEffects : MonoBehaviour
{
	[Header("Confetti UI Pool")]
	[SerializeField] private RectTransform confettiContainer;
	[SerializeField] private int poolSize = 18;
	[SerializeField] private float pieceSize = 22f;
	[SerializeField] private Color[] confettiColors =
	{
		new Color(1.00f, 0.82f, 0.22f), // emas hangat
		new Color(0.28f, 0.78f, 0.48f), // hijau lembut
		new Color(0.32f, 0.68f, 0.96f), // biru langit
		new Color(0.98f, 0.56f, 0.32f), // oranye ceria
		new Color(0.96f, 0.92f, 0.72f), // krem lembut
	};

	private readonly List<RectTransform> pool = new List<RectTransform>();
	private readonly List<Image> poolImages = new List<Image>();
	private readonly List<bool> inUse = new List<bool>();
	private readonly Dictionary<RectTransform, Vector2> restPositions = new Dictionary<RectTransform, Vector2>();
	private readonly Dictionary<Transform, Vector3> restScales = new Dictionary<Transform, Vector3>();
	private Sprite starSprite;
	private bool poolReady;

	private void Awake()
	{
		EnsurePool();
	}

	private void OnDisable()
	{
		// Kembalikan semua panel shake ke posisi semula
		foreach (var kv in restPositions)
		{
			if (kv.Key != null)
			{
				LeanTween.cancel(kv.Key.gameObject);
				kv.Key.anchoredPosition = kv.Value;
			}
		}

		// Kembalikan semua partikel pool ke nonaktif
		for (int i = 0; i < pool.Count; i++)
		{
			if (pool[i] != null)
			{
				LeanTween.cancel(pool[i].gameObject);
				pool[i].gameObject.SetActive(false);
			}
			inUse[i] = false;
		}
	}

	private void OnDestroy()
	{
		if (starSprite != null)
		{
			if (starSprite.texture != null) Destroy(starSprite.texture);
			Destroy(starSprite);
		}
	}

	private void EnsurePool()
	{
		if (poolReady) return;
		poolReady = true;

		if (confettiContainer == null)
		{
			var go = new GameObject("ConfettiOverlay", typeof(RectTransform));
			var rt = go.GetComponent<RectTransform>();
			rt.SetParent(transform, false);
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;
			rt.SetAsLastSibling();
			confettiContainer = rt;
		}

		if (starSprite == null) starSprite = CreateSoftDiamondSprite();

		for (int i = 0; i < Mathf.Max(8, poolSize); i++)
		{
			var pieceGo = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
			var rt = pieceGo.GetComponent<RectTransform>();
			rt.SetParent(confettiContainer, false);
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.sizeDelta = new Vector2(pieceSize, pieceSize);

			var img = pieceGo.GetComponent<Image>();
			img.sprite = starSprite;
			img.raycastTarget = false;
			pieceGo.SetActive(false);

			pool.Add(rt);
			poolImages.Add(img);
			inUse.Add(false);
		}
	}

	// Buat sprite bintang/belah ketupat lembut 32x32 sekali saja tanpa butuh aset eksternal
	private static Sprite CreateSoftDiamondSprite()
	{
		const int size = 32;
		var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
		{
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp
		};

		float half = (size - 1) * 0.5f;
		var pixels = new Color[size * size];
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				float dx = Mathf.Abs(x - half) / half;
				float dy = Mathf.Abs(y - half) / half;
				// Bentuk bintang 4 sudut lembut
				float dist = Mathf.Pow(dx, 0.72f) + Mathf.Pow(dy, 0.72f);
				float alpha = Mathf.Clamp01((1.0f - dist) * 4.5f);
				pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
			}
		}

		tex.SetPixels(pixels);
		tex.Apply(false, true);
		return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
	}

	// ───────────────────────── Public API ─────────────────────────

	public void PlayConfettiBurst(Vector2 anchoredOrigin, int count = 16)
	{
		if (!isActiveAndEnabled) return;
		EnsurePool();
		confettiContainer.SetAsLastSibling();

		int spawned = 0;
		for (int i = 0; i < pool.Count && spawned < count; i++)
		{
			if (inUse[i]) continue;

			inUse[i] = true;
			RectTransform rt = pool[i];
			Image img = poolImages[i];
			int idx = i;

			float angleDeg = Random.Range(35f, 145f);
			float rad = angleDeg * Mathf.Deg2Rad;
			float speed = Random.Range(220f, 440f);
			float endX = anchoredOrigin.x + Mathf.Cos(rad) * speed;
			float peakY = anchoredOrigin.y + Mathf.Sin(rad) * speed * 0.72f;
			float fallY = peakY - Random.Range(260f, 420f);
			float dur = Random.Range(0.75f, 1.15f);
			float spin = Random.Range(-320f, 320f);
			float scale = Random.Range(0.75f, 1.25f);

			Color c = confettiColors != null && confettiColors.Length > 0
				? confettiColors[Random.Range(0, confettiColors.Length)]
				: Color.white;
			c.a = 1f;
			img.color = c;

			rt.anchoredPosition = anchoredOrigin;
			rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
			rt.localScale = Vector3.one * scale;
			rt.gameObject.SetActive(true);

			LeanTween.cancel(rt.gameObject);
			LeanTween.value(rt.gameObject, (float t) =>
				{
					if (rt == null) return;
					// Kurva parabolik ringan: naik cepat lalu jatuh lembut
					float x = Mathf.Lerp(anchoredOrigin.x, endX, 1f - (1f - t) * (1f - t));
					float y = t < 0.35f
						? Mathf.Lerp(anchoredOrigin.y, peakY, Mathf.Sin((t / 0.35f) * Mathf.PI * 0.5f))
						: Mathf.Lerp(peakY, fallY, ((t - 0.35f) / 0.65f) * ((t - 0.35f) / 0.65f));
					rt.anchoredPosition = new Vector2(x, y);
					rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);

					if (t > 0.6f)
					{
						Color fade = c;
						fade.a = Mathf.Clamp01(1f - (t - 0.6f) / 0.4f);
						img.color = fade;
					}
				}, 0f, 1f, dur)
				.setIgnoreTimeScale(true)
				.setOnComplete(() =>
				{
					if (rt != null) rt.gameObject.SetActive(false);
					inUse[idx] = false;
				});

			spawned++;
		}
	}

	public void PlayPanelShake(RectTransform target, float amplitude = 8f, float duration = 0.25f)
	{
		if (target == null || !isActiveAndEnabled) return;

		if (!restPositions.TryGetValue(target, out Vector2 rest))
		{
			rest = target.anchoredPosition;
			restPositions[target] = rest;
		}

		LeanTween.cancel(target.gameObject);
		target.anchoredPosition = rest;

		LeanTween.value(target.gameObject, (float t) =>
			{
				if (target == null) return;
				float decay = 1f - t;
				float offset = Mathf.Sin(t * Mathf.PI * 6f) * amplitude * decay;
				target.anchoredPosition = rest + new Vector2(offset, 0f);
			}, 0f, 1f, duration)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				if (target != null) target.anchoredPosition = rest;
			});
	}

	public void PlayPunchScale(Transform target, float scaleMultiplier = 1.2f, float duration = 0.22f)
	{
		if (target == null || !isActiveAndEnabled) return;

		if (!restScales.TryGetValue(target, out Vector3 baseScale))
		{
			baseScale = target.localScale;
			restScales[target] = baseScale;
		}

		LeanTween.cancel(target.gameObject);
		target.localScale = baseScale * scaleMultiplier;
		LeanTween.scale(target.gameObject, baseScale, duration)
			.setEase(LeanTweenType.easeOutBack)
			.setIgnoreTimeScale(true)
			.setOnComplete(() =>
			{
				if (target != null) target.localScale = baseScale;
			});
	}
}
