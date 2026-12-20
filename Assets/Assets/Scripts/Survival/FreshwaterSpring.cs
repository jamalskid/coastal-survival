using UnityEngine;

public class FreshwaterSpring : Interactable
{
    public override void Interact(PlayerInteraction interactor)
    {
        if(SurvivalGame.Instance) SurvivalGame.Instance.Drink();
    }
}

