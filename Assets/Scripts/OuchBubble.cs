using UnityEngine;

/// <summary>
/// An "Ouch!" bubble over an NPC's head. It fades in, faces the camera, floats up a little and fades out.
/// A new bump on the same NPC replaces its bubble.
/// </summary>
public class OuchBubble : MonoBehaviour
{
    const float Lifetime = 1.2f, FadeIn = 0.15f, FadeOut = 0.4f, Height = 0.4f, Gap = 0.2f, Rise = 0.15f;

    SpriteRenderer look;
    Transform npc;
    float top, born;

    public static void Show(Sprite sprite, Collider npc)
    {
        foreach (OuchBubble old in FindObjectsByType<OuchBubble>())
            if (old.npc == npc.transform) Destroy(old.gameObject);

        OuchBubble bubble = new GameObject("Ouch").AddComponent<OuchBubble>();
        bubble.look = bubble.gameObject.AddComponent<SpriteRenderer>();
        bubble.look.sprite = sprite;
        bubble.npc = npc.transform;
        bubble.top = npc.bounds.max.y - npc.transform.position.y + Gap + Height * 0.5f;
        bubble.transform.localScale = Vector3.one * (Height / sprite.bounds.size.y);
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

        transform.SetPositionAndRotation(npc.position + Vector3.up * (top + Rise * age / Lifetime), Camera.main.transform.rotation);
        look.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(age / FadeIn, (Lifetime - age) / FadeOut)));
    }
}
