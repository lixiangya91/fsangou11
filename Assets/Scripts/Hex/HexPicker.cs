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
