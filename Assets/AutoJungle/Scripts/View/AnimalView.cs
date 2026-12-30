using UnityEngine;

namespace AutoJungle
{
    /// <summary>An animal in the scene: authored clips plus procedural lunge, squash, flash and death.</summary>
    public class AnimalView : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("baseColorFactor");

        [System.NonSerialized] public OwnedAnimal Owned; [System.NonSerialized] public UnitSpec Spec; [System.NonSerialized] public Unit Unit;
        [System.NonSerialized] public Vector3 Target, Facing = Vector3.forward;
        [System.NonSerialized] public bool Dragging;
        /// <summary>Drawn small and sunk into the ground, for a Hidden animal.</summary>
        [System.NonSerialized] public bool Ghost;
        public bool Gone { get; private set; }

        [SerializeField] Transform model;
        [SerializeField] Animation anim;
        [SerializeField] Renderer[] renderers;
        [SerializeField] GameObject bubble;
        [SerializeField] float size = .78f;
        [SerializeField] string startClip = "idle";
        MaterialPropertyBlock block;
        float pop = 1, popVel, flash, lunge, dying = -1, hop, ghost;
        Color flashColor; string clip; Vector3 lungeDir;

        public float Height => size * 1.45f;
        public Vector3 Centre => transform.position + Vector3.up * (size * .7f);

        void Awake()
        {
            block = new MaterialPropertyBlock(); Target = transform.position; Facing = transform.forward;
            if (anim) foreach (AnimationState s in anim) s.wrapMode = Gesture(s.name) ? WrapMode.Once : WrapMode.Loop;
        }

        void OnEnable()
        {
            clip = null; Play(startClip);
            if (anim) foreach (AnimationState s in anim) if (s.name == startClip) s.normalizedTime = Random.value;
        }

        /// <summary>Size by star level. <paramref name="factor"/> shrinks summons such as Chicklings.</summary>
        public void SetSize(int star, bool boss, float factor = 1) => size = (boss ? 1.65f : .78f + .13f * (star - 1)) * factor;

        /// <summary>One-shot clips, which play once and restart when asked again.</summary>
        static bool Gesture(string clipName) => clipName == "positive" || clipName == "negative";

        public void Play(string name, float fade = .12f)
        {
            if (!anim || clip == name && !Gesture(name)) return;
            clip = name;
            if (Gesture(name)) anim.Rewind(name);
            anim.CrossFade(name, fade);
        }

        public void Pop(float amount = .25f) { pop = 1 + amount; popVel = 0; }
        public void Flash(Color c, float strength = 1) { flashColor = c; flash = strength; }
        public void Lunge(Vector3 dir) { lungeDir = dir.normalized; lunge = 1; }
        public void Hop(float height = 1) => hop = height;
        public void Die() { dying = 0; if (bubble) bubble.SetActive(false); }
        /// <summary>Back from the dead: a revival or regrowth.</summary>
        public void Revive()
        {
            dying = -1; Gone = false; gameObject.SetActive(true); model.localRotation = Quaternion.identity; Pop(.6f); Hop(1);
        }
        public void Snap() { transform.position = Target; transform.rotation = Quaternion.LookRotation(Facing); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            transform.position = Dragging ? Vector3.Lerp(transform.position, Target, 1 - Mathf.Exp(-25 * dt)) : Vector3.Lerp(transform.position, Target, 1 - Mathf.Exp(-16 * dt));
            if (Facing.sqrMagnitude > .001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Facing), 1 - Mathf.Exp(-10 * dt));

            // Damped spring back to normal size.
            popVel += (1 - pop) * 320 * dt; popVel *= Mathf.Exp(-13 * dt); pop += popVel * dt;
            lunge = Mathf.MoveTowards(lunge, 0, dt * 4.5f);
            hop = Mathf.MoveTowards(hop, 0, dt * 2.2f);
            ghost = Mathf.MoveTowards(ghost, Ghost ? 1 : 0, dt * 5);
            float y = Mathf.Sin(hop * Mathf.PI) * .6f + (Dragging ? .5f : 0) - ghost * size * .5f;
            float shrink = 1 - ghost * .45f;
            if (dying >= 0)
            {
                dying += dt * 2.4f;
                shrink = Mathf.Max(0, 1 - dying * dying); y += Mathf.Sin(Mathf.Min(1, dying) * Mathf.PI) * .9f;
                model.localRotation = Quaternion.Euler(-120 * dying, 0, 60 * dying);
                if (dying >= 1) { Gone = true; gameObject.SetActive(false); return; }
            }
            model.position = transform.position + lungeDir * (Mathf.Sin(lunge * Mathf.PI) * .55f) + Vector3.up * y;
            model.localScale = new Vector3(2 - pop, pop, 2 - pop) * (size * shrink);

            if (flash > 0)
            {
                flash = Mathf.Max(0, flash - dt * 6);
                block.SetColor(BaseColor, Color.Lerp(Color.white, flashColor * 2.2f, flash));
                foreach (var r in renderers) r.SetPropertyBlock(flash > 0 ? block : null);
            }
            if (!bubble) return;
            if (Unit == null) bubble.SetActive(false);
            if (Unit != null && dying < 0)
            {
                bool on = Unit.Shield > Unit.MaxHp * .01f;
                if (on != bubble.activeSelf) bubble.SetActive(on);
                if (on)
                {
                    var cam = Camera.main.transform;
                    bubble.transform.SetPositionAndRotation(Centre - cam.forward * size, cam.rotation);
                    bubble.transform.localScale = Vector3.one * (size * (2f + .06f * Mathf.Sin(Time.time * 5)));
                }
            }
        }
    }
}
