using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public abstract void Interact(PlayerInteraction interactor);

    public virtual void SetFocused(bool focused) { }
}
