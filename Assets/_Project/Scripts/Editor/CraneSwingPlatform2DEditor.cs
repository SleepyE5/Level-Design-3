using UnityEditor;
using UnityEngine;

[CanEditMultipleObjects]
[CustomEditor(typeof(CraneSwingPlatform2D))]
public class CraneSwingPlatform2DEditor : Editor
{
    private GameObject previewRoot;
    private SpriteRenderer cablePreview;
    private SpriteRenderer pivotPreview;
    private SpriteRenderer platformPreview;

    private void OnEnable()
    {
        EditorApplication.update += UpdatePreview;
    }

    private void OnDisable()
    {
        EditorApplication.update -= UpdatePreview;
        if (previewRoot != null)
        {
            DestroyImmediate(previewRoot);
        }
    }

    private void UpdatePreview()
    {
        if (targets.Length != 1 || target == null || Application.isPlaying || EditorUtility.IsPersistent(target))
        {
            if (previewRoot != null)
            {
                previewRoot.SetActive(false);
            }
            return;
        }

        CraneSwingPlatform2D platform = (CraneSwingPlatform2D)target;
        serializedObject.Update();
        SpriteRenderer cable = serializedObject.FindProperty("cable").objectReferenceValue as SpriteRenderer;
        SpriteRenderer pivot = serializedObject.FindProperty("pivotMarker").objectReferenceValue as SpriteRenderer;
        if (previewRoot == null)
        {
            // Preview objects are temporary and must not be saved into the scene.
            previewRoot = new GameObject("Crane Preview") { hideFlags = HideFlags.HideAndDontSave };
            cablePreview = new GameObject("Cable").AddComponent<SpriteRenderer>();
            cablePreview.transform.SetParent(previewRoot.transform);
            pivotPreview = new GameObject("Pivot").AddComponent<SpriteRenderer>();
            pivotPreview.transform.SetParent(previewRoot.transform);
            platformPreview = new GameObject("Platform").AddComponent<SpriteRenderer>();
            platformPreview.transform.SetParent(previewRoot.transform);
        }

        previewRoot.SetActive(true);
        float angle = Mathf.Sin((float)EditorApplication.timeSinceStartup * 2f * Mathf.PI /
            Mathf.Max(0.1f, serializedObject.FindProperty("cycleDuration").floatValue)
            + serializedObject.FindProperty("phaseOffset").floatValue * 2f * Mathf.PI)
            * serializedObject.FindProperty("swingAngle").floatValue * Mathf.Deg2Rad;
        Vector2 offset = new Vector2(Mathf.Sin(angle), 1f - Mathf.Cos(angle)) * platform.RopeLength;
        SpriteRenderer source = platform.GetComponent<SpriteRenderer>();
        if (source != null)
        {
            CopyAppearance(source, platformPreview);
            platformPreview.color = new Color(source.color.r, source.color.g, source.color.b, source.color.a * 0.6f);
            platformPreview.size = source.size;
            platformPreview.transform.position = platform.transform.position + (Vector3)offset;
            platformPreview.transform.rotation = platform.transform.rotation;
            platformPreview.transform.localScale = platform.transform.lossyScale;
        }
        platformPreview.enabled = source != null;

        if (cable != null)
        {
            CopyAppearance(cable, cablePreview);
            Vector2 attachment = platform.transform.TransformPoint(serializedObject.FindProperty("cableAttachment").vector2Value);
            Vector2 delta = platform.PivotPosition - (attachment + offset);
            cablePreview.transform.position = attachment + offset + delta * 0.5f;
            cablePreview.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f);
            cablePreview.size = new Vector2(serializedObject.FindProperty("cableWidth").floatValue, delta.magnitude);
        }
        cablePreview.enabled = cable != null;

        if (pivot != null)
        {
            CopyAppearance(pivot, pivotPreview);
            pivotPreview.transform.position = platform.PivotPosition;
            pivotPreview.size = pivot.size;
        }
        pivotPreview.enabled = pivot != null;
        SceneView.RepaintAll();
    }

    private static void CopyAppearance(SpriteRenderer source, SpriteRenderer destination)
    {
        destination.sprite = source.sprite;
        destination.sharedMaterial = source.sharedMaterial;
        destination.color = source.color;
        destination.drawMode = source.drawMode;
        destination.sortingLayerID = source.sortingLayerID;
        destination.sortingOrder = source.sortingOrder;
    }

    private void OnSceneGUI()
    {
        CraneSwingPlatform2D platform = (CraneSwingPlatform2D)target;
        if (Application.isPlaying || targets.Length != 1)
        {
            return;
        }

        Handles.color = new Color(1f, 0.75f, 0.2f);
        EditorGUI.BeginChangeCheck();
        Vector3 position = Handles.Slider(platform.PivotPosition, Vector3.up);
        if (!EditorGUI.EndChangeCheck())
        {
            return;
        }

        SerializedProperty length = serializedObject.FindProperty("ropeLength");
        length.floatValue = Mathf.Max(0.1f, position.y - platform.transform.position.y);
        serializedObject.ApplyModifiedProperties();
    }
}
