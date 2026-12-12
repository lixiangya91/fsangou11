using System.Collections.Generic;
using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>把 HexMap 渲染成若干分块网格（chunk）。</summary>
    public class HexMapRenderer : MonoBehaviour
    {
        public HexMap Map;
        public Material TerrainMaterial;
        public int ChunkSize = 20;

        readonly List<GameObject> chunks = new List<GameObject>();

        public void Render(HexMap map, Material material)
        {
            Map = map;
            TerrainMaterial = material;
            Clear();

            Dictionary<string, List<HexCell>> groups = new Dictionary<string, List<HexCell>>();
            foreach (HexCell cell in map.Cells)
            {
                int col, row;
                cell.Coordinates.ToOffset(out col, out row);
                int cx = Mathf.FloorToInt(col / (float)ChunkSize);
                int cy = Mathf.FloorToInt(row / (float)ChunkSize);
                string key = cx + "_" + cy;

                List<HexCell> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<HexCell>();
                    groups[key] = list;
                }
                list.Add(cell);
            }

            foreach (KeyValuePair<string, List<HexCell>> kv in groups)
            {
                BuildChunk(kv.Value);
            }
        }

        void BuildChunk(List<HexCell> cells)
        {
            HexMeshBuilder builder = new HexMeshBuilder();
            for (int i = 0; i < cells.Count; i++)
            {
                builder.AddCell(cells[i], Map);
            }

            Mesh mesh = new Mesh();
            mesh.name = "HexChunk";
            mesh.SetVertices(builder.Vertices);
            mesh.SetTriangles(builder.Triangles, 0);
            mesh.SetColors(builder.Colors);
            mesh.SetUVs(0, builder.Uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();   // 法线贴图需要切线空间
            mesh.RecalculateBounds();

            GameObject go = new GameObject("HexChunk");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = TerrainMaterial;
            // 受光管线：地形既接收实时阴影（山体/立绘投影），也投射阴影（山峦自遮蔽）。
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            chunks.Add(go);
        }

        public void Clear()
        {
            for (int i = 0; i < chunks.Count; i++)
            {
                if (chunks[i] == null) continue;
                if (Application.isPlaying) Destroy(chunks[i]);
                else DestroyImmediate(chunks[i]);
            }
            chunks.Clear();
        }

        void OnDestroy()
        {
            Clear();
        }
    }
}
