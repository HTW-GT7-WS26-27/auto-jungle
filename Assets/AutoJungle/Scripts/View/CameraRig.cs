using UnityEngine;

namespace AutoJungle
{
    /// <summary>Fixed three-quarter framing per phase, with smooth moves and trauma-based shake.</summary>
    public class CameraRig : MonoBehaviour
    {
        public enum Pose { Title, Shop, Battle }
        [System.Serializable] public struct View { public Vector3 LookAt; public float Pitch, Distance; }
        [SerializeField] View title, shop, battle;
        [Tooltip("How far the title view swings from side to side, in degrees")] [SerializeField] float titleSwing = 28;
        Camera cam; Pose pose; Vector3 look; float pitch, dist, yaw, trauma;

        void Awake() => cam = GetComponent<Camera>();
        public void Set(Pose p) => pose = p;
        public void Shake(float amount) => trauma = Mathf.Min(1, trauma + amount);
        public void Snap() { Goal(out look, out pitch, out dist, out yaw); Apply(); }

        void Goal(out Vector3 l, out float p, out float d, out float y)
        {
            float wide = Mathf.Max(1, 1.7f / cam.aspect);
            var v = pose == Pose.Title ? title : pose == Pose.Shop ? shop : battle;
            l = v.LookAt; p = v.Pitch; d = v.Distance * wide; y = pose == Pose.Title ? Mathf.Sin(Time.unscaledTime * .12f) * titleSwing : 0;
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
