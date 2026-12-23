using UnityEngine;

/// <summary>
/// PROCEDURAL MESH (Lecture 02): builds the forest ground from code with the Mesh API.
///
/// A grid of (resolution+1) x (resolution+1) vertices. The height of every vertex comes
/// from Perlin noise (hills), is flattened in the middle (the camp clearing) and lowered
/// around the pond. Two triangles per grid cell. UVs = world position / tileSize, so the
/// ground texture repeats (tiling).
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Size")]
    public float size = 140f;          // metres (square)
    public int resolution = 140;       // cells per side

    [Header("Hills")]
    public float hillHeight = 7f;
    public float noiseScale = 0.025f;
    public Vector2 noiseOffset = new Vector2(37.1f, 91.7f);

    [Header("Camp clearing (flat)")]
    public float clearingRadius = 16f;
    public float clearingBlend = 22f;

    [Header("Pond")]
    public Vector2 pondCenter = new Vector2(26f, 10f);
    public float pondRadius = 9f;
    public float pondDepth = 1.6f;

    [Header("Texture")]
    public float tileSize = 4f;        // one texture repeat every 4 metres

    void Awake()
    {
        // The editor tool already generated and saved the mesh. Only build it if it is missing.
        if (GetComponent<MeshFilter>().sharedMesh == null)
            GetComponent<MeshFilter>().sharedMesh = Generate();
    }

    /// <summary>Height of the ground at a world position (x, z). Also used to place objects.</summary>
    public float HeightAt(float x, float z)
    {
        // Two octaves of Perlin noise = big hills + small bumps.
        float n = Mathf.PerlinNoise(x * noiseScale + noiseOffset.x, z * noiseScale + noiseOffset.y);
        n += 0.35f * Mathf.PerlinNoise(x * noiseScale * 3f + noiseOffset.y, z * noiseScale * 3f + noiseOffset.x);
        float height = n * hillHeight;

        // Flat clearing: 0 inside clearingRadius, full hills after clearingRadius + clearingBlend.
        float distanceFromCamp = new Vector2(x, z).magnitude;
        float hills = Mathf.SmoothStep(0f, 1f, (distanceFromCamp - clearingRadius) / clearingBlend);
        height *= hills;

        // Pond: a smooth bowl.
        float distanceFromPond = Vector2.Distance(new Vector2(x, z), pondCenter);
        float bowl = 1f - Mathf.SmoothStep(0f, 1f, distanceFromPond / pondRadius);
        height -= bowl * pondDepth;

        return height;
    }

    public Mesh Generate()
    {
        int vertsPerSide = resolution + 1;
        var vertices = new Vector3[vertsPerSide * vertsPerSide];
        var uvs = new Vector2[vertices.Length];
        var lightmapUVs = new Vector2[vertices.Length];   // second UV set for baked lighting
        var triangles = new int[resolution * resolution * 6];

        // 1) Vertices + UVs
        for (int row = 0; row < vertsPerSide; row++)
        {
            for (int col = 0; col < vertsPerSide; col++)
            {
                float x = -size / 2f + size * col / resolution;
                float z = -size / 2f + size * row / resolution;
                int i = row * vertsPerSide + col;
                vertices[i] = new Vector3(x, HeightAt(x, z), z);
                uvs[i] = new Vector2(x / tileSize, z / tileSize);
                lightmapUVs[i] = new Vector2((float)col / resolution, (float)row / resolution);  // 0..1, no overlaps
            }
        }

        // 2) Triangles (clockwise when seen from above = facing up in Unity)
        int t = 0;
        for (int row = 0; row < resolution; row++)
        {
            for (int col = 0; col < resolution; col++)
            {
                int bottomLeft = row * vertsPerSide + col;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + vertsPerSide;
                int topRight = topLeft + 1;

                triangles[t++] = bottomLeft; triangles[t++] = topLeft; triangles[t++] = topRight;
                triangles[t++] = bottomLeft; triangles[t++] = topRight; triangles[t++] = bottomRight;
            }
        }

        // 3) Build the mesh. More than 65 535 vertices needs 32-bit indices.
        var mesh = new Mesh { name = "ProceduralTerrain" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.uv2 = lightmapUVs;
        mesh.RecalculateNormals();   // smooth normals from the triangle faces
        mesh.RecalculateTangents();  // needed for the normal map
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
        return mesh;
    }
}
