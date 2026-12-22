using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menyusun background modular anti-melar HANYA di Assets/Scenes/SampleScene.unity
/// tanpa menghapus panel, tombol, alur kuis, audio, atau mengubah EditorBuildSettings.
///
/// Jalankan lewat menu: Tools → Quiznap → Apply ModularBG to SampleScene
/// </summary>
public static class ApplyModularBgTool
{
	private const string ModularBgDir = "Assets/ASSET/ModularBG";
	private const string PrefabPath = "Assets/Prefabs/ModularBgLayer.prefab";
	private const string ScenePath = "Assets/Scenes/SampleScene.unity";

	[MenuItem("Tools/Quiznap/Apply ModularBG to SampleScene")]
	public static void ApplyAll()
	{
		ConfigureModularBgSprites();
		EnsureFolder("Assets", "Prefabs");

		GameObject bgPrefab = BuildModularBgPrefab();
		ApplyToSampleScene(bgPrefab);

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log("[ApplyModularBgTool] ModularBgLayer.prefab dibuat & dipasang rapi di SampleScene.unity (MenuAwal & MainMenu).");
	}

	private static void ConfigureModularBgSprites()
	{
		string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ModularBgDir });
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;

			bool changed = false;
			if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
			if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
			if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
			if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }

			var android = ti.GetPlatformTextureSettings("Android");
			int maxSz = path.Contains("BG_Sky_Hills_Clean") ? 2048 : 1024;
			if (!android.overridden || android.maxTextureSize != maxSz || android.format != TextureImporterFormat.ASTC_6x6)
			{
				android.overridden = true;
				android.maxTextureSize = maxSz;
				android.format = TextureImporterFormat.ASTC_6x6;
				android.textureCompression = TextureImporterCompression.Compressed;
				android.compressionQuality = 50;
				ti.SetPlatformTextureSettings(android);
				changed = true;
			}

			if (changed) ti.SaveAndReimport();
		}
	}

	private static GameObject BuildModularBgPrefab()
	{
		var root = new GameObject("ModularBgLayer", typeof(RectTransform), typeof(ModularBgAnimator));
		var rootRt = root.GetComponent<RectTransform>();
		StretchFull(rootRt);

		Sprite skySprite = LoadSprite($"{ModularBgDir}/BG_Sky_Hills_Clean.png");
		Sprite mosqueSprite = LoadSprite($"{ModularBgDir}/Prop_Mosque_Side.png");
		Sprite bushSprite = LoadSprite($"{ModularBgDir}/Prop_Bush_Flowers.png");
		Sprite branchSprite = LoadSprite($"{ModularBgDir}/Prop_Branch_Lanterns_TopLeft.png");

		// 1. Sky + Hills (stretch penuh + AspectRatioFitter EnvelopeParent)
		var sky = CreateImage("BG_Sky_Hills_Clean", rootRt, skySprite);
		StretchFull(sky.rectTransform);
		var fitter = sky.gameObject.AddComponent<AspectRatioFitter>();
		fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		fitter.aspectRatio = skySprite != null ? skySprite.rect.width / Mathf.Max(1f, skySprite.rect.height) : (1493f / 640f);

		// 2. Masjid kiri & kanan (mirror Scale X = -1)
		var mosqueL = CreateImage("Mosque_Left", rootRt, mosqueSprite);
		mosqueL.preserveAspect = true;
		SetAnchor(mosqueL.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-40f, -20f), new Vector2(560f, 420f));

		var mosqueR = CreateImage("Mosque_Right", rootRt, mosqueSprite);
		mosqueR.preserveAspect = true;
		SetAnchor(mosqueR.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(40f, -20f), new Vector2(560f, 420f));
		mosqueR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

		// 3. Semak bunga kiri & kanan (mirror Scale X = -1)
		var bushL = CreateImage("Bush_Left", rootRt, bushSprite);
		bushL.preserveAspect = true;
		SetAnchor(bushL.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-60f, -45f), new Vector2(430f, 322f));

		var bushR = CreateImage("Bush_Right", rootRt, bushSprite);
		bushR.preserveAspect = true;
		SetAnchor(bushR.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(60f, -45f), new Vector2(430f, 322f));
		bushR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

		// 4. Dahan & lentera kiri atas & kanan atas (mirror Scale X = -1)
		var branchL = CreateImage("Branch_Lanterns_Left", rootRt, branchSprite);
		branchL.preserveAspect = true;
		SetAnchor(branchL.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-20f, 20f), new Vector2(410f, 410f));

		var branchR = CreateImage("Branch_Lanterns_Right", rootRt, branchSprite);
		branchR.preserveAspect = true;
		SetAnchor(branchR.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, 20f), new Vector2(410f, 410f));
		branchR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

		var animator = root.GetComponent<ModularBgAnimator>();
		SetSerializedObjectArray(animator, "swayingBranches", new Object[] { branchL.transform, branchR.transform });

		GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
		Object.DestroyImmediate(root);
		return saved;
	}

	private static void ApplyToSampleScene(GameObject bgPrefab)
	{
		var scene = EditorSceneManager.GetActiveScene();
		if (scene.path != ScenePath)
			scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

		// Pastikan CanvasScaler landscape konsisten (1920x1080, Match = 1.0)
		var mainCanvas = GameObject.Find("Main Canvas");
		if (mainCanvas == null)
		{
			Debug.LogError("[ApplyModularBgTool] 'Main Canvas' tidak ditemukan di SampleScene.unity!");
			return;
		}

		// 1. MenuAwal: ModularBgLayer di belakang + Char_Kahfi_Welcome di kanan bawah
		Transform menuAwal = mainCanvas.transform.Find("MenuAwal");
		if (menuAwal != null)
		{
			// Matikan background gambar datar lama (back gorund depan.png) tanpa menghapus GameObject
			if (menuAwal.TryGetComponent(out Image oldBg))
				oldBg.enabled = false;

			RemoveExistingChild(menuAwal, "ModularBgLayer");
			RemoveExistingChild(menuAwal, "Char_Kahfi_Welcome");

			var bgInst = (GameObject)PrefabUtility.InstantiatePrefab(bgPrefab, menuAwal);
			bgInst.transform.SetSiblingIndex(0);

			var kahfi = CreateImage("Char_Kahfi_Welcome", (RectTransform)menuAwal, LoadSprite($"{ModularBgDir}/Char_Kahfi_Welcome.png"));
			kahfi.preserveAspect = true;
			SetAnchor(kahfi.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, -15f), new Vector2(510f, 680f));
			kahfi.transform.SetSiblingIndex(1); // tepat di atas ModularBgLayer, di belakang tombol

			if (bgInst.TryGetComponent(out ModularBgAnimator anim))
				SetSerializedRef(anim, "breathingCharacter", kahfi.transform);
		}
		else
		{
			Debug.LogWarning("[ApplyModularBgTool] Panel 'MenuAwal' tidak ditemukan.");
		}

		// 2. MainMenu: ModularBgLayer di belakang + Prop_WoodSign_Double di tengah belakang tombol
		Transform mainMenu = mainCanvas.transform.Find("MainMenu");
		if (mainMenu != null)
		{
			// Bersihkan background datar lama (slide main menu.png) pada child 'Image' tanpa menghapus tombol di dalamnya
			Transform imgChild = mainMenu.Find("Image");
			if (imgChild != null && imgChild.TryGetComponent(out Image oldSlideBg))
				oldSlideBg.enabled = false;

			RemoveExistingChild(mainMenu, "ModularBgLayer");
			RemoveExistingChild(mainMenu, "Prop_WoodSign_Double");

			var bgInst = (GameObject)PrefabUtility.InstantiatePrefab(bgPrefab, mainMenu);
			bgInst.transform.SetSiblingIndex(0);

			// Tempatkan Prop_WoodSign_Double tepat di belakang kelompok tombol menu utama
			var woodParent = (RectTransform)(imgChild != null ? imgChild : mainMenu);
			RemoveExistingChild(woodParent, "Prop_WoodSign_Double");
			var wood = CreateImage("Prop_WoodSign_Double", woodParent, LoadSprite($"{ModularBgDir}/Prop_WoodSign_Double.png"));
			wood.preserveAspect = true;
			SetAnchor(wood.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 720f));
			wood.transform.SetSiblingIndex(0);
		}
		else
		{
			Debug.LogWarning("[ApplyModularBgTool] Panel 'MainMenu' tidak ditemukan.");
		}

		EditorSceneManager.MarkSceneDirty(scene);
		EditorSceneManager.SaveScene(scene);
	}

	// ───────────────────────── Helpers ─────────────────────────

	private static void RemoveExistingChild(Transform parent, string childName)
	{
		var existing = parent.Find(childName);
		if (existing != null) Object.DestroyImmediate(existing.gameObject);
	}

	private static Image CreateImage(string name, RectTransform parent, Sprite sprite)
	{
		var go = new GameObject(name, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);
		var img = go.GetComponent<Image>();
		img.sprite = sprite;
		img.raycastTarget = false; // jangan pernah menghalangi klik tombol
		return img;
	}

	private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

	private static void StretchFull(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}

	private static void SetAnchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
	{
		rt.anchorMin = min;
		rt.anchorMax = max;
		rt.pivot = pivot;
		rt.anchoredPosition = pos;
		rt.sizeDelta = size;
	}

	private static void EnsureFolder(string parent, string folderName)
	{
		if (!AssetDatabase.IsValidFolder($"{parent}/{folderName}"))
			AssetDatabase.CreateFolder(parent, folderName);
	}

	private static void SetSerializedRef(Object target, string field, Object value)
	{
		var so = new SerializedObject(target);
		var prop = so.FindProperty(field);
		if (prop != null) { prop.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
	}

	private static void SetSerializedObjectArray(Object target, string field, Object[] values)
	{
		var so = new SerializedObject(target);
		var prop = so.FindProperty(field);
		if (prop == null) return;
		prop.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
			prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
		so.ApplyModifiedPropertiesWithoutUndo();
	}
}
