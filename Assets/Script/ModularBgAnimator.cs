using UnityEngine;

/// <summary>
/// Animasi ambient ringan berbasis LeanTween untuk layer background modular:
/// - Dahan & lentera bergoyang pelan (±2.5°, loop ping-pong)
/// - Karakter Kahfi bernapas halus (scale Y 1.0 → 1.02, loop ping-pong)
/// Semua tween memakai unscaled time dan otomatis dihentikan/direset di OnDisable.
/// </summary>
[DisallowMultipleComponent]
public class ModularBgAnimator : MonoBehaviour
{
	[Header("Dahan / Lentera")]
	[SerializeField] private Transform[] swayingBranches;
	[SerializeField] private float swayAngle = 2.5f;
	[SerializeField] private float swayDuration = 3.2f;

	[Header("Karakter Idle (opsional)")]
	[SerializeField] private Transform breathingCharacter;
	[SerializeField] private float breathScaleY = 1.02f;
	[SerializeField] private float breathDuration = 2.4f;

	private Quaternion[] branchBaseRots;
	private Vector3 charBaseScale = Vector3.one;
	private bool cached;

	private void Awake()
	{
		CacheRestStates();
	}

	private void OnEnable()
	{
		CacheRestStates();
		StartAmbient();
	}

	private void OnDisable()
	{
		StopAndReset();
	}

	public void Configure(Transform[] branches, Transform character = null)
	{
		StopAndReset();
		swayingBranches = branches;
		breathingCharacter = character;
		cached = false;
		CacheRestStates();
		if (isActiveAndEnabled) StartAmbient();
	}

	private void CacheRestStates()
	{
		if (cached) return;
		cached = true;

		int count = swayingBranches != null ? swayingBranches.Length : 0;
		branchBaseRots = new Quaternion[count];
		for (int i = 0; i < count; i++)
			branchBaseRots[i] = swayingBranches[i] != null ? swayingBranches[i].localRotation : Quaternion.identity;

		if (breathingCharacter != null)
			charBaseScale = breathingCharacter.localScale;
	}

	private void StartAmbient()
	{
		if (swayingBranches != null)
		{
			for (int i = 0; i < swayingBranches.Length; i++)
			{
				Transform branch = swayingBranches[i];
				if (branch == null) continue;

				int idx = i;
				float sign = (i % 2 == 0) ? 1f : -1f;
				float delay = i * 0.45f;
				Quaternion baseRot = branchBaseRots[idx];

				LeanTween.cancel(branch.gameObject);
				branch.localRotation = baseRot * Quaternion.Euler(0f, 0f, -swayAngle * sign);
				LeanTween.value(branch.gameObject, (float angle) =>
					{
						if (branch != null)
							branch.localRotation = baseRot * Quaternion.Euler(0f, 0f, angle);
					}, -swayAngle * sign, swayAngle * sign, swayDuration)
					.setDelay(delay)
					.setEase(LeanTweenType.easeInOutSine)
					.setLoopPingPong()
					.setIgnoreTimeScale(true);
			}
		}

		if (breathingCharacter != null)
		{
			LeanTween.cancel(breathingCharacter.gameObject);
			breathingCharacter.localScale = charBaseScale;
			Vector3 targetScale = new Vector3(charBaseScale.x, charBaseScale.y * breathScaleY, charBaseScale.z);

			LeanTween.scale(breathingCharacter.gameObject, targetScale, breathDuration)
				.setEase(LeanTweenType.easeInOutSine)
				.setLoopPingPong()
				.setIgnoreTimeScale(true);
		}
	}

	private void StopAndReset()
	{
		if (swayingBranches != null && branchBaseRots != null)
		{
			for (int i = 0; i < swayingBranches.Length; i++)
			{
				if (swayingBranches[i] == null) continue;
				LeanTween.cancel(swayingBranches[i].gameObject);
				if (i < branchBaseRots.Length)
					swayingBranches[i].localRotation = branchBaseRots[i];
			}
		}

		if (breathingCharacter != null)
		{
			LeanTween.cancel(breathingCharacter.gameObject);
			breathingCharacter.localScale = charBaseScale;
		}
	}
}
