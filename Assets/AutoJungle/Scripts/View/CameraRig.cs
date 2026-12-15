using UnityEngine;

namespace AutoJungle
{
    /// <summary>Fixed three-quarter framing per phase, with smooth moves and trauma-based shake.</summary>
    public class CameraRig : MonoBehaviour
    {
        public enum Pose { Title, Shop, Battle }
        Camera cam; Pose pose; Vector3 look; float pitch, dist, yaw, trauma;

        public void Init(Camera c) { cam = c; cam.fieldOfView = 30; Goal(out look, out pitch, out dist, out yaw); }
        public void Set(Pose p) => pose = p;
        public void Shake(float amount) => trauma = Mathf.Min(1, trauma + amount);
        public void Snap() { Goal(out look, out pitch, out dist, out yaw); Apply(); }

        void Goal(out Vector3 l, out float p, out float d, out float y)
        {
            float wide = Mathf.Max(1, 1.7f / cam.aspect);
            switch (pose)
            {
                case Pose.Title: l = new Vector3(0, 1.6f, 0); p = 22; d = 27 * wide; y = Mathf.Sin(Time.unscaledTime * .12f) * 28; break;
                case Pose.Shop: l = new Vector3(0, 0, -3.4f); p = 47; d = 31 * wide; y = 0; break;
                default: l = new Vector3(0, 0, -.1f); p = 44; d = 25.5f * wide; y = 0; break;
            }
        }

        void LateUpdate()
        {
            Goal(out var l, out var p, out var d, out var y);
            float k = 1 - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            look = Vector3.Lerp(look, l, k); pitch = Mathf.Lerp(pitch, p, k); dist = Mathf.Lerp(dist, d, k); yaw = Mathf.Lerp(yaw, y, k);
            trauma = Mathf.Max(0, trauma - Time.deltaTime * 1.8f);
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            float s = trauma * trauma * .35f, t = Time.time * 28;
            var shake = rot * new Vector3(Mathf.PerlinNoise(t, 0) - .5f, Mathf.PerlinNoise(0, t) - .5f, 0) * s;
            cam.transform.SetPositionAndRotation(look - rot * Vector3.forward * dist + shake, rot);
        }
    }
}
