using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menyembunyikan status bar (jam, baterai, sinyal) dan navigation bar di Android.
/// Singleton DontDestroyOnLoad agar mode fullscreen tetap aktif saat berpindah antar scene
/// (misalnya antara SampleScene dan scene map).
/// </summary>
public class ImmersiveMode : MonoBehaviour
{
	public static ImmersiveMode Instance { get; private set; }

	private bool isPersistentHost;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}

		// Jika komponen ini berbagi GameObject dengan komponen khusus scene (mis. PanelManager),
		// buat host terpisah agar hanya ImmersiveMode yang dibawa antar scene oleh DontDestroyOnLoad.
		if (GetComponent<PanelManager>() != null)
		{
			var host = new GameObject("[ImmersiveMode]");
			host.AddComponent<ImmersiveMode>();
			Destroy(this);
			return;
		}

		Instance = this;
		isPersistentHost = true;

		if (transform.parent != null)
			transform.SetParent(null);

		DontDestroyOnLoad(gameObject);
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDestroy()
	{
		if (isPersistentHost)
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			if (Instance == this) Instance = null;
		}
	}

	private void Start()
	{
		ApplyIfAndroid();
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		ApplyIfAndroid();
	}

	// Bar bisa muncul lagi setelah pemain kembali dari app lain / membuka notifikasi
	private void OnApplicationFocus(bool hasFocus)
	{
		if (hasFocus) ApplyIfAndroid();
	}

	public static void ApplyIfAndroid()
	{
#if UNITY_ANDROID && !UNITY_EDITOR
		Apply();
#endif
	}

#if UNITY_ANDROID && !UNITY_EDITOR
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
