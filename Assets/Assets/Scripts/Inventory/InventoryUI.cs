using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ResourceIconLibrary icons;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private ThirdPersonCamera cameraController;

    private readonly InventorySlotView[] slots = new InventorySlotView[PlayerInventory.Capacity];
    private readonly InventorySlotView[] quickSlots = new InventorySlotView[5];
    private readonly RectTransform[] catalogTiles = new RectTransform[15];
    private readonly Image[] catalogBorders = new Image[15];
    private RectTransform overlay, content, quickBar;
    private CanvasGroup quickGroup;
    private Image ghost, detailIcon;
    private TextMeshProUGUI detailName, detailCategory, detailBody, detailCount;
    private TextMeshProUGUI slotCount, catalogCount;
    private TMP_InputField search;
    private readonly Image[] filterBorders = new Image[3];
    private InventoryCharacterPreview preview;
    private RawImage portrait;
    private readonly Image[] capacityMarks = new Image[12];
    private PlayerMovement movement;
    private PlayerInteraction interaction;
    private CursorLockMode previousLock;
    public bool IsOpen => open;
    public void SetGameplayVisible(bool visible)
    {
        if (quickBar != null && quickBar.gameObject.activeSelf != visible)
            quickBar.gameObject.SetActive(visible);
    }

    public Sprite GetResourceIcon(ResourceType type) => icons ? icons.GetIcon(type) : null;
    private bool previousVisible, movementEnabled, interactionEnabled, cameraEnabled, open;
    private bool splitDrag;
    private int dragIndex = -1, selectedSlot = -1, selectedQuick, filter;
    private ResourceType? selectedType;

    private static readonly Color Shade = Hex("10252AB0");
    private static readonly Color Panel = Hex("161B1CB8");
    private static readonly Color Tile = Hex("151819AD");
    private static readonly Color TileInner = Hex("272B29A6");
    private static readonly Color Edge = Hex("53786E");
    private static readonly Color White = Hex("F4E8CF");
    private static readonly Color Muted = Hex("A9BEB5");
    private static readonly Color Gold = Hex("F0B75F");
    private static readonly Color Badge = Hex("101314D9");

    private static readonly System.Collections.Generic.Dictionary<string, Sprite> theme =
        new System.Collections.Generic.Dictionary<string, Sprite>();

    public static Sprite ThemeSprite(string name)
    {
        if (!theme.TryGetValue(name, out Sprite sprite))
        {
            sprite = Resources.Load<Sprite>("SurvivalUI/" + name);
            theme[name] = sprite;
        }
        return sprite;
    }

    private static Image Skin(RectTransform rect, string name, bool raycast = false)
    {
        Image image = ImageOf(rect, Color.white, raycast);
        image.sprite = ThemeSprite(name);
        image.type = Image.Type.Sliced;
        return image;
    }

    private static void SetSkin(Image image, string name)
    {
        image.sprite = ThemeSprite(name);
        image.type = Image.Type.Sliced;
        image.color = Color.white;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private void Awake()
    {
        if (inventory != null)
        {
            movement = inventory.GetComponent<PlayerMovement>();
            interaction = inventory.GetComponent<PlayerInteraction>();
        }
        Build();
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.Changed += Refresh;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.Changed -= Refresh;
        if (open) Close();
    }

    private void OnDestroy()
    {
        preview?.Dispose();
    }

    private void Update()
    {
        RectTransform canvas = transform as RectTransform;
        if (canvas != null && content != null)
        {
            float scale = Mathf.Max(.1f, Mathf.Min(
                (canvas.rect.width - 36f) / 1400f,
                (canvas.rect.height - 165f) / 690f));
            content.localScale = Vector3.one * scale;
        }

        if (!open && SurvivalGame.Instance != null && SurvivalGame.Instance.BlocksInventory) return;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.tabKey.wasPressedThisFrame)
            {
                if (open) Close(); else Open();
            }
            else if (open && kb.escapeKey.wasPressedThisFrame) Close();

            if (!open)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectQuick(0);
                if (kb.digit2Key.wasPressedThisFrame) SelectQuick(1);
                if (kb.digit3Key.wasPressedThisFrame) SelectQuick(2);
                if (kb.digit4Key.wasPressedThisFrame) SelectQuick(3);
                if (kb.digit5Key.wasPressedThisFrame) SelectQuick(4);
            }
        }
        if (open && dragIndex >= 0 && Mouse.current != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                overlay, Mouse.current.position.ReadValue(), null, out Vector2 point);
            ghost.rectTransform.anchoredPosition = point;
        }
    }

    private void Open()
    {
        if (inventory == null || open) return;
        open = true;
        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        movementEnabled = movement != null && movement.enabled;
        interactionEnabled = interaction != null && interaction.enabled;
        cameraEnabled = cameraController != null && cameraController.enabled;
        if (movement != null) movement.enabled = false;
        if (interaction != null) interaction.enabled = false;
        if (cameraController != null) cameraController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.gameObject.SetActive(true);
        quickGroup.blocksRaycasts = true;

        if (preview == null && movement != null)
        {
            preview = new InventoryCharacterPreview(movement.animator);
            portrait.texture = preview.Texture;
        }
        preview?.SetVisible(true);
        if (!selectedType.HasValue)
        {
            for (int i = 0; i < PlayerInventory.Capacity; i++)
            {
                if (!inventory.GetSlot(i).IsEmpty) { SelectSlot(i, false); break; }
            }
        }
        Refresh();
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        CancelDrag();
        search?.DeactivateInputField();
        preview?.SetVisible(false);
        overlay.gameObject.SetActive(false);
        quickGroup.blocksRaycasts = false;
        if (movement != null) movement.enabled = movementEnabled;
        if (interaction != null) interaction.enabled = interactionEnabled;
        if (cameraController != null) cameraController.enabled = cameraEnabled;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }

    private void Build()
    {
        overlay = Rect("Inventory Overlay", transform);
        Stretch(overlay);
        ImageOf(overlay, Shade, true);

        content = Rect("Inventory Layout", overlay);
        Center(content, new Vector2(1400, 690), new Vector2(0, 15));

        RectTransform mast = Rect("Field inventory heading", content);
        Center(mast, new Vector2(1400, 44), new Vector2(0, 384));
        RectTransform crest = Rect("Field crest", mast);
        Center(crest, new Vector2(27, 27), new Vector2(-678, 0));
        crest.localRotation = Quaternion.Euler(0, 0, 45);
        ImageOf(crest, Gold);
        RectTransform inset = Rect("Crest inset", crest);
        Stretch(inset, 5);
        ImageOf(inset, Hex("28413F"));
        Label(mast, "FIELD INVENTORY", new Vector2(365, 42), new Vector2(-462, 0),
            34, White, TextAlignmentOptions.Left, true);
        Label(mast, "SURVIVAL   /   SUPPLIES", new Vector2(340, 32), new Vector2(0, 0),
            17, Gold, TextAlignmentOptions.Center, true);
        Label(mast, "TAB  CLOSE", new Vector2(190, 32), new Vector2(590, 0),
            17, Muted, TextAlignmentOptions.Right, true);
        RectTransform player = PanelAt(content, "Survivor", 330, -535);
        Heading(player, "SURVIVOR", new Vector2(0, 312), 292);
        RectTransform grid = Rect("Survey Grid", player);
        Center(grid, new Vector2(300, 465), new Vector2(0, -2));
        Image gridImage = ImageOf(grid, Color.white);
        gridImage.sprite = ThemeSprite("PortraitGrid");
        RectTransform portraitRect = Rect("Character Preview", player);
        Center(portraitRect, new Vector2(302, 505), new Vector2(0, -4));
        portrait = portraitRect.gameObject.AddComponent<RawImage>();
        portrait.raycastTarget = false;
        portrait.color = Color.white;

        RectTransform capacityLine = Rect("Capacity Divider", player);
        Center(capacityLine, new Vector2(286, 2), new Vector2(0, -270));
        ImageOf(capacityLine, Edge);
        for (int i = 0; i < 12; i++)
        {
            RectTransform tick = Rect("Capacity mark", player);
            Center(tick, new Vector2(17, 5), new Vector2((i - 5.5f) * 23, -281));
            capacityMarks[i] = ImageOf(tick, Hex("405951"));
        }
        slotCount = Label(player, "", new Vector2(288, 34), new Vector2(0, -305),
            19, White, TextAlignmentOptions.Left, true);

        RectTransform bag = PanelAt(content, "Backpack", 526, -82);
        Heading(bag, "BACKPACK", new Vector2(0, 312), 482);
        RectTransform detail = Rect("Selected Item", bag);
        Center(detail, new Vector2(482, 138), new Vector2(0, 217));
        Skin(detail, "Warm");
        RectTransform detailArt = Rect("Item Art", detail);
        Center(detailArt, new Vector2(70, 70), new Vector2(-197, 24));
        detailIcon = ImageOf(detailArt, Color.white);
        detailIcon.preserveAspect = true;
        detailName = Label(detail, "", new Vector2(355, 36), new Vector2(43, 44),
            27, White, TextAlignmentOptions.Left, true);
        detailCategory = Label(detail, "", new Vector2(355, 22), new Vector2(43, 16),
            14, Gold, TextAlignmentOptions.Left, true);
        detailBody = Label(detail, "", new Vector2(450, 52), new Vector2(0, -38),
            16, Muted, TextAlignmentOptions.Left);
        detailCount = Label(bag, "", new Vector2(482, 28), new Vector2(0, 131),
            15, Muted, TextAlignmentOptions.Left, true);

        for (int i = 0; i < slots.Length; i++)
        {
            int col = i % 6, row = i / 6;
            slots[i] = MakeSlot(bag, i, new Vector2((col - 2.5f) * 82, 75 - row * 82),
                74, false);
        }
        Label(bag, "DRAG TO MOVE  /  RIGHT-DRAG TO SPLIT", new Vector2(482, 30),
            new Vector2(0, -300), 15, Muted, TextAlignmentOptions.Left, true);

        RectTransform index = PanelAt(content, "Item Index", 490, 449);
        Heading(index, "ITEM INDEX", new Vector2(0, 312), 446);
        string[] filters = { "ALL", "RAW", "PROCESSED" };
        for (int i = 0; i < 3; i++)
        {
            int captured = i;
            RectTransform button = Rect(filters[i], index);
            Center(button, new Vector2(140, 38), new Vector2((i - 1) * 150, 263));
            filterBorders[i] = Skin(button, "Slot", true);
            Button b = button.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { filter = captured; FilterCatalog(); });
            Label(button, filters[i], new Vector2(134, 32), Vector2.zero,
                15, White, TextAlignmentOptions.Center, true);
        }
        MakeSearch(index);
        for (int i = 0; i < catalogTiles.Length; i++)
        {
            int captured = i;
            ResourceType type = (ResourceType)i;
            RectTransform tile = Rect(type.ToString(), index);
            Center(tile, new Vector2(100, 96), Vector2.zero);
            catalogTiles[i] = tile;
            catalogBorders[i] = Skin(tile, "Slot", true);
            RectTransform art = Rect("Art", tile);
            Center(art, new Vector2(65, 65), new Vector2(0, 9));
            Image image = ImageOf(art, Color.white);
            image.sprite = icons != null ? icons.GetIcon(type) : null;
            image.preserveAspect = true;
            image.enabled = image.sprite != null;
            RectTransform stripe = Rect("Resource category mark", tile);
            Center(stripe, new Vector2(24, 3), new Vector2(0, 40));
            ImageOf(stripe, CategoryColor(type));
            TextMeshProUGUI caption = Label(tile, ResourceIconLibrary.DisplayName(type), new Vector2(94, 22),
                new Vector2(0, -34), 15, White, TextAlignmentOptions.Center, true);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 11;
            caption.fontSizeMax = 15;
            Button b = tile.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => SelectType((ResourceType)captured));
        }
        catalogCount = Label(index, "", new Vector2(446, 28), new Vector2(0, -310),
            15, Muted, TextAlignmentOptions.Left, true);
        FilterCatalog();

        RectTransform close = Rect("Close", overlay);
        close.anchorMin = close.anchorMax = new Vector2(1, 1);
        close.pivot = new Vector2(1, 1);
        close.sizeDelta = new Vector2(50, 42);
        close.anchoredPosition = new Vector2(-18, -18);
        Skin(close, "Warm", true);
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.onClick.AddListener(Close);
        for (int i = 0; i < 2; i++)
        {
            RectTransform stroke = Rect("Close mark", close);
            Center(stroke, new Vector2(21, 3), Vector2.zero);
            stroke.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
            ImageOf(stroke, White);
        }

        quickBar = Rect("Quick Slots", transform);
        quickBar.anchorMin = quickBar.anchorMax = new Vector2(.5f, 0);
        quickBar.pivot = new Vector2(.5f, 0);
        quickBar.sizeDelta = new Vector2(410, 86);
        Skin(quickBar, "Panel");
        quickBar.anchoredPosition = new Vector2(0, 15);
        quickGroup = quickBar.gameObject.AddComponent<CanvasGroup>();
        quickGroup.blocksRaycasts = false;
        for (int i = 0; i < quickSlots.Length; i++)
            quickSlots[i] = MakeSlot(quickBar, i, new Vector2((i - 2) * 79, 0), 72, true);

        RectTransform drag = Rect("Drag Icon", overlay);
        Center(drag, new Vector2(68, 68), Vector2.zero);
        ghost = ImageOf(drag, Color.white);
        ghost.preserveAspect = true;
        drag.gameObject.SetActive(false);
        overlay.gameObject.SetActive(false);
        Refresh();
    }

    private InventorySlotView MakeSlot(Transform parent, int index, Vector2 position,
        float size, bool quick)
    {
        RectTransform cell = Rect((quick ? "Quick " : "Slot ") + (index + 1), parent);
        Center(cell, new Vector2(size, size), position);
        Image border = Skin(cell, "Slot", true);
        RectTransform art = Rect("Icon", cell);
        Center(art, new Vector2(size * .82f, size * .82f), new Vector2(0, 1));
        Image icon = ImageOf(art, Color.white);
        icon.preserveAspect = true;

        RectTransform badge = Rect("Quantity", cell);
        badge.anchorMin = badge.anchorMax = new Vector2(0, 0);
        badge.pivot = Vector2.zero;
        badge.sizeDelta = new Vector2(34, 19);
        badge.anchoredPosition = new Vector2(2, 2);
        ImageOf(badge, Badge);
        TextMeshProUGUI count = Label(badge, "", new Vector2(32, 18), Vector2.zero,
            13, White, TextAlignmentOptions.Center, true);

        TextMeshProUGUI number = Label(cell, quick ? (index + 1).ToString() : "",
            new Vector2(22, 20), Vector2.zero, 13, White, TextAlignmentOptions.Center, true);
        number.rectTransform.anchorMin = number.rectTransform.anchorMax = new Vector2(1, 1);
        number.rectTransform.anchoredPosition = new Vector2(-12, -11);
        InventorySlotView view = cell.gameObject.AddComponent<InventorySlotView>();
        view.Initialize(this, index, border, icon, count, number, badge.gameObject,
            Edge, White, quick);
        return view;
    }

    private void MakeSearch(Transform parent)
    {
        RectTransform field = Rect("Search", parent);
        Center(field, new Vector2(446, 42), new Vector2(0, 209));
        Image background = Skin(field, "Slot", true);
        search = field.gameObject.AddComponent<TMP_InputField>();
        search.targetGraphic = background;
        RectTransform viewport = Rect("Viewport", field);
        Stretch(viewport, 7);
        viewport.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI placeholder = Label(viewport, "Search resources", new Vector2(420, 28),
            new Vector2(0, 0), 17, Muted, TextAlignmentOptions.Left);
        TextMeshProUGUI text = Label(viewport, "", new Vector2(420, 28),
            Vector2.zero, 17, White, TextAlignmentOptions.Left);
        search.textViewport = viewport;
        search.textComponent = text;
        search.placeholder = placeholder;
        search.caretColor = White;
        search.onValueChanged.AddListener(_ => FilterCatalog());
    }

    private void FilterCatalog()
    {
        if (catalogCount == null) return;
        string query = search != null ? search.text.Trim() : "";
        int visible = 0;
        for (int i = 0; i < catalogTiles.Length; i++)
        {
            ResourceType type = (ResourceType)i;
            bool show = (filter == 0 || (filter == 2) == IsProcessed(type)) &&
                ResourceIconLibrary.DisplayName(type).IndexOf(query,
                    System.StringComparison.OrdinalIgnoreCase) >= 0;
            RectTransform tile = catalogTiles[i];
            if (tile == null) continue;
            tile.gameObject.SetActive(show);
            if (show)
            {
                int col = visible % 4, row = visible / 4;
                tile.anchoredPosition = new Vector2((col - 1.5f) * 110, 133 - row * 108);
                visible++;
            }
        }
        for (int i = 0; i < filterBorders.Length; i++)
            if (filterBorders[i] != null) SetSkin(filterBorders[i], i == filter ? "Selected" : "Slot");
        catalogCount.text = visible + " RESOURCES";
        PaintCatalog();
    }

    private static Color CategoryColor(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood: case ResourceType.Charcoal: case ResourceType.Rope:
                return Hex("D39A53");
            case ResourceType.Leaf: case ResourceType.Feather:
                return Hex("85AF71");
            case ResourceType.Iron: case ResourceType.IronFragment: case ResourceType.IronBar:
            case ResourceType.Stone: return Hex("8AAEBB");
            case ResourceType.Sulfur: case ResourceType.CookedSulfur: return Hex("D5BD61");
            default: return Hex("C78776");
        }
    }

    private static bool IsProcessed(ResourceType type)
    {
        return type == ResourceType.IronFragment || type == ResourceType.IronBar ||
            type == ResourceType.CookedSulfur || type == ResourceType.Charcoal ||
            type == ResourceType.Rope || type == ResourceType.Leather;
    }

    public void SelectSlot(int index, bool quick)
    {
        if (!open || inventory == null) return;
        selectedSlot = index;
        InventoryStack stack = inventory.GetSlot(index);
        selectedType = stack.IsEmpty ? (ResourceType?)null : stack.type;
        if (quick) SelectQuick(index);
        Refresh();
    }

    private void SelectQuick(int index)
    {
        selectedQuick = index;
        PaintSlots();
    }

    private void SelectType(ResourceType type)
    {
        selectedType = type;
        selectedSlot = -1;
        Refresh();
    }

    public void Refresh()
    {
        if (inventory == null || slots[0] == null) return;
        int used = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            InventoryStack stack = inventory.GetSlot(i);
            if (!stack.IsEmpty) used++;
            Sprite art = stack.IsEmpty || icons == null ? null : icons.GetIcon(stack.type);
            slots[i].Show(stack, art);
            if (i < quickSlots.Length && quickSlots[i] != null) quickSlots[i].Show(stack, art);
        }
        if (slotCount != null) slotCount.text = "CAPACITY   " + used + " / " + PlayerInventory.Capacity;
        for (int i = 0; i < capacityMarks.Length; i++)
            if (capacityMarks[i] != null)
                capacityMarks[i].color = i * 2 < used ? Gold : Hex("405951");
        PaintSlots();
        PaintCatalog();
        UpdateDetail();
    }

    private void PaintSlots()
    {
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] != null) slots[i].SetSelected(open && i == selectedSlot);
        for (int i = 0; i < quickSlots.Length; i++)
            if (quickSlots[i] != null) quickSlots[i].SetSelected(i == selectedQuick);
    }

    private void PaintCatalog()
    {
        for (int i = 0; i < catalogBorders.Length; i++)
            if (catalogBorders[i] != null)
                SetSkin(catalogBorders[i], selectedType.HasValue && (int)selectedType.Value == i
                    ? "Selected" : "Slot");
    }

    private void UpdateDetail()
    {
        if (detailName == null) return;
        bool has = selectedType.HasValue;
        detailIcon.enabled = has && icons != null;
        detailIcon.sprite = has && icons != null ? icons.GetIcon(selectedType.Value) : null;
        detailName.text = has ? ResourceIconLibrary.DisplayName(selectedType.Value).ToUpperInvariant()
            : "SELECT AN ITEM";
        detailCategory.color = has ? CategoryColor(selectedType.Value) : Gold;
        detailCategory.text = has ? (IsProcessed(selectedType.Value) ? "PROCESSED RESOURCE" : "RAW RESOURCE")
            : "BACKPACK";
        detailBody.text = has ? Description(selectedType.Value)
            : "Select a backpack slot or an item in the index to view its details.";
        detailCount.text = has ? "IN BACKPACK   " + inventory.Count(selectedType.Value) +
            "     /     STACK LIMIT   " + PlayerInventory.MaxStack : "INVENTORY SLOTS";
    }

    private static string Description(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood: return "Timber gathered from trees and logs. Useful for building and crafting.";
            case ResourceType.Stone: return "A common mineral found in stone deposits and scattered rocks.";
            case ResourceType.Leaf: return "Plant material used in basic crafting recipes.";
            case ResourceType.Iron: return "Raw iron ore that can be processed into iron fragments.";
            case ResourceType.IronFragment: return "Processed iron pieces used in more advanced recipes.";
            case ResourceType.IronBar: return "A refined iron ingot for advanced construction and crafting.";
            case ResourceType.Sulfur: return "A yellow mineral found in sulfur deposits.";
            case ResourceType.CookedSulfur: return "Sulfur that has been processed at a smelter.";
            case ResourceType.Charcoal: return "A dark carbon material produced by burning wood.";
            case ResourceType.Rope: return "Twisted fibers used in many crafting recipes.";
            case ResourceType.Leather: return "Prepared hide used for crafting and decoration.";
            case ResourceType.Hide: return "A rough animal hide that can be processed.";
            case ResourceType.Fat: return "A soft material collected from wildlife.";
            case ResourceType.Bone: return "A hard natural material collected from wildlife.";
            case ResourceType.Feather: return "A lightweight material collected from birds.";
            default: return "";
        }
    }

    public void BeginDrag(int index, bool split, Vector2 screenPosition)
    {
        if (!open || inventory == null || inventory.GetSlot(index).IsEmpty) return;
        dragIndex = index;
        splitDrag = split;
        ghost.sprite = icons != null ? icons.GetIcon(inventory.GetSlot(index).type) : null;
        ghost.gameObject.SetActive(ghost.sprite != null);
        ghost.transform.SetAsLastSibling();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            overlay, screenPosition, null, out Vector2 point);
        ghost.rectTransform.anchoredPosition = point;
    }

    public void Drop(int index)
    {
        if (dragIndex < 0 || inventory == null) return;
        inventory.Transfer(dragIndex, index, splitDrag);
        CancelDrag();
    }

    public void CancelDrag()
    {
        dragIndex = -1;
        if (ghost != null) ghost.gameObject.SetActive(false);
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Center(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect, float inset = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static Image ImageOf(RectTransform rect, Color color, bool raycast = false)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static RectTransform PanelAt(Transform parent, string name, float width, float x)
    {
        RectTransform panel = Rect(name, parent);
        Center(panel, new Vector2(width, 690), new Vector2(x, 0));
        Skin(panel, "Panel");
        return panel;
    }

    private void Heading(Transform parent, string value, Vector2 pos, float width)
    {
        string emblem = value == "SURVIVOR" ? "Survivor" : value == "BACKPACK" ? "Backpack" : "Index";
        RectTransform mark = Rect("Section emblem", parent);
        Center(mark, new Vector2(42, 42), pos + new Vector2(-width / 2 + 22, 0));
        Image markImage = ImageOf(mark, Color.white);
        markImage.sprite = ThemeSprite(emblem);
        Label(parent, value, new Vector2(width - 50, 38), pos + new Vector2(25, 0), 26, White,
            TextAlignmentOptions.Left, true);
        RectTransform rule = Rect("Section rule", parent);
        Center(rule, new Vector2(width - 12, 2), pos + new Vector2(0, -27));
        ImageOf(rule, Hex("557B70"));
        RectTransform tab = Rect("Section accent", parent);
        Center(tab, new Vector2(48, 4), pos + new Vector2(-width / 2 + 24, -27));
        ImageOf(tab, Gold);
    }

    private void Small(Transform parent, string value, Vector2 pos, float width)
    {
        Label(parent, value, new Vector2(width, 24), pos, 15, Muted,
            TextAlignmentOptions.Left, true);
    }

    private TextMeshProUGUI Label(Transform parent, string value, Vector2 size,
        Vector2 pos, float fontSize, Color color, TextAlignmentOptions alignment,
        bool bold = false)
    {
        RectTransform rect = Rect("Label", parent);
        Center(rect, size, pos);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }
}


