using UnityEngine;

public class FireGlow : MonoBehaviour
{
    public Transform flame;
    public Light lightSource;
    Vector3 original;
    void Start() { if(flame) original=flame.localScale; }
    void Update()
    {
        float flicker=1f+Mathf.Sin(Time.time*13f)*.08f+Mathf.Sin(Time.time*21f)*.04f;
        if(flame) flame.localScale=original*flicker;
        if(lightSource) lightSource.intensity=2.3f*flicker;
    }
}

