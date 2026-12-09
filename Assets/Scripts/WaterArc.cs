using UnityEngine;

/// <summary>Builds an even-width tube mesh along a thrown-water arc, from this transform forward and down to the ground where it lands.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterArc : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float angle = 30f;
    [SerializeField] float radius = 0.12f;
    [SerializeField] float textureLength = 4.5f;
    [SerializeField] Color tint = new Color(0.05f, 0.6f, 0.91f);
    [SerializeField] int segments = 48;
    [SerializeField] int sides = 16;
    [SerializeField] GameObject splash;

    float g, vUp, vForward;

    void Start()
    {
        g = -Physics.gravity.y;
        vUp = speed * Mathf.Sin(angle * Mathf.Deg2Rad);
        vForward = speed * Mathf.Cos(angle * Mathf.Deg2Rad);
        float drop = transform.localPosition.y;
        Vector3 guess = transform.TransformPoint(0, 0, vForward * TimeToFall(drop));
        if (Physics.Raycast(guess, Vector3.down, out RaycastHit ground, drop * 3, ~0, QueryTriggerInteraction.Ignore))
            drop = transform.position.y - ground.point.y;
        float endTime = TimeToFall(drop + radius);

        Vector3[] vertices = new Vector3[(segments + 1) * (sides + 1)];
        Vector3[] normals = new Vector3[vertices.Length];
        Vector2[] uvs = new Vector2[vertices.Length];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[segments * sides * 6];

        float distance = 0;
        Vector3 previous = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments * endTime;
            Vector3 center = new Vector3(0, vUp * t - g * t * t / 2, vForward * t);
            Vector3 tangent = new Vector3(0, vUp - g * t, vForward).normalized;
            Vector3 up = Vector3.Cross(tangent, Vector3.right);
            distance += Vector3.Distance(previous, center);
            previous = center;

            for (int j = 0; j <= sides; j++)
            {
                float a = (float)j / sides * Mathf.PI * 2;
                Vector3 normal = Vector3.right * Mathf.Cos(a) + up * Mathf.Sin(a);
                int k = i * (sides + 1) + j;
                vertices[k] = center + normal * radius;
                normals[k] = normal;
                uvs[k] = new Vector2((float)j / sides, distance / textureLength);
                colors[k] = tint;
            }
        }

        int n = 0;
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j;
                int b = a + sides + 1;
                triangles[n++] = a; triangles[n++] = a + 1; triangles[n++] = b;
                triangles[n++] = a + 1; triangles[n++] = b + 1; triangles[n++] = b;
            }

        Mesh mesh = new Mesh { name = "Water Arc", vertices = vertices, normals = normals, uv = uvs, colors = colors, triangles = triangles };
        GetComponent<MeshFilter>().mesh = mesh;

        Vector3 landing = new Vector3(0, -drop, vForward * TimeToFall(drop));
        Instantiate(splash, transform.TransformPoint(landing), transform.rotation, transform);
    }

    float TimeToFall(float height)
    {
        return (vUp + Mathf.Sqrt(vUp * vUp + 2 * g * height)) / g;
    }
}
