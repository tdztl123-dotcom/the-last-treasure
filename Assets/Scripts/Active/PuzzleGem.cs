using UnityEngine;
using UnityEngine.InputSystem;

public class PuzzleGem : MonoBehaviour
{
    public InputAction interact;
    public int gemNumber = 1;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
    [SerializeField, ColorUsage(false)] private Color haloColor = Color.white;

    private Renderer gemRenderer;
    private Material[] originalMaterials;
    private Material[] glowMaterials;
    private MeshRenderer haloRenderer;
    private Material haloMaterial;

    public void ha_activate()
    {
        TreasurePuzzleController puzzle = GetComponentInParent<TreasurePuzzleController>();
        if (puzzle != null)
            puzzle.ha_selectGem(this);
    }

    public void FlashWrongSelection()
    {
        ha_setGlow(true);
        Invoke(nameof(EndFlash), 0.4f);
    }

    private void EndFlash()
    {
        ha_setGlow(false);
    }

    public void ha_setGlow(bool lit)
    {
        CancelInvoke(nameof(EndFlash));
        if (lit && haloRenderer == null)
            ha_createGlow();

        if (haloRenderer == null)
            return;

        if (gemRenderer != null)
            gemRenderer.sharedMaterials = lit ? glowMaterials : originalMaterials;

        haloRenderer.enabled = lit;
    }

    private void ha_createGlow()
    {
        gemRenderer = GetComponent<Renderer>();
        if (gemRenderer == null) return;

        originalMaterials = gemRenderer.sharedMaterials;
        glowMaterials = (Material[])originalMaterials.Clone();
        for (int i = 0; i < originalMaterials.Length; i++)
        {
            Material source = originalMaterials[i];
            if (source == null || !source.HasProperty(EmissionColorId))
                continue;

            var glowMaterial = new Material(source);
            glowMaterial.EnableKeyword("_EMISSION");
            if (glowMaterial.HasProperty(EmissionMapId))
                glowMaterial.SetTexture(EmissionMapId, source.mainTexture);
            glowMaterial.SetColor(EmissionColorId, Color.white * 2.2f);
            glowMaterials[i] = glowMaterial;
        }

        var halo = new GameObject("Gem Halo");
        halo.layer = gameObject.layer;
        halo.transform.SetParent(transform, false);
        halo.transform.position = gemRenderer.bounds.center;
        halo.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        haloRenderer = halo.AddComponent<MeshRenderer>();
        haloRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        haloRenderer.receiveShadows = false;
        haloMaterial = new Material(Resources.Load<Shader>("PuzzleGemHalo"));
        haloMaterial.SetColor("_Color", haloColor);
        var size = gemRenderer.bounds.size;
        haloMaterial.SetFloat("_Diameter", Mathf.Max(size.x, size.y, size.z) * 3.4f);
        haloRenderer.sharedMaterial = haloMaterial;
    }

    private void OnDestroy()
    {
        if (haloRenderer != null)
            Destroy(haloRenderer.gameObject);
        if (haloMaterial != null)
            Destroy(haloMaterial);
        if (glowMaterials == null)
            return;

        if (gemRenderer != null)
            gemRenderer.sharedMaterials = originalMaterials;

        for (int i = 0; i < glowMaterials.Length; i++)
        {
            if (glowMaterials[i] != originalMaterials[i])
                Destroy(glowMaterials[i]);
        }
    }
}
