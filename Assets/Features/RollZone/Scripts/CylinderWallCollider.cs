using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.RollZone
{
    [RequireComponent(typeof(MeshCollider))]
    [ExecuteInEditMode]
    public class CylinderWallCollider : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _radius = 2f;
        [SerializeField, Min(0.01f)] private float _height = 1f;
        [SerializeField, Min(0.001f)] private float _thickness = 0.1f;
        [SerializeField, Range(8, 64)] private int _segments = 32;

        private MeshCollider _meshCollider;

        private void Awake() => Generate();

        private void OnValidate() => Generate();

        [Button("Regenerate Mesh")]
        public void Generate()
        {
            if (_meshCollider == null)
                _meshCollider = GetComponent<MeshCollider>();

            if (_meshCollider == null)
                return;

            _meshCollider.sharedMesh = BuildMesh();
            _meshCollider.convex = false;
        }

        private Mesh BuildMesh()
        {
            int n = _segments;
            float outerR = _radius;
            float innerR = Mathf.Max(0.0001f, _radius - _thickness);

            // 4 rings × n vertices:
            //   [0 .. n-1]     bottom outer
            //   [n .. 2n-1]    top outer
            //   [2n .. 3n-1]   bottom inner
            //   [3n .. 4n-1]   top inner
            var vertices = new Vector3[n * 4];

            for (int i = 0; i < n; i++)
            {
                float angle = i * Mathf.PI * 2f / n;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                vertices[i]         = new Vector3(cos * outerR, 0,       sin * outerR);
                vertices[n + i]     = new Vector3(cos * outerR, _height, sin * outerR);
                vertices[2 * n + i] = new Vector3(cos * innerR, 0,       sin * innerR);
                vertices[3 * n + i] = new Vector3(cos * innerR, _height, sin * innerR);
            }

            // 4 faces (outer wall, inner wall, top cap, bottom cap) × n quads × 2 triangles × 3 indices
            var triangles = new int[n * 4 * 6];
            int t = 0;

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;

                // Outer wall — normals point outward (CCW from outside)
                triangles[t++] = i;          triangles[t++] = n + i;        triangles[t++] = n + next;
                triangles[t++] = i;          triangles[t++] = n + next;     triangles[t++] = next;

                // Inner wall — normals point inward (reversed winding)
                triangles[t++] = 2*n + i;    triangles[t++] = 3*n + next;   triangles[t++] = 3*n + i;
                triangles[t++] = 2*n + i;    triangles[t++] = 2*n + next;   triangles[t++] = 3*n + next;

                // Top cap — outer ring to inner ring
                triangles[t++] = n + i;      triangles[t++] = 3*n + i;      triangles[t++] = 3*n + next;
                triangles[t++] = n + i;      triangles[t++] = 3*n + next;   triangles[t++] = n + next;

                // Bottom cap — inner ring to outer ring
                triangles[t++] = i;          triangles[t++] = 2*n + next;   triangles[t++] = 2*n + i;
                triangles[t++] = i;          triangles[t++] = next;         triangles[t++] = 2*n + next;
            }

            var mesh = new Mesh { name = "CylinderWall" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 1f, 0.5f, 0.3f);
            DrawGizmoRing(_radius, 0f);
            DrawGizmoRing(_radius, _height);
            DrawGizmoRing(_radius - _thickness, 0f);
            DrawGizmoRing(_radius - _thickness, _height);

            Gizmos.color = new Color(0f, 1f, 0.5f, 0.15f);
            int lines = Mathf.Min(_segments, 16);
            for (int i = 0; i < lines; i++)
            {
                float angle = i * Mathf.PI * 2f / lines;
                var bottom = transform.TransformPoint(new Vector3(Mathf.Cos(angle) * _radius, 0, Mathf.Sin(angle) * _radius));
                var top    = transform.TransformPoint(new Vector3(Mathf.Cos(angle) * _radius, _height, Mathf.Sin(angle) * _radius));
                Gizmos.DrawLine(bottom, top);
            }
        }

        private void DrawGizmoRing(float r, float y)
        {
            int steps = Mathf.Min(_segments, 64);
            for (int i = 0; i < steps; i++)
            {
                float a0 = i       * Mathf.PI * 2f / steps;
                float a1 = (i + 1) * Mathf.PI * 2f / steps;
                var p0 = transform.TransformPoint(new Vector3(Mathf.Cos(a0) * r, y, Mathf.Sin(a0) * r));
                var p1 = transform.TransformPoint(new Vector3(Mathf.Cos(a1) * r, y, Mathf.Sin(a1) * r));
                Gizmos.DrawLine(p0, p1);
            }
        }
    }
}
