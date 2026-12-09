using UnityEngine;

/// <summary>Builds a tube mesh along a thrown-water arc, from this transform forward and down to the street.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterArc : MonoBehaviour
{
    [SerializeField] float speed = 4f;
    [SerializeField] float angle = 30f;
    [SerializeField] float drop = 0.8f;
    [SerializeField] float startRadius = 0.06f;
    [SerializeField] float endRadius = 0.12f;
    [SerializeField] int segments = 24;
    [SerializeField] int sides = 12;
    [SerializeField] Transform splash;

    void Start()
    {
        float g = -Physics.gravity.y;
        float vUp = speed * Mathf.Sin(angle * Mathf.Deg2Rad);
        float vForward = speed * Mathf.Cos(angle * Mathf.Deg2Rad);
        float landTime = (vUp + Mathf.Sqrt(vUp * vUp + 2 * g * drop)) / g;

        Vector3[] vertices = new Vector3[(segments + 1) * (sides + 1)];
        Vector3[] normals = new Vector3[vertices.Length];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[segments * sides * 6];

        for (int i = 0; i <= segments; i++)
        {
            float v = (float)i / segments;
            float t = v * landTime;
            Vector3 center = new Vector3(0, vUp * t - g * t * t / 2, vForward * t);
            Vector3 tangent = new Vector3(0, vUp - g * t, vForward).normalized;
            Vector3 up = Vector3.Cross(tangent, Vector3.right);
            float radius = Mathf.Lerp(startRadius, endRadius, v);

            for (int j = 0; j <= sides; j++)
            {
                float a = (float)j / sides * Mathf.PI * 2;
                Vector3 normal = Vector3.right * Mathf.Cos(a) + up * Mathf.Sin(a);
                int k = i * (sides + 1) + j;
                vertices[k] = center + normal * radius;
                normals[k] = normal;
                uvs[k] = new Vector2((float)j / sides, v);
            }
        }

        int n = 0;
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j;
                int b = a + sides + 1;
                triangles[n++] = a; triangles[n++] = b; triangles[n++] = a + 1;
                triangles[n++] = a + 1; triangles[n++] = b; triangles[n++] = b + 1;
            }

        Mesh mesh = new Mesh { name = "Water Arc", vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
        GetComponent<MeshFilter>().mesh = mesh;

        if (splash != null)
            splash.localPosition = new Vector3(0, -drop, vForward * landTime);
    }
}
