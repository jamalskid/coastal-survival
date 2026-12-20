using UnityEngine;
using UnityEngine.UI;

public class StaminaBarUI : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Image fillImage;

    private void Update()
    {
        if (player == null || fillImage == null)
            return;

        // The sprite includes transparent space around the bar and bolt.
        float stamina = Mathf.Clamp01(player.StaminaNormalized);
        fillImage.fillAmount = stamina;
    }
}

