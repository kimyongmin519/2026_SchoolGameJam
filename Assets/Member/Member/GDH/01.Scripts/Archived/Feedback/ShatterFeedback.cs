using GGMLib.CoreLibrary;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 지금 보이는 스프라이트를 삼각형 조각으로 쪼개 사방으로 터뜨린다.
    /// 조각마다 오브젝트를 만들지 않고 메시 하나로 그려서 한꺼번에 많이 죽어도 가볍다.
    /// MeshRenderer의 머티리얼은 Sprites-Default를 쓴다. Sprite 셰이더그래프는 SpriteRenderer가 아니면 보이지 않는다.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ShatterFeedback : AbstractFeedback
    {
        private const int VerticesPerShard = 3;
        private static readonly int MainTexHash = Shader.PropertyToID("_MainTex");

        private struct Shard
        {
            public Vector2 center;
            public Vector2 corner0, corner1, corner2;
            public Vector2 direction;
            public float speed;
            public float spin;
        }

        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("가로세로로 나누는 칸 수. 칸마다 조각이 2개 나온다.")]
        [SerializeField, Range(1, 10)] private int gridSize = 4;
        [Tooltip("조각 모양의 불규칙한 정도 (0 = 반듯한 격자)")]
        [SerializeField, Range(0f, 0.45f)] private float irregularity = 0.35f;

        [Header("Time")]
        [Tooltip("전체 시간. EnemyData의 DeathDuration보다 길면 중간에 끊긴다.")]
        [SerializeField, Min(0.05f)] private float duration = 0.45f;
        [Tooltip("터지기 전에 금이 간 채로 멈춰 있는 시간")]
        [SerializeField, Min(0f)] private float crackTime = 0.08f;

        [Tooltip("금이 간 동안 조각에 곱하는 색")]
        [SerializeField, ColorUsage(true, true)] private Color crackColor = Color.red;

        [Header("Motion")]
        [Tooltip("금이 갔을 때 조각 사이가 벌어지는 거리")]
        [SerializeField, Min(0f)] private float crackGap = 0.04f;
        [SerializeField, Min(0f)] private float minSpeed = 3f;
        [SerializeField, Min(0f)] private float maxSpeed = 7f;
        [Tooltip("클수록 빨리 튀어나갔다가 금방 느려진다.")]
        [SerializeField, Min(0.01f)] private float drag = 5f;
        [Tooltip("초당 최대 회전 각도")]
        [SerializeField, Min(0f)] private float maxSpin = 540f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propertyBlock;
        private Mesh mesh;
        private Shard[] shards;
        private Vector2[] gridPoints;
        private Vector3[] vertices;
        private Vector2[] uvs;
        private Color[] colors;

        private float elapsed;
        private bool isPlaying;
        private bool isCracking;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
        }

        public override void CreateFeedback()
        {
            Sprite sprite = spriteRenderer.sprite;
            if (sprite == null) return;

            // 죽지 않은 적까지 메시를 들고 있지 않도록 처음 터질 때 만든다.
            if (mesh == null) CreateMesh();

            CopyRendererSettings(sprite);
            BuildShards(sprite);

            elapsed = 0f;
            isPlaying = true;
            isCracking = crackTime > 0f;
            SetShardColor(isCracking ? spriteRenderer.color * crackColor : spriteRenderer.color);
            MoveShards();

            spriteRenderer.enabled = false;
            meshRenderer.enabled = true;
        }

        public override void StopFeedback()
        {
            isPlaying = false;
            if (meshRenderer != null) meshRenderer.enabled = false;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
        }

        private void Update()
        {
            if (!isPlaying) return;

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                // 원래 스프라이트는 적이 제거될 때까지 숨겨 두고, 풀로 돌아갈 때 StopFeedback에서 다시 켠다.
                isPlaying = false;
                meshRenderer.enabled = false;
                return;
            }

            if (isCracking && elapsed >= crackTime)
            {
                isCracking = false;
                SetShardColor(spriteRenderer.color);
            }

            MoveShards();
        }

        private void OnDisable()
        {
            StopFeedback();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private void CreateMesh()
        {
            int shardCount = gridSize * gridSize * 2;
            int vertexCount = shardCount * VerticesPerShard;

            shards = new Shard[shardCount];
            gridPoints = new Vector2[(gridSize + 1) * (gridSize + 1)];
            vertices = new Vector3[vertexCount];
            uvs = new Vector2[vertexCount];
            colors = new Color[vertexCount];

            int[] triangles = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++) triangles[i] = i;

            mesh = new Mesh { name = "Sprite Shards" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = triangles;

            GetComponent<MeshFilter>().sharedMesh = mesh;
            propertyBlock = new MaterialPropertyBlock();
        }

        private void CopyRendererSettings(Sprite sprite)
        {
            Transform visual = spriteRenderer.transform;
            transform.SetPositionAndRotation(visual.position, visual.rotation);
            transform.localScale = visual.localScale;

            meshRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            meshRenderer.sortingOrder = spriteRenderer.sortingOrder;

            propertyBlock.SetTexture(MainTexHash, sprite.texture);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        private void BuildShards(Sprite sprite)
        {
            BuildGridPoints();

            Rect rect = sprite.textureRect;
            Vector2 textureSize = new(sprite.texture.width, sprite.texture.height);
            Vector2 pivot = sprite.pivot - sprite.textureRectOffset;
            Vector2 flip = new(spriteRenderer.flipX ? -1f : 1f, spriteRenderer.flipY ? -1f : 1f);
            Vector2 burstCenter = ToLocal(new Vector2(0.5f, 0.5f));

            int index = 0;
            for (int y = 0; y < gridSize; y++)
            {
                for (int x = 0; x < gridSize; x++)
                {
                    Vector2 bottomLeft = GetGridPoint(x, y);
                    Vector2 bottomRight = GetGridPoint(x + 1, y);
                    Vector2 topLeft = GetGridPoint(x, y + 1);
                    Vector2 topRight = GetGridPoint(x + 1, y + 1);

                    // 대각선 방향을 섞어 조각이 규칙적으로 보이지 않게 한다.
                    if (Random.value < 0.5f)
                    {
                        AddShard(bottomLeft, topLeft, topRight);
                        AddShard(bottomLeft, topRight, bottomRight);
                    }
                    else
                    {
                        AddShard(bottomLeft, topLeft, bottomRight);
                        AddShard(topLeft, topRight, bottomRight);
                    }
                }
            }

            mesh.SetUVs(0, uvs);
            return;

            // 0~1로 나타낸 스프라이트 안의 위치를 오브젝트 기준 좌표로 바꾼다.
            Vector2 ToLocal(Vector2 point)
            {
                return (Vector2.Scale(point, rect.size) - pivot) / sprite.pixelsPerUnit * flip;
            }

            void AddShard(Vector2 a, Vector2 b, Vector2 c)
            {
                Vector2 localA = ToLocal(a);
                Vector2 localB = ToLocal(b);
                Vector2 localC = ToLocal(c);
                Vector2 center = (localA + localB + localC) / 3f;
                Vector2 outward = (center - burstCenter).normalized;

                shards[index] = new Shard
                {
                    center = center,
                    corner0 = localA - center,
                    corner1 = localB - center,
                    corner2 = localC - center,
                    direction = (outward + Random.insideUnitCircle * 0.5f).normalized,
                    speed = Random.Range(minSpeed, maxSpeed),
                    spin = Random.Range(-maxSpin, maxSpin)
                };

                int vertex = index * VerticesPerShard;
                uvs[vertex] = (rect.position + Vector2.Scale(a, rect.size)) / textureSize;
                uvs[vertex + 1] = (rect.position + Vector2.Scale(b, rect.size)) / textureSize;
                uvs[vertex + 2] = (rect.position + Vector2.Scale(c, rect.size)) / textureSize;
                index++;
            }
        }

        // 격자점을 조금씩 어긋나게 놓는다. 테두리는 원래 윤곽이 유지되도록 그대로 둔다.
        private void BuildGridPoints()
        {
            for (int y = 0; y <= gridSize; y++)
            {
                for (int x = 0; x <= gridSize; x++)
                {
                    float offsetX = x > 0 && x < gridSize ? Random.Range(-irregularity, irregularity) : 0f;
                    float offsetY = y > 0 && y < gridSize ? Random.Range(-irregularity, irregularity) : 0f;
                    gridPoints[y * (gridSize + 1) + x] = new Vector2(x + offsetX, y + offsetY) / gridSize;
                }
            }
        }

        private Vector2 GetGridPoint(int x, int y) => gridPoints[y * (gridSize + 1) + x];

        private void SetShardColor(Color color)
        {
            for (int i = 0; i < colors.Length; i++) colors[i] = color;
            mesh.SetColors(colors);
        }

        private void MoveShards()
        {
            float burstTime = Mathf.Max(0f, elapsed - crackTime);
            float progress = burstTime / Mathf.Max(0.01f, duration - crackTime);
            float scale = 1f - progress * progress;
            float distancePerSpeed = (1f - Mathf.Exp(-drag * burstTime)) / drag;

            for (int i = 0; i < shards.Length; i++)
            {
                Shard shard = shards[i];
                Vector2 position = shard.center + shard.direction * (crackGap + shard.speed * distancePerSpeed);

                float angle = shard.spin * burstTime * Mathf.Deg2Rad;
                float cos = Mathf.Cos(angle) * scale;
                float sin = Mathf.Sin(angle) * scale;

                int vertex = i * VerticesPerShard;
                vertices[vertex] = position + Rotate(shard.corner0, cos, sin);
                vertices[vertex + 1] = position + Rotate(shard.corner1, cos, sin);
                vertices[vertex + 2] = position + Rotate(shard.corner2, cos, sin);
            }

            mesh.SetVertices(vertices);
            mesh.RecalculateBounds();
        }

        private static Vector2 Rotate(Vector2 point, float cos, float sin)
        {
            return new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);
        }
    }
}
