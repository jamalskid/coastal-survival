using UnityEngine;

[CreateAssetMenu(menuName = "Inventory/Resource Icon Library")]
public class ResourceIconLibrary : ScriptableObject
{
    public Sprite[] icons = new Sprite[15];

    public Sprite GetIcon(ResourceType type)
    {
        int index = (int)type;
        return icons != null && index >= 0 && index < icons.Length
            ? icons[index] : null;
    }

    public static string DisplayName(ResourceType type)
    {
        string value = type.ToString();
        string result = "";
        for (int i = 0; i < value.Length; i++)
        {
            if (i > 0 && char.IsUpper(value[i])) result += " ";
            result += value[i];
        }
        return result;
    }
}
