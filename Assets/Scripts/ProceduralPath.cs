using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralPath : MonoBehaviour
{
public float pathWidth = 1.2f;

private Mesh pathMesh;

private void OnEnable()
{
BuildPath();
}

private void OnValidate()
{
if (isActiveAndEnabled)
BuildPath();
}

private void BuildPath()
{
Vector3[] points =
{
new Vector3(0f, 0.03f, 3.2f),
new Vector3(-0.35f, 0.03f, 2.2f),
new Vector3(0.25f, 0.03f, 1.1f),
new Vector3(0.45f, 0.03f, 0f),
new Vector3(-0.25f, 0.03f, -1.2f),
new Vector3(-0.5f, 0.03f, -2.5f),
new Vector3(0f, 0.03f, -10f)
};

Vector3[] vertices = new Vector3[points.Length * 2];
Vector2[] uv = new Vector2[vertices.Length];
int[] triangles = new int[(points.Length - 1) * 6];

for (int i = 0; i < points.Length; i++)
{
Vector3 direction;

if (i == 0)
direction = points[i + 1] - points[i];
else if (i == points.Length - 1)
direction = points[i] - points[i - 1];
else
direction = points[i + 1] - points[i - 1];

Vector3 side = Vector3.Cross(
Vector3.up, direction.normalized
).normalized;

vertices[i * 2] =
points[i] + side * pathWidth / 2f;

vertices[i * 2 + 1] =
points[i] - side * pathWidth / 2f;

uv[i * 2] = new Vector2(0, i);
uv[i * 2 + 1] = new Vector2(1, i);

if (i < points.Length - 1)
{
int t = i * 6;
int v = i * 2;

triangles[t] = v;
triangles[t + 1] = v + 1;
triangles[t + 2] = v + 2;

triangles[t + 3] = v + 1;
triangles[t + 4] = v + 3;
triangles[t + 5] = v + 2;
}
}

if (pathMesh == null)
pathMesh = new Mesh();

pathMesh.Clear();
pathMesh.vertices = vertices;
pathMesh.triangles = triangles;
pathMesh.uv = uv;
pathMesh.RecalculateNormals();

GetComponent<MeshFilter>().sharedMesh = pathMesh;
}
}