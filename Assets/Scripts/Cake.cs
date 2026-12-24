using UnityEngine;

/// <summary>
/// The cake in the wagon, in frosted layers. A puddle or pothole knocks off one layer; a car that touches the dog
/// or the wagon honks, knocks off carHitLayers and shoves the dog back; a pedestrian the dog bumps into knocks off pedestrianHitLayers
/// and says the next line in bumpBubbles, in order. A street cat says catBubble instead.
/// Each hit updates the HUD meter. At 0 layers the game over screen opens. During the dog's zoomies nothing hits.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Cake : MonoBehaviour
{
    [SerializeField] CakeMeter meter;
    [SerializeField] GameOverScreen gameOver;
    [SerializeField] int layers = 5;
    [SerializeField] int carHitLayers = 2;
    [SerializeField] int pedestrianHitLayers = 1;
    [SerializeField] float hitCooldown = 1f;
    [SerializeField] Sprite[] bumpBubbles;
    [SerializeField] Sprite catBubble;

    public int LayersLeft { get; private set; }

    readonly Collider[] touching = new Collider[16];
    CharacterController body;
    DogController dog;
    float lastHit = -Mathf.Infinity;
    bool touchingCar, touchingPerson;
    int nextBubble;

    void Start()
    {
        body = GetComponent<CharacterController>();
        dog = GetComponent<DogController>();
        LayersLeft = layers;
        meter.Show(LayersLeft, false);
    }

    void FixedUpdate()
    {
        float scale = transform.lossyScale.x;
        Vector3 centre = transform.TransformPoint(body.center);
        Vector3 up = transform.up * Mathf.Max(0f, body.height * 0.5f - body.radius) * scale;
        int count = Physics.OverlapCapsuleNonAlloc(centre - up, centre + up, (body.radius + body.skinWidth) * scale + 0.05f, touching, ~0, QueryTriggerInteraction.Ignore);
        Collider car = null, person = null;
        for (int i = 0; i < count; i++)
        {
            if (touching[i].GetComponentInParent<CarDriver>()) car = touching[i];
            if (touching[i].CompareTag("NPC")) person = touching[i];
        }
        if (car) dog.Knockback(car.bounds.center);
        if (car && !touchingCar) HitByCar(car);
        else if (person && !touchingPerson)
        {
            Hit(pedestrianHitLayers);
            if (person.GetComponentInParent<StreetCat>()) { if (catBubble) OuchBubble.Show(catBubble, person); }
            else if (bumpBubbles.Length > 0) OuchBubble.Show(bumpBubbles[nextBubble++ % bumpBubbles.Length], person);
        }
        touchingCar = car;
        touchingPerson = person;
    }

    public bool HitByCar(Collider car)
    {
        car.GetComponentInParent<CarDriver>().Honk();
        return Hit(carHitLayers);
    }

    public bool Hit(int lost = 1)
    {
        if (LayersLeft == 0 || dog.Zoomies || Time.time < lastHit + hitCooldown)
            return false;

        lastHit = Time.time;
        LayersLeft = Mathf.Max(0, LayersLeft - lost);
        meter.Show(LayersLeft, true);
        if (LayersLeft == 0)
            gameOver.Show();
        return true;
    }
}
