using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>Fades foreground obstacles around the cursor so hidden grid tiles remain visible.</summary>
public class CursorObstacleXRay : MonoBehaviour
{
    [SerializeField, Min(1f)] private float visionRadiusPixels = 115f;
    [SerializeField, Range(0.05f, 0.9f)] private float minimumAlpha = 0.18f;
    [SerializeField, Min(0.1f)] private float fadeSpeed = 8f;

    private sealed class RendererFadeState
    {
        public Material[] OriginalMaterials;
        public Material[] TransparentMaterials;
        public Color[] OriginalColors;
        public string[] ColorProperties;
        public ShadowCastingMode OriginalShadowMode;
        public float CurrentAlpha = 1f;
        public bool IsFaded;
    }

    private readonly Dictionary<Renderer, RendererFadeState> rendererStates = new Dictionary<Renderer, RendererFadeState>();
    private readonly Dictionary<GridObstacle, Renderer[]> obstacleRenderers = new Dictionary<GridObstacle, Renderer[]>();
    private readonly List<GridObstacle> obstacles = new List<GridObstacle>();
    private Camera targetCamera;
    private int groundLayerMask;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        if (targetCamera == null)
            targetCamera = Camera.main;

        groundLayerMask = LayerMask.GetMask("Ground");
        obstacles.AddRange(FindObjectsByType<GridObstacle>(FindObjectsSortMode.None));
        foreach (GridObstacle obstacle in obstacles)
        {
            if (obstacle != null)
                obstacleRenderers[obstacle] = obstacle.GetComponentsInChildren<Renderer>();
        }
    }

    private void Update()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null || Mouse.current == null || groundLayerMask == 0)
        {
            RestoreAll();
            return;
        }

        Vector2 cursor = Mouse.current.position.ReadValue();
        Ray cursorRay = targetCamera.ScreenPointToRay(cursor);
        bool hasGroundTarget = Physics.Raycast(cursorRay, out RaycastHit groundHit, 1000f, groundLayerMask);
        float targetDepth = hasGroundTarget
            ? Vector3.Dot(groundHit.point - targetCamera.transform.position, targetCamera.transform.forward)
            : float.NegativeInfinity;

        foreach (GridObstacle obstacle in obstacles)
        {
            if (obstacle == null || !obstacle.isActiveAndEnabled)
                continue;

            if (!obstacleRenderers.TryGetValue(obstacle, out Renderer[] renderers))
                continue;

            foreach (Renderer obstacleRenderer in renderers)
            {
                if (obstacleRenderer == null || !obstacleRenderer.enabled)
                    continue;

                float distance = DistanceToScreenBounds(obstacleRenderer.bounds, cursor, out float obstacleDepth);
                bool isForeground = hasGroundTarget && obstacleDepth > 0f && obstacleDepth < targetDepth;
                float alpha = 1f;

                if (isForeground && distance < visionRadiusPixels)
                {
                    float normalizedDistance = Mathf.Clamp01(distance / visionRadiusPixels);
                    float edgeBlend = normalizedDistance * normalizedDistance * (3f - 2f * normalizedDistance);
                    alpha = Mathf.Lerp(minimumAlpha, 1f, edgeBlend);
                }

                FadeRenderer(obstacleRenderer, alpha);
            }
        }
    }

    private float DistanceToScreenBounds(Bounds bounds, Vector2 cursor, out float depth)
    {
        depth = Vector3.Dot(bounds.center - targetCamera.transform.position, targetCamera.transform.forward);
        Vector3 extents = bounds.extents;
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;
        bool foundVisibleCorner = false;

        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = bounds.center + Vector3.Scale(extents, new Vector3(x, y, z));
            Vector3 screen = targetCamera.WorldToScreenPoint(corner);
            if (screen.z <= targetCamera.nearClipPlane)
                continue;

            foundVisibleCorner = true;
            minX = Mathf.Min(minX, screen.x);
            minY = Mathf.Min(minY, screen.y);
            maxX = Mathf.Max(maxX, screen.x);
            maxY = Mathf.Max(maxY, screen.y);
        }

        if (!foundVisibleCorner)
            return float.PositiveInfinity;

        Vector2 nearestPoint = new Vector2(Mathf.Clamp(cursor.x, minX, maxX), Mathf.Clamp(cursor.y, minY, maxY));
        return Vector2.Distance(cursor, nearestPoint);
    }

    private void FadeRenderer(Renderer targetRenderer, float targetAlpha)
    {
        if (!rendererStates.TryGetValue(targetRenderer, out RendererFadeState state))
        {
            if (targetAlpha >= 0.999f)
                return;

            state = CreateFadeState(targetRenderer);
            if (state == null)
                return;
            rendererStates.Add(targetRenderer, state);
        }

        state.CurrentAlpha = Mathf.MoveTowards(state.CurrentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);

        if (state.CurrentAlpha >= 0.999f)
        {
            if (state.IsFaded)
            {
                targetRenderer.sharedMaterials = state.OriginalMaterials;
                targetRenderer.shadowCastingMode = state.OriginalShadowMode;
                state.IsFaded = false;
            }
            return;
        }

        if (!state.IsFaded)
        {
            targetRenderer.sharedMaterials = state.TransparentMaterials;
            targetRenderer.shadowCastingMode = ShadowCastingMode.Off;
            state.IsFaded = true;
        }

        for (int index = 0; index < state.TransparentMaterials.Length; index++)
        {
            Material material = state.TransparentMaterials[index];
            if (material == null || string.IsNullOrEmpty(state.ColorProperties[index]))
                continue;

            Color color = state.OriginalColors[index];
            color.a *= state.CurrentAlpha;
            material.SetColor(state.ColorProperties[index], color);
        }
    }

    private RendererFadeState CreateFadeState(Renderer targetRenderer)
    {
        Material[] originals = targetRenderer.sharedMaterials;
        if (originals == null || originals.Length == 0)
            return null;

        RendererFadeState state = new RendererFadeState
        {
            OriginalMaterials = originals,
            TransparentMaterials = new Material[originals.Length],
            OriginalColors = new Color[originals.Length],
            ColorProperties = new string[originals.Length],
            OriginalShadowMode = targetRenderer.shadowCastingMode,
        };

        for (int index = 0; index < originals.Length; index++)
        {
            Material transparent = CreateTransparentMaterial(originals[index]);
            if (transparent == null)
                continue;

            string colorProperty = transparent.HasProperty("_BaseColor") ? "_BaseColor"
                : transparent.HasProperty("_Color") ? "_Color"
                : null;
            state.TransparentMaterials[index] = transparent;
            state.ColorProperties[index] = colorProperty;
            state.OriginalColors[index] = colorProperty != null ? transparent.GetColor(colorProperty) : Color.white;
        }

        return state;
    }

    private static Material CreateTransparentMaterial(Material source)
    {
        Shader fallbackShader = Shader.Find("Universal Render Pipeline/Lit");
        if (fallbackShader == null)
            fallbackShader = Shader.Find("Standard");

        Material material = source != null ? new Material(source) : null;
        if (material == null || (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color")))
        {
            if (material != null)
                Destroy(material);
            if (fallbackShader == null)
                return null;
            material = new Material(fallbackShader);
        }

        material.SetOverrideTag("RenderType", "Transparent");
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha"))
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha"))
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
        }
        else if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 3f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }

        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private void RestoreAll()
    {
        foreach (KeyValuePair<Renderer, RendererFadeState> entry in rendererStates)
        {
            if (entry.Key != null)
                FadeRenderer(entry.Key, 1f);
        }
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<Renderer, RendererFadeState> entry in rendererStates)
        {
            if (entry.Key != null && entry.Value.IsFaded)
            {
                entry.Key.sharedMaterials = entry.Value.OriginalMaterials;
                entry.Key.shadowCastingMode = entry.Value.OriginalShadowMode;
            }

            foreach (Material material in entry.Value.TransparentMaterials)
            {
                if (material != null)
                    Destroy(material);
            }
        }
    }
}
