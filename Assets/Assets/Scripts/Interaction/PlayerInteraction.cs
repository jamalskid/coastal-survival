using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(0.1f)] private float interactionRange = 3.2f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    public Interactable CurrentTarget { get; private set; }

    private void Awake()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;
    }

    private void Update()
    {
        Interactable next = FindTarget();

        if (next != CurrentTarget)
        {
            if (CurrentTarget != null)
                CurrentTarget.SetFocused(false);

            CurrentTarget = next;

            if (CurrentTarget != null)
                CurrentTarget.SetFocused(true);
        }

        if (CurrentTarget != null && Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            CurrentTarget.Interact(this);
        }
    }

    private Interactable FindTarget()
    {
        if (viewCamera == null)
            return null;

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 reachOrigin = transform.position + Vector3.up;
        float rayLength = Vector3.Distance(ray.origin, reachOrigin) + interactionRange;

        RaycastHit[] hits = Physics.RaycastAll(
            ray, rayLength, interactionLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            // The first non-player collider blocks objects behind it.
            if (Vector3.Distance(reachOrigin, hit.point) > interactionRange)
                return null;

            return hit.collider.GetComponentInParent<Interactable>();
        }

        return null;
    }

    private void OnDisable()
    {
        if (CurrentTarget != null)
            CurrentTarget.SetFocused(false);

        CurrentTarget = null;
    }
}
