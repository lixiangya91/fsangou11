using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>鼠标拾取六边形格子：屏幕射线与水平面求交后取整。</summary>
    public static class HexPicker
    {
        public static bool TryPick(Camera camera, HexMap map, Vector3 screenPosition, float planeY, out HexCell cell)
        {
            cell = null;
            if (camera == null || map == null) return false;

            Ray ray = camera.ScreenPointToRay(screenPosition);
            // 起伏地形：先与给定高度求交得候选格，再用该格 TopY 重投影一次，收敛到正确的格子。
            if (!PickAt(ray, map, planeY, out cell)) return false;
            HexCell refined;
            if (PickAt(ray, map, cell.TopY, out refined)) cell = refined;
            return cell != null;
        }

        static bool PickAt(Ray ray, HexMap map, float planeY, out HexCell cell)
        {
            cell = null;
            Plane plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            float distance;
            if (!plane.Raycast(ray, out distance)) return false;

            Vector3 point = ray.GetPoint(distance);
            HexCoordinates coords = HexCoordinates.FromWorld(new Vector3(point.x, 0f, point.z), HexMetrics.OuterRadius);
            cell = map.Get(coords);
            return cell != null;
        }
    }
}
