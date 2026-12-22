using UnityEngine;

/// <summary>
/// Menyembunyikan status bar (jam, baterai, sinyal) dan navigation bar di Android.
/// Bar akan muncul sebentar kalau pemain swipe dari tepi layar, lalu hilang lagi otomatis.
/// Pasang di satu GameObject di scene pertama. Hanya berjalan di build Android (tidak di Editor).
/// </summary>
public class ImmersiveMode : MonoBehaviour
{
#if UNITY_ANDROID && !UNITY_EDITOR
	private void Start()
	{
	Apply();
	}

	// Bar bisa muncul lagi setelah pemain kembali dari app lain / membuka notifikasi
	private void OnApplicationFocus(bool hasFocus)
	{
	if (hasFocus) Apply();
	}

	private static void Apply()
	{
	try
	{
	using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
	using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

	activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
	{
	using var window = activity.Call<AndroidJavaObject>("getWindow");
	using var version = new AndroidJavaClass("android.os.Build$VERSION");
	int sdk = version.GetStatic<int>("SDK_INT");

	if (sdk >= 30)
	{
	// Android 11+ : WindowInsetsController
	using var controller = window.Call<AndroidJavaObject>("getInsetsController");
	if (controller == null) return;

	using var insetsType = new AndroidJavaClass("android.view.WindowInsets$Type");
	int systemBars = insetsType.CallStatic<int>("systemBars");

	controller.Call("hide", systemBars);
	// 2 = BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
	controller.Call("setSystemBarsBehavior", 2);
	}
	else
	{
	// Android 10 ke bawah : system UI flags
	using var decorView = window.Call<AndroidJavaObject>("getDecorView");
	int flags = 0x00000004   // FULLSCREEN
	| 0x00000002   // HIDE_NAVIGATION
	| 0x00000100   // LAYOUT_STABLE
	| 0x00000200   // LAYOUT_HIDE_NAVIGATION
	| 0x00000400   // LAYOUT_FULLSCREEN
	| 0x00001000;  // IMMERSIVE_STICKY
	decorView.Call("setSystemUiVisibility", flags);
	}
	}));
	}
	catch (System.Exception e)
	{
	Debug.LogWarning("[ImmersiveMode] Gagal menyembunyikan system bars: " + e.Message);
	}
	}
#endif
}