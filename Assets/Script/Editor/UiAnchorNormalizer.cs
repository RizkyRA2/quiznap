using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor utility untuk menormalkan anchor tombol UI dari pojok ke center (0.5, 0.5)
/// sambil menjaga posisi visualnya tetap persis sama pada resolusi referensi 1920x1080.
/// Melewati child dari LayoutGroup (mis. GridLayoutGroup / VerticalLayoutGroup).
/// </summary>
public static class UiAnchorNormalizer
{
	[MenuItem("Tools/Quiznap/Normalize Button Anchors to Center")]
	public static void NormalizeAllButtonsInActiveScene()
	{
		int changed = 0;
		var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

		foreach (Button btn in buttons)
		{
			if (btn == null) continue;
			var rt = btn.GetComponent<RectTransform>();
			if (rt == null || rt.parent == null) continue;

			// Jangan ubah child milik LayoutGroup karena posisinya diatur otomatis
			if (rt.parent.GetComponent<LayoutGroup>() != null) continue;

			if (rt.anchorMin == new Vector2(0.5f, 0.5f) && rt.anchorMax == new Vector2(0.5f, 0.5f))
				continue;

			var parentRect = rt.parent as RectTransform;
			if (parentRect == null) continue;

			Vector2 pSize = parentRect.rect.size;
			if (pSize.x <= 0f || pSize.y <= 0f)
				pSize = new Vector2(1920f, 1080f);

			Undo.RecordObject(rt, "Normalize Button Anchor");

			Vector2 oldMin = rt.anchorMin;
			Vector2 oldMax = rt.anchorMax;
			Vector2 oldPos = rt.anchoredPosition;
			Vector2 oldSize = rt.sizeDelta;

			Vector2 actualSize = new Vector2(
				pSize.x * (oldMax.x - oldMin.x) + oldSize.x,
				pSize.y * (oldMax.y - oldMin.y) + oldSize.y
			);
			Vector2 anchorMid = (oldMin + oldMax) * 0.5f;
			Vector2 newPos = oldPos + new Vector2(
				(anchorMid.x - 0.5f) * pSize.x,
				(anchorMid.y - 0.5f) * pSize.y
			);

			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.sizeDelta = actualSize;
			rt.anchoredPosition = newPos;
			EditorUtility.SetDirty(rt);
			changed++;
		}

		if (changed > 0)
			EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

		Debug.Log($"[UiAnchorNormalizer] {changed} tombol dinormalkan ke anchor center (0.5, 0.5).");
	}
}
