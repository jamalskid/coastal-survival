using System;
using UnityEngine;

// A private, off-world camera renders the existing character into the menu.
public sealed class InventoryCharacterPreview : IDisposable
{
    public RenderTexture Texture { get; private set; }
    private GameObject root;
    private Camera previewCamera;

    public InventoryCharacterPreview(Animator source)
    {
        if (source == null) return;

        root = new GameObject("Inventory Character Preview");
        root.hideFlags = HideFlags.DontSave;
        root.transform.position = new Vector3(0, -1200, 0);

        GameObject character = UnityEngine.Object.Instantiate(source.gameObject, root.transform);
        character.name = "Character";
        character.transform.localPosition = Vector3.zero;
        character.transform.localRotation = Quaternion.identity;
        foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 31;
        foreach (Collider c in character.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        foreach (MonoBehaviour b in character.GetComponentsInChildren<MonoBehaviour>(true))
            b.enabled = false;
        Animator animator = character.GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool(p.nameHash, false);
            }
        }

        Renderer[] renderers = character.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Dispose(); return; }
        Bounds bounds = new Bounds();
        bool haveBounds = false;
        Mesh baked = new Mesh();
        foreach (Renderer r in renderers)
        {
            Bounds part = r.bounds;
            if (r is SkinnedMeshRenderer skin)
            {
                skin.BakeMesh(baked);
                if (baked.vertexCount > 0)
                {
                    Bounds local = baked.bounds;
                    Vector3 min = local.min, max = local.max;
                    part = new Bounds(skin.transform.TransformPoint(min), Vector3.zero);
                    for (int i = 0; i < 8; i++)
                        part.Encapsulate(skin.transform.TransformPoint(new Vector3(
                            (i & 1) == 0 ? min.x : max.x,
                            (i & 2) == 0 ? min.y : max.y,
                            (i & 4) == 0 ? min.z : max.z)));
                }
            }
            if (!haveBounds) { bounds = part; haveBounds = true; }
            else bounds.Encapsulate(part);
        }
        UnityEngine.Object.Destroy(baked);

        Texture = new RenderTexture(320, 540, 24, RenderTextureFormat.ARGB32)
        {
            name = "Inventory Character",
            antiAliasing = 2
        };
        Texture.Create();

        GameObject cameraObject = new GameObject("Preview Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0, 0, 0, 0);
        camera.cullingMask = 1 << 31;
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(bounds.extents.y * 1.06f,
            bounds.extents.x * 1.9f);
        camera.nearClipPlane = .01f;
        camera.farClipPlane = 30f;
        camera.transform.position = bounds.center + Vector3.forward * 6f;
        camera.transform.rotation = Quaternion.LookRotation(bounds.center - camera.transform.position);
        camera.targetTexture = Texture;
        previewCamera = camera;

        GameObject lightObject = new GameObject("Preview Light");
        lightObject.transform.SetParent(root.transform, false);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.cullingMask = 1 << 31;
        light.intensity = 1.5f;
        light.color = new Color(1f, .92f, .8f);
        light.transform.rotation = Quaternion.Euler(35, -30, 0);
        root.SetActive(false);
    }

    public void SetVisible(bool visible)
    {
        if (root != null) root.SetActive(visible);
    }

    public void Dispose()
    {
        if (previewCamera != null) { previewCamera.targetTexture = null; previewCamera.enabled = false; }
        if (RenderTexture.active == Texture) RenderTexture.active = null;
        if (root != null) UnityEngine.Object.Destroy(root);
        if (Texture != null)
        {
            Texture.Release();
            UnityEngine.Object.Destroy(Texture);
        }
        root = null;
        Texture = null;
    }
}

