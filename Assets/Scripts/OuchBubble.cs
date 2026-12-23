using UnityEngine;

/// <summary>
/// A bump bubble over an NPC's head. Like the bark burst, it sits at a fixed depth from the camera, on the line from
/// the camera through the top of the NPC, so nothing hides it and it is always the same size on screen.
/// It fades in and out. A new bump on the same NPC replaces its bubble.
/// </summary>
public class OuchBubble : MonoBehaviour
{
    const float Lifetime = 1.2f, FadeIn = 0.15f, FadeOut = 0.4f, Depth = 2f, ScreenSize = 0.07f, Gap = 0.2f;

    SpriteRenderer look;
    Collider npc;
    float born;

    public static void Show(Sprite sprite, Collider npc)
    {
        foreach (OuchBubble old in FindObjectsByType<OuchBubble>())
            if (old.npc == npc) Destroy(old.gameObject);

        OuchBubble bubble = new GameObject("Bump Bubble").AddComponent<OuchBubble>();
        bubble.look = bubble.gameObject.AddComponent<SpriteRenderer>();
        bubble.look.sprite = sprite;
        bubble.npc = npc;
        bubble.born = Time.time;
        bubble.LateUpdate();
    }

    void LateUpdate()
    {
        float age = Time.time - born;
        if (age >= Lifetime || !npc)
        {
            Destroy(gameObject);
            return;
        }

        Transform cam = Camera.main.transform;
        Vector3 head = npc.bounds.center + Vector3.up * (npc.bounds.extents.y + Gap);
        Vector3 ray = (head - cam.position).normalized;
        float height = 2f * Depth * Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad) * ScreenSize;
        transform.SetPositionAndRotation(cam.position + ray * (Depth / Vector3.Dot(ray, cam.forward)) + cam.up * (height * 0.5f), cam.rotation);
        transform.localScale = Vector3.one * (height / look.sprite.bounds.size.y);
        look.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(age / FadeIn, (Lifetime - age) / FadeOut)));
    }
}
