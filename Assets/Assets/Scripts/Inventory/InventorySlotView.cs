using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlotView : MonoBehaviour, IBeginDragHandler, IDragHandler,
    IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler,
    IPointerClickHandler
{
    private InventoryUI owner;
    private int index;
    private Image border, icon;
    private TextMeshProUGUI count, number;
    private GameObject badge;
    private Color normal, highlight;
    private bool selected, hovered, hotbar;

    public void Initialize(InventoryUI owner, int index, Image border, Image icon,
        TextMeshProUGUI count, TextMeshProUGUI number, GameObject badge,
        Color normal, Color highlight, bool hotbar)
    {
        this.owner = owner;
        this.index = index;
        this.border = border;
        this.icon = icon;
        this.count = count;
        this.number = number;
        this.badge = badge;
        this.normal = normal;
        this.highlight = highlight;
        this.hotbar = hotbar;
        Paint();
    }

    public void Show(InventoryStack stack, Sprite sprite)
    {
        icon.sprite = sprite;
        icon.enabled = !stack.IsEmpty && sprite != null;
        count.text = stack.IsEmpty ? "" : stack.amount + "x";
        badge.SetActive(!stack.IsEmpty);
        if (!hotbar) number.gameObject.SetActive(stack.IsEmpty);
    }

    public void SetSelected(bool value)
    {
        selected = value;
        Paint();
    }

    private void Paint()
    {
        if (border == null) return;
        border.sprite = InventoryUI.ThemeSprite(selected || hovered ? "Selected" : "Slot");
        border.type = Image.Type.Sliced;
        border.color = Color.white;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; Paint(); }
    public void OnPointerExit(PointerEventData e) { hovered = false; Paint(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) owner.SelectSlot(index, hotbar);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        owner.BeginDrag(index, e.button == PointerEventData.InputButton.Right, e.position);
    }

    public void OnDrag(PointerEventData e) { }
    public void OnEndDrag(PointerEventData e) => owner.CancelDrag();
    public void OnDrop(PointerEventData e) => owner.Drop(index);
}
