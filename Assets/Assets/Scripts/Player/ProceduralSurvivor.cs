using UnityEngine;

// Joint animation for the original, primitive-based survivor.
public class ProceduralSurvivor : MonoBehaviour
{
    public Transform leftHip, rightHip, leftKnee, rightKnee, leftShoulder, rightShoulder;
    private CharacterController controller;
    private float phase, blend;

    void Awake() => controller = GetComponentInParent<CharacterController>();

    void Update()
    {
        if (controller == null) return;
        Vector3 velocity = controller.velocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 3f), Time.deltaTime * 6f);
        phase += Time.deltaTime * Mathf.Lerp(7f, 12f, Mathf.Clamp01(speed / 6f));
        float swing = Mathf.Sin(phase) * blend;
        if (leftHip) leftHip.localRotation = Quaternion.Euler(swing * 30f, 0, 0);
        if (rightHip) rightHip.localRotation = Quaternion.Euler(-swing * 30f, 0, 0);
        if (leftKnee) leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0, -swing) * 32f, 0, 0);
        if (rightKnee) rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0, swing) * 32f, 0, 0);
        if (leftShoulder) leftShoulder.localRotation = Quaternion.Euler(-swing * 25f, 0, -5f);
        if (rightShoulder) rightShoulder.localRotation = Quaternion.Euler(swing * 25f, 0, 5f);
    }
}
