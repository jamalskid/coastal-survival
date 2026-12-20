using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class ToggleInteractable : Interactable
{
    [SerializeField] private Color offColor = new Color(0.72f, 0.39f, 0.12f);
    [SerializeField] private Color onColor = new Color(0.12f, 0.7f, 0.35f);

    public bool IsOn { get; private set; }

    private Renderer targetRenderer;
    private MaterialPropertyBlock properties;
    private bool focused;

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();
        RefreshColor();
    }

    public override void Interact(PlayerInteraction interactor)
    {
        IsOn = !IsOn;
        RefreshColor();
    }

    public override void SetFocused(bool value)
    {
        focused = value;
        RefreshColor();
    }

    private void RefreshColor()
    {
        if (targetRenderer == null || properties == null)
            return;

        Color color = IsOn ? onColor : offColor;
        if (focused)
            color = Color.Lerp(color, Color.white, 0.28f);

        targetRenderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        targetRenderer.SetPropertyBlock(properties);
    }
}
