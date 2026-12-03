using UnityEngine;

namespace NeonRhythm
{
    public class TileView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer meshRenderer;

        private static readonly int IconTypeId = Shader.PropertyToID("_IconType");
        private static readonly int HitGlowId = Shader.PropertyToID("_HitGlow");
        private static readonly int LocalTintId = Shader.PropertyToID("_LocalTint");

        private MaterialPropertyBlock _mpb;
        private Vector3 _basePosition;
        private float _dipOffset;
        private float _dipVelocity;
        private float _hitGlow;
        private Color _localTint = Color.white;
        private float _iconType;

        public int NoteIndex { get; private set; }
        public TileNote NoteData { get; private set; }

        public void ConfigureRenderer(MeshRenderer targetRenderer)
        {
            meshRenderer = targetRenderer;
        }

        private void Awake()
        {
            if (meshRenderer == null)
            {
                meshRenderer = GetComponentInChildren<MeshRenderer>();
            }

            _mpb = new MaterialPropertyBlock();
        }

        public void Initialize(int noteIndex, TileNote note, Vector3 worldPos, float normalWidth, float wideWidth, float tileLength, float tileThickness)
        {
            NoteIndex = noteIndex;
            NoteData = note;
            _basePosition = worldPos;
            _dipOffset = 0f;
            _dipVelocity = 0f;
            _hitGlow = 0f;

            transform.position = worldPos;

            float width = note.tileType == TileType.WidePhaseSwitch ? wideWidth : normalWidth;
            transform.localScale = new Vector3(width, tileThickness, tileLength);

            _iconType = note.tileType == TileType.Normal ? 0f : 1f;
            if (note.tileType == TileType.BoostSwirl)
            {
                _localTint = new Color(1.1f, 1.15f, 1.35f, 1f);
            }
            else if (note.tileType == TileType.WidePhaseSwitch)
            {
                _localTint = new Color(1.15f, 1.15f, 1.15f, 1f);
            }
            else
            {
                _localTint = Color.white;
            }

            ApplyPropertyBlock();
        }

        public void PlayHitAnimation(bool isPerfect)
        {
            _dipOffset = -0.20f;
            _dipVelocity = 2.4f;
            _hitGlow = isPerfect ? 1.85f : 1.1f;
            ApplyPropertyBlock();
        }

        private void Update()
        {
            bool dirty = false;

            if (Mathf.Abs(_dipOffset) > 0.001f || Mathf.Abs(_dipVelocity) > 0.001f)
            {
                // Critically damped-like spring back to rest Y
                _dipVelocity += (-_dipOffset * 95f - _dipVelocity * 14f) * Time.deltaTime;
                _dipOffset += _dipVelocity * Time.deltaTime;
                if (Mathf.Abs(_dipOffset) < 0.002f && Mathf.Abs(_dipVelocity) < 0.01f)
                {
                    _dipOffset = 0f;
                    _dipVelocity = 0f;
                }

                Vector3 pos = _basePosition;
                pos.y += _dipOffset;
                transform.position = pos;
            }

            if (_hitGlow > 0.001f)
            {
                _hitGlow = Mathf.MoveTowards(_hitGlow, 0f, Time.deltaTime * 3.8f);
                dirty = true;
            }

            if (dirty)
            {
                ApplyPropertyBlock();
            }
        }

        private void ApplyPropertyBlock()
        {
            if (meshRenderer == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            meshRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(IconTypeId, _iconType);
            _mpb.SetFloat(HitGlowId, _hitGlow);
            _mpb.SetColor(LocalTintId, _localTint);
            meshRenderer.SetPropertyBlock(_mpb);
        }
    }
}
