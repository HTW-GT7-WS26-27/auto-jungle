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
        public bool Gone { get; private set; }

        [SerializeField] Transform model;
        [SerializeField] Animation anim;
        [SerializeField] Renderer[] renderers;
        [SerializeField] GameObject bubble;
        [SerializeField] float size = .78f;
        [SerializeField] string startClip = "idle";
        MaterialPropertyBlock block;
        float pop = 1, popVel, flash, lunge, dying = -1, hop;
        Color flashColor; string clip; Vector3 lungeDir;
        readonly System.Collections.Generic.List<SpriteRenderer> aura = new System.Collections.Generic.List<SpriteRenderer>();
        int auraRings; Color auraColor;

        public float Height => size * 1.45f;
        public Vector3 Centre => transform.position + Vector3.up * (size * .7f);

        void Awake()
        {
            block = new MaterialPropertyBlock(); Target = transform.position; Facing = transform.forward;
            foreach (AnimationState s in anim) s.wrapMode = s.name.StartsWith("gesture") ? WrapMode.Once : WrapMode.Loop;
        }

        void OnEnable()
        {
            clip = null; Play(startClip);
            foreach (AnimationState s in anim) if (s.name == startClip) s.normalizedTime = Random.value;
        }

        public void SetSize(int star, bool boss) => size = boss ? 1.65f : .78f + .13f * (star - 1);

        /// <summary>Glowing rings on the ground under the animal, to mark an upgrade. Zero rings hides them.</summary>
        public void SetAura(SpriteRenderer prefab, int rings, Color color)
        {
            if (!prefab) rings = 0;
            auraRings = rings; auraColor = color;
            while (aura.Count < rings)
            {
                var r = Instantiate(prefab, transform); r.transform.localPosition = Vector3.up * (.02f + .005f * aura.Count);
                r.transform.localRotation = Quaternion.Euler(90, 0, 0); aura.Add(r);
            }
            for (int i = 0; i < aura.Count; i++) aura[i].gameObject.SetActive(i < rings);
        }

        public void Play(string name, float fade = .12f)
        {
            if (clip == name && !name.StartsWith("gesture")) return;
            clip = name;
            if (name.StartsWith("gesture")) anim.Rewind(name);
            anim.CrossFade(name, fade);
        }

        public void Pop(float amount = .25f) { pop = 1 + amount; popVel = 0; }
        public void Flash(Color c, float strength = 1) { flashColor = c; flash = strength; }
        public void Lunge(Vector3 dir) { lungeDir = dir.normalized; lunge = 1; }
        public void Hop(float height = 1) => hop = height;
        public void Die() { dying = 0; bubble.SetActive(false); }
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
            float y = Mathf.Sin(hop * Mathf.PI) * .6f + (Dragging ? .5f : 0);
            float shrink = 1;
            if (dying >= 0)
            {
                dying += dt * 2.4f;
                shrink = Mathf.Max(0, 1 - dying * dying); y += Mathf.Sin(Mathf.Min(1, dying) * Mathf.PI) * .9f;
                model.localRotation = Quaternion.Euler(-120 * dying, 0, 60 * dying);
                if (dying >= 1) { Gone = true; gameObject.SetActive(false); return; }
            }
            for (int i = 0; i < auraRings; i++)
            {
                // Rings breathe out of step with each other, so two of them read as a ripple.
                float wave = Mathf.Sin(Time.time * 3 + i * Mathf.PI);
                aura[i].transform.localScale = Vector3.one * (size * (1.6f + .4f * i + .05f * wave) * shrink);
                var c = auraColor; c.a = (.95f - .3f * i + .05f * wave) * shrink; aura[i].color = c;
            }
            model.position = transform.position + lungeDir * (Mathf.Sin(lunge * Mathf.PI) * .55f) + Vector3.up * y;
            model.localScale = new Vector3(2 - pop, pop, 2 - pop) * (size * shrink);

            if (flash > 0)
            {
                flash = Mathf.Max(0, flash - dt * 6);
                block.SetColor(BaseColor, Color.Lerp(Color.white, flashColor * 2.2f, flash));
                foreach (var r in renderers) r.SetPropertyBlock(flash > 0 ? block : null);
            }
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
