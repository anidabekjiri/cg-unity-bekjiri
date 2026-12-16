using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GableTriangle : MonoBehaviour
{
private void OnEnable()
{
BuildTriangle();
}

private void OnValidate()
{
BuildTriangle();
}

private void BuildTriangle()
{
Mesh mesh = new Mesh();
mesh.name = "Cabin Gable Triangle";

mesh.vertices = new Vector3[]
{
new Vector3(-1.9f, 0f, 0f),
new Vector3(0f, 1.75f, 0f),
new Vector3(1.9f, 0f, 0f),

new Vector3(-1.9f, 0f, 0.15f),
new Vector3(0f, 1.75f, 0.15f),
new Vector3(1.9f, 0f, 0.15f)
};

mesh.triangles = new int[]
{
0, 1, 2,
3, 5, 4,
0, 3, 4, 0, 4, 1,
1, 4, 5, 1, 5, 2,
2, 5, 3, 2, 3, 0
};

mesh.RecalculateNormals();

GetComponent<MeshFilter>().sharedMesh = mesh;
}
}
