using UnityEditor;
using UnityEngine;

namespace Features.RollZone
{
    [CustomEditor(typeof(CylinderWallCollider))]
    public class CylinderWallColliderEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(4);

            if (GUILayout.Button("Regenerate Mesh", GUILayout.Height(28)))
            {
                var wall = (CylinderWallCollider)target;
                wall.Generate();
                EditorUtility.SetDirty(wall);
            }

            var meshCollider = ((CylinderWallCollider)target).GetComponent<MeshCollider>();
            if (meshCollider != null && meshCollider.sharedMesh != null)
            {
                EditorGUILayout.HelpBox(
                    $"Mesh: {meshCollider.sharedMesh.vertexCount} verts  |  " +
                    $"{meshCollider.sharedMesh.triangles.Length / 3} tris",
                    MessageType.None);
            }
        }
    }
}
