using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pengontrol dialog konfirmasi keluar untuk tombol Back Android.
/// Hubungkan PanelManager.onBackWithNoPanel → AndroidExitController.ShowExitDialog.
/// </summary>
public class AndroidExitController : MonoBehaviour
{
	[Header("Dialog Konfirmasi")]
	[SerializeField] private UIPanel exitConfirmPanel;
	[SerializeField] private TMP_Text messageText;
	[SerializeField] private string confirmMessage = "Yakin ingin keluar dari aplikasi?";

	[Header("Tombol (opsional — bisa juga dihubungkan manual di Inspector)")]
	[SerializeField] private Button cancelButton;
	[SerializeField] private Button confirmExitButton;
	[SerializeField] private bool focusCancelOnOpen = true;

	private void Awake()
	{
		if (cancelButton != null) cancelButton.onClick.AddListener(CancelExit);
		if (confirmExitButton != null) confirmExitButton.onClick.AddListener(ConfirmExit);
	}

	private void OnDestroy()
	{
		if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelExit);
		if (confirmExitButton != null) confirmExitButton.onClick.RemoveListener(ConfirmExit);
	}

	/// <summary>Dipanggil oleh PanelManager.onBackWithNoPanel.</summary>
	public void ShowExitDialog()
	{
		if (exitConfirmPanel == null)
		{
			Debug.LogWarning("[AndroidExitController] exitConfirmPanel belum diisi.", this);
			return;
		}

		if (exitConfirmPanel.IsOpen)
		{
			CancelExit();
			return;
		}

		if (messageText != null && !string.IsNullOrWhiteSpace(confirmMessage))
			messageText.text = confirmMessage;

		if (PanelManager.Instance != null)
			PanelManager.Instance.Open(exitConfirmPanel);
		else
			exitConfirmPanel.Show();

		if (focusCancelOnOpen && cancelButton != null && EventSystem.current != null)
			EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
	}

	public void CancelExit()
	{
		if (exitConfirmPanel == null) return;

		if (PanelManager.Instance != null)
			PanelManager.Instance.Close(exitConfirmPanel);
		else
			exitConfirmPanel.Hide();
	}

	public void ConfirmExit()
	{
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}
}
