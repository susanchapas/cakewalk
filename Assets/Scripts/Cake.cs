using UnityEngine;

/// <summary>The cake in the wagon, in frosted layers. Each hit knocks off one layer and updates the HUD meter.</summary>
public class Cake : MonoBehaviour
{
    [SerializeField] CakeMeter meter;
    [SerializeField] int layers = 5;
    [SerializeField] float hitCooldown = 1f;

    public int LayersLeft { get; private set; }

    float lastHit = -Mathf.Infinity;

    void Start()
    {
        LayersLeft = layers;
        meter.Show(LayersLeft, false);
    }

    public bool Hit()
    {
        if (LayersLeft == 0 || Time.time < lastHit + hitCooldown)
            return false;

        lastHit = Time.time;
        LayersLeft--;
        meter.Show(LayersLeft, true);
        return true;
    }
}
