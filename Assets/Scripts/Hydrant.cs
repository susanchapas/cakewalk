using UnityEngine;

/// <summary>When the dog bumps the hydrant, water starts pouring from its spout in an arc and never stops.</summary>
public class Hydrant : MonoBehaviour
{
    [SerializeField] GameObject stream;
    [SerializeField] Vector3 spoutOffset = new Vector3(0, 0.6f, 0.33f);

    bool flowing;

    public void Spout()
    {
        if (flowing)
            return;

        flowing = true;
        Instantiate(stream, transform.TransformPoint(spoutOffset), transform.rotation, transform);
    }
}
