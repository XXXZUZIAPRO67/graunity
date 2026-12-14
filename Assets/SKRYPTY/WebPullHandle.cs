using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class WebPullHandle : MonoBehaviour
{
    public Transform spiderTransform;
    public float maxPullDistance = 0.5f;

    private XRGrabInteractable grab;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
    }

    void LateUpdate()
    {
        if (spiderTransform == null) return;

        // Ogranicza maksymalne rozciągnięcie nitki, żeby nie odleciała na kilometr
        Vector3 offset = transform.position - spiderTransform.position;
        if (offset.magnitude > maxPullDistance)
        {
            transform.position = spiderTransform.position + offset.normalized * maxPullDistance;
        }
    }
}