using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Mengelola tumpukan panel dan tombol Back (Android back / Escape).
/// Hubungkan dari Inspector, contoh:
///   Tombol Setting  → OnClick → PanelManager.Open → drag SettingsPanel
///   Tombol Close    → OnClick → PanelManager.Close → drag SettingsPanel
/// </summary>
public class PanelManager : MonoBehaviour
{
	public static PanelManager Instance { get; private set; }

	[Tooltip("Dipanggil saat Back ditekan tapi tidak ada panel terbuka (mis. munculkan dialog keluar).")]
	public UnityEvent onBackWithNoPanel;

	private readonly List<UIPanel> stack = new List<UIPanel>();

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;
	}

	public void Open(UIPanel panel)
	{
		if (panel == null) return;
		stack.RemoveAll(p => p == panel);
		stack.Add(panel);
		panel.Show();
	}

	public void Close(UIPanel panel)
	{
		if (panel == null) return;
		stack.Remove(panel);
		panel.Hide();
	}

	public void CloseAll()
	{
		for (int i = stack.Count - 1; i >= 0; i--)
			stack[i].Hide();
		stack.Clear();
	}

	/// <returns>true jika Back sudah ditangani panel.</returns>
	public bool Back()
	{
		for (int i = stack.Count - 1; i >= 0; i--)
		{
			UIPanel p = stack[i];
			if (!p.IsOpen) { stack.RemoveAt(i); continue; }
			if (!p.CloseOnBack) return true; // panel ini menahan Back

			stack.RemoveAt(i);
			p.Hide();
			return true;
		}
		return false;
	}

	private void Update()
	{
		if (!BackPressed()) return;
		if (!Back()) onBackWithNoPanel?.Invoke();
	}

	private static bool BackPressed()
	{
#if ENABLE_INPUT_SYSTEM
		var kb = UnityEngine.InputSystem.Keyboard.current;
		return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
		return Input.GetKeyDown(KeyCode.Escape);
#endif
	}
}