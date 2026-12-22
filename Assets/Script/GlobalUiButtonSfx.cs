using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Memasang listener SFX klik lembut otomatis pada seluruh Button di bawah Canvas ini
/// (termasuk panel yang sedang nonaktif), dengan guard anti-double-play untuk Button
/// yang sudah memakai AnimatedButton dengan playClickSfx = true.
/// </summary>
[DisallowMultipleComponent]
public class GlobalUiButtonSfx : MonoBehaviour
{
	[SerializeField] private bool includeInactive = true;

	private readonly HashSet<Button> boundButtons = new HashSet<Button>();

	private void Awake()
	{
		BindAllButtons();
	}

	private void OnDestroy()
	{
		foreach (Button btn in boundButtons)
		{
			if (btn != null)
				btn.onClick.RemoveListener(HandleAnyButtonClick);
		}
		boundButtons.Clear();
	}

	public void BindAllButtons()
	{
		Button[] buttons = GetComponentsInChildren<Button>(includeInactive);
		for (int i = 0; i < buttons.Length; i++)
		{
			Button btn = buttons[i];
			if (btn == null || boundButtons.Contains(btn)) continue;

			// Guard anti-double-play: AnimatedButton aktif dengan playClickSfx sudah memutar SFX klik
			if (btn.TryGetComponent(out AnimatedButton ab) && ab.enabled && ab.PlayClickSfx)
				continue;

			btn.onClick.AddListener(HandleAnyButtonClick);
			boundButtons.Add(btn);
		}
	}

	private static void HandleAnyButtonClick()
	{
		QuizAudioManager.Instance?.PlayButtonClick();
	}
}
