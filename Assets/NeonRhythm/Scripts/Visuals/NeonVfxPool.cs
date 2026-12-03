using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythm
{
    public class NeonVfxPool : MonoBehaviour
    {
        private class ActiveVfx
        {
            public MeshRenderer renderer;
            public int mode; // 1 = ring, 3 = diamond, 4 = crystal shard, 5 = boost column
            public float age;
            public float lifetime;
            public Vector3 startPos;
            public Vector3 velocity;
            public Vector3 rotAxis;
            public float startScale;
            public float endScale;
            public Color color;
        }

        [Header("Assets")]
        [SerializeField] private Mesh quadMesh;
        [SerializeField] private Mesh shardMesh;
        [SerializeField] private Material additiveVfxMaterial;
        [SerializeField] private Material shardMaterial;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionIntensity");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int UseGlobalThemeId = Shader.PropertyToID("_UseGlobalTheme");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private readonly List<MeshRenderer> _quadPool = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _shardPool = new List<MeshRenderer>();
        private readonly List<ActiveVfx> _active = new List<ActiveVfx>();
        private MaterialPropertyBlock _mpb;

        public void Configure(Mesh quad, Mesh shard, Material additiveMat, Material crystalShardMat)
        {
            quadMesh = quad;
            shardMesh = shard;
            additiveVfxMaterial = additiveMat;
            shardMaterial = crystalShardMat;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            Prewarm();
        }

        private void Prewarm()
        {
            if (quadMesh != null && additiveVfxMaterial != null && _quadPool.Count == 0)
            {
                for (int i = 0; i < 48; i++)
                {
                    _quadPool.Add(CreatePoolObject("VfxQuad_" + i, quadMesh, additiveVfxMaterial));
                }
            }

            if (shardMesh != null && shardMaterial != null && _shardPool.Count == 0)
            {
                for (int i = 0; i < 48; i++)
                {
                    _shardPool.Add(CreatePoolObject("VfxShard_" + i, shardMesh, shardMaterial));
                }
            }
        }

        private MeshRenderer CreatePoolObject(string objName, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return mr;
        }

        public void ClearAllActive()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Recycle(_active[i]);
            }

            _active.Clear();
        }

        public void SpawnShockwave(Vector3 pos, bool isPerfect)
        {
            SpawnQuadEffect(
                pos + new Vector3(0f, 0.04f, 0f),
                Quaternion.Euler(90f, 0f, 0f),
                1,
                0.42f,
                isPerfect ? 1.8f : 1.4f,
                isPerfect ? 4.4f : 3.2f,
                isPerfect ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.85f, 1f, 1f, 0.7f));

            if (isPerfect)
            {
                SpawnQuadEffect(
                    pos + new Vector3(0f, 0.06f, 0f),
                    Quaternion.Euler(90f, 0f, 0f),
                    1,
                    0.56f,
                    1.2f,
                    3.8f,
                    new Color(0.5f, 1f, 1f, 0.75f));
            }
        }

        public void SpawnPerfectHologram(Vector3 pos)
        {
            for (int i = 0; i < 2; i++)
            {
                MeshRenderer mr = RentQuad();
                if (mr == null) return;

                mr.transform.position = pos + new Vector3(0f, 0.25f + i * 0.28f, 0f);
                mr.transform.rotation = Quaternion.Euler(22f, 0f, 0f);

                _active.Add(new ActiveVfx
                {
                    renderer = mr,
                    mode = 3,
                    age = 0f,
                    lifetime = 0.55f + i * 0.1f,
                    startPos = mr.transform.position,
                    velocity = new Vector3(0f, 3.6f + i * 0.9f, 0f),
                    startScale = 1.15f + i * 0.25f,
                    endScale = 1.65f + i * 0.25f,
                    color = new Color(0.7f, 0.98f, 1f, 0.95f)
                });
            }
        }

        public void SpawnBoostColumn(Vector3 pos)
        {
            MeshRenderer mr = RentQuad();
            if (mr == null) return;

            mr.transform.position = pos + new Vector3(0f, 4.5f, 0f);
            mr.transform.rotation = Quaternion.identity;

            _active.Add(new ActiveVfx
            {
                renderer = mr,
                mode = 2,
                age = 0f,
                lifetime = 0.45f,
                startPos = mr.transform.position,
                velocity = Vector3.zero,
                startScale = 1.8f,
                endScale = 2.6f,
                color = new Color(0.4f, 1f, 1f, 0.95f)
            });
        }

        public void SpawnCrystalBurst(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                MeshRenderer mr = RentShard();
                if (mr == null) return;

                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                float speed = Random.Range(4.5f, 10.5f);
                Vector3 vel = new Vector3(Mathf.Cos(angle) * speed, Random.Range(4.0f, 9.5f), Mathf.Sin(angle) * speed + 4f);

                mr.transform.position = pos + new Vector3(Random.Range(-0.5f, 0.5f), 0.25f, Random.Range(-0.3f, 0.3f));
                mr.transform.rotation = Random.rotation;
                float s = Random.Range(0.18f, 0.42f);

                _active.Add(new ActiveVfx
                {
                    renderer = mr,
                    mode = 4,
                    age = 0f,
                    lifetime = Random.Range(0.55f, 0.9f),
                    startPos = mr.transform.position,
                    velocity = vel,
                    rotAxis = Random.onUnitSphere * 360f,
                    startScale = s,
                    endScale = 0.02f,
                    color = Color.white
                });
            }
        }

        private void SpawnQuadEffect(Vector3 pos, Quaternion rot, int mode, float lifetime, float startScale, float endScale, Color col)
        {
            MeshRenderer mr = RentQuad();
            if (mr == null) return;

            mr.transform.position = pos;
            mr.transform.rotation = rot;
            mr.transform.localScale = Vector3.one * startScale;

            _active.Add(new ActiveVfx
            {
                renderer = mr,
                mode = mode,
                age = 0f,
                lifetime = lifetime,
                startPos = pos,
                velocity = Vector3.zero,
                startScale = startScale,
                endScale = endScale,
                color = col
            });
        }

        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveVfx item = _active[i];
                item.age += Time.deltaTime;
                float p = Mathf.Clamp01(item.age / Mathf.Max(0.01f, item.lifetime));

                if (p >= 1f)
                {
                    Recycle(item);
                    _active.RemoveAt(i);
                    continue;
                }

                if (item.mode == 4)
                {
                    item.velocity.y -= 18f * Time.deltaTime;
                    item.renderer.transform.position += item.velocity * Time.deltaTime;
                    item.renderer.transform.Rotate(item.rotAxis * Time.deltaTime);
                    float s = Mathf.Lerp(item.startScale, item.endScale, p * p);
                    item.renderer.transform.localScale = Vector3.one * s;
                }
                else if (item.mode == 2)
                {
                    float width = Mathf.Lerp(item.startScale, item.endScale, p);
                    item.renderer.transform.localScale = new Vector3(width, 11f, 1f);
                    Color c = item.color;
                    c.a *= (1f - p);
                    ApplyQuadMpb(item.renderer, 2f, p, c, 3.2f);
                }
                else
                {
                    if (item.velocity.sqrMagnitude > 0.001f)
                    {
                        item.renderer.transform.position += item.velocity * Time.deltaTime;
                    }

                    float s = Mathf.Lerp(item.startScale, item.endScale, 1f - (1f - p) * (1f - p));
                    item.renderer.transform.localScale = Vector3.one * s;
                    ApplyQuadMpb(item.renderer, item.mode, p, item.color, item.mode == 3 ? 3.4f : 2.8f);
                }
            }
        }

        private void ApplyQuadMpb(MeshRenderer mr, float mode, float progress, Color col, float emission)
        {
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            mr.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, col);
            _mpb.SetFloat(EmissionId, emission);
            _mpb.SetFloat(ModeId, mode);
            _mpb.SetFloat(UseGlobalThemeId, 1f);
            _mpb.SetFloat(ProgressId, progress);
            mr.SetPropertyBlock(_mpb);
        }

        private MeshRenderer RentQuad()
        {
            if (_quadPool.Count > 0)
            {
                int last = _quadPool.Count - 1;
                MeshRenderer mr = _quadPool[last];
                _quadPool.RemoveAt(last);
                mr.gameObject.SetActive(true);
                return mr;
            }

            if (quadMesh != null && additiveVfxMaterial != null)
            {
                MeshRenderer mr = CreatePoolObject("VfxQuadExtra", quadMesh, additiveVfxMaterial);
                mr.gameObject.SetActive(true);
                return mr;
            }

            return null;
        }

        private MeshRenderer RentShard()
        {
            if (_shardPool.Count > 0)
            {
                int last = _shardPool.Count - 1;
                MeshRenderer mr = _shardPool[last];
                _shardPool.RemoveAt(last);
                mr.gameObject.SetActive(true);
                return mr;
            }

            if (shardMesh != null && shardMaterial != null)
            {
                MeshRenderer mr = CreatePoolObject("VfxShardExtra", shardMesh, shardMaterial);
                mr.gameObject.SetActive(true);
                return mr;
            }

            return null;
        }

        private void Recycle(ActiveVfx item)
        {
            if (item.renderer == null)
            {
                return;
            }

            item.renderer.gameObject.SetActive(false);
            if (item.mode == 4)
            {
                _shardPool.Add(item.renderer);
            }
            else
            {
                _quadPool.Add(item.renderer);
            }
        }
    }
}
