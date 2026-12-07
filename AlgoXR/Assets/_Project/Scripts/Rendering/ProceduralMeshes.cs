using UnityEngine;

namespace AlgoXR.Rendering
{
    /// <summary>Meshes generated in code so the project works before any Blender assets exist.</summary>
    public static class ProceduralMeshes
    {
        private static Mesh s_cube;

        /// <summary>
        /// Unit cube centred on the origin: 24 vertices (4 per face, so each face has
        /// its own flat normal for crisp lighting) and 12 triangles.
        /// </summary>
        public static Mesh Cube()
        {
            if (s_cube != null)
            {
                return s_cube;
            }

            Vector3[] faceNormals = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            var vertices = new Vector3[24];
            var normals = new Vector3[24];
            var triangles = new int[36];

            for (int f = 0; f < 6; f++)
            {
                Vector3 n = faceNormals[f];
                // Two axes spanning the face.
                Vector3 u = f < 2 ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                Vector3 c = n * 0.5f;
                int vi = f * 4;
                vertices[vi + 0] = c - u * 0.5f - v * 0.5f;
                vertices[vi + 1] = c - u * 0.5f + v * 0.5f;
                vertices[vi + 2] = c + u * 0.5f + v * 0.5f;
                vertices[vi + 3] = c + u * 0.5f - v * 0.5f;
                for (int k = 0; k < 4; k++)
                {
                    normals[vi + k] = n;
                }
                int ti = f * 6;
                // With v = n × u, the order 0→1→2 runs counter-clockwise seen from outside,
                // so we emit 0→2→1 / 0→3→2 to get Unity's clockwise front faces.
                triangles[ti + 0] = vi + 0;
                triangles[ti + 1] = vi + 2;
                triangles[ti + 2] = vi + 1;
                triangles[ti + 3] = vi + 0;
                triangles[ti + 4] = vi + 3;
                triangles[ti + 5] = vi + 2;
            }

            s_cube = new Mesh { name = "AlgoXR Procedural Cube", vertices = vertices, normals = normals, triangles = triangles };
            s_cube.RecalculateBounds();
            return s_cube;
        }
    }
}
