using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Entry point — add this component to any GameObject in an empty scene.
/// It builds the entire game at runtime: arena, balls, UI, camera, physics.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class GameBootstrap : MonoBehaviour
{
    [Header("Match")]
    public float matchDuration  = 30f;
    public float hitStopSeconds = 0.08f;

    [Header("Arena (world units)")]
    public float arenaHalfW = 8.5f;
    public float arenaHalfH = 4.6f;

    [Header("Balls")]
    public int   ballsPerTeam = 50;
    public float ballRadius   = 0.26f;

    // ── Shared assets ─────────────────────────────────────────────────────────
    PhysicsMaterial2D bouncyMat;
    Sprite            circleSprite;
    Sprite            squareSprite;

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        Application.targetFrameRate = 60;

        bouncyMat    = CreateBouncyMaterial();
        circleSprite = CreateCircleSprite(64);
        squareSprite = CreateSquareSprite();

        SetupCamera();
        BuildArena();

        var gm = CreateGameManager();
        BuildUI(gm);

        SpawnBalls();

        // GameManager.Start() sets MatchActive = true one frame later
    }

    // ── Camera ────────────────────────────────────────────────────────────────

    void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.orthographic      = true;
        cam.orthographicSize  = arenaHalfH + 0.8f;
        cam.backgroundColor   = new Color(0.06f, 0.06f, 0.09f);
        cam.transform.position = Vector3.back * 10f;
    }

    // ── Physics material ──────────────────────────────────────────────────────

    PhysicsMaterial2D CreateBouncyMaterial()
    {
        var mat        = new PhysicsMaterial2D("BallBounce");
        mat.bounciness = 1f;
        mat.friction   = 0f;
        return mat;
    }

    // ── Arena walls ───────────────────────────────────────────────────────────

    void BuildArena()
    {
        float t = 0.4f; // wall thickness

        var root = new GameObject("Arena");

        // Floor/ceiling
        BuildWall(root.transform, "Top",
            new Vector2(0f,  arenaHalfH + t * 0.5f),
            new Vector2(arenaHalfW * 2f + t * 2f, t));

        BuildWall(root.transform, "Bottom",
            new Vector2(0f, -arenaHalfH - t * 0.5f),
            new Vector2(arenaHalfW * 2f + t * 2f, t));

        // Side walls
        BuildWall(root.transform, "Left",
            new Vector2(-arenaHalfW - t * 0.5f, 0f),
            new Vector2(t, arenaHalfH * 2f));

        BuildWall(root.transform, "Right",
            new Vector2( arenaHalfW + t * 0.5f, 0f),
            new Vector2(t, arenaHalfH * 2f));

        // Mid-line visual (no collider)
        BuildMidLine(root.transform);
    }

    void BuildWall(Transform parent, string id, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Wall_" + id);
        go.transform.SetParent(parent);
        go.transform.position   = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var col            = go.AddComponent<BoxCollider2D>();
        col.size           = Vector2.one; // scale handles real-world size
        col.sharedMaterial = bouncyMat;

        var sr         = go.AddComponent<SpriteRenderer>();
        sr.sprite      = squareSprite;
        sr.color       = new Color(0.18f, 0.18f, 0.26f);
        sr.sortingOrder = -2;
    }

    void BuildMidLine(Transform parent)
    {
        var go = new GameObject("MidLine");
        go.transform.SetParent(parent);
        go.transform.position   = Vector3.zero;
        go.transform.localScale = new Vector3(0.04f, arenaHalfH * 2f, 1f);

        var sr         = go.AddComponent<SpriteRenderer>();
        sr.sprite      = squareSprite;
        sr.color       = new Color(1f, 1f, 1f, 0.06f);
        sr.sortingOrder = -1;
    }

    // ── Game Manager ──────────────────────────────────────────────────────────

    GameManager CreateGameManager()
    {
        var go = new GameObject("GameManager");
        var gm = go.AddComponent<GameManager>();
        gm.matchDuration  = matchDuration;
        gm.hitStopSeconds = hitStopSeconds;
        return gm;
    }

    // ── UI ────────────────────────────────────────────────────────────────────

    void BuildUI(GameManager gm)
    {
        // Canvas
        var canvasGo = new GameObject("Canvas");
        var canvas   = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // Timer (top-center, large)
        gm.timerText = MakeText(canvasGo.transform, "Timer",
            new Vector2(0.5f, 1f), new Vector2(0f, -55f),
            new Vector2(160f, 80f), "30", 64, FontStyle.Bold, Color.white);

        // Status (top-center, smaller)
        gm.statusText = MakeText(canvasGo.transform, "Status",
            new Vector2(0.5f, 1f), new Vector2(0f, -118f),
            new Vector2(500f, 40f), "BLUE 50  vs  50 RED", 22, FontStyle.Normal,
            new Color(0.85f, 0.85f, 0.85f));

        // Team labels (sides)
        MakeText(canvasGo.transform, "LabelBlue",
            new Vector2(0f, 1f), new Vector2(90f, -50f),
            new Vector2(160f, 40f), "BLUE", 28, FontStyle.Bold,
            new Color(0.25f, 0.6f, 1f));

        MakeText(canvasGo.transform, "LabelRed",
            new Vector2(1f, 1f), new Vector2(-90f, -50f),
            new Vector2(160f, 40f), "RED", 28, FontStyle.Bold,
            new Color(1f, 0.28f, 0.2f));

        // Winner announcement (center, hidden initially)
        gm.winnerText = MakeText(canvasGo.transform, "Winner",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 0f),
            new Vector2(700f, 120f), "BLUE WINS!", 82, FontStyle.Bold, Color.white);
        gm.winnerText.gameObject.SetActive(false);
        AddOutline(gm.winnerText.gameObject, new Color(0f, 0f, 0f, 0.8f));

        // Skill legend (bottom)
        MakeText(canvasGo.transform, "LegendBlue",
            new Vector2(0f, 0f), new Vector2(10f, 52f),
            new Vector2(400f, 44f), "Blue:  Dash  +  Shockwave", 18, FontStyle.Normal,
            new Color(0.4f, 0.7f, 1f));

        MakeText(canvasGo.transform, "LegendRed",
            new Vector2(1f, 0f), new Vector2(-10f, 52f),
            new Vector2(400f, 44f), "Red:  Shield  +  Magnet", 18, FontStyle.Normal,
            new Color(1f, 0.5f, 0.4f)).alignment = TextAnchor.MiddleRight;
    }

    Text MakeText(Transform parent, string objName,
                  Vector2 anchor, Vector2 anchoredPos, Vector2 size,
                  string content, int fontSize, FontStyle style, Color color)
    {
        var go   = new GameObject(objName);
        go.transform.SetParent(parent, false);

        var rt             = go.AddComponent<RectTransform>();
        rt.anchorMin       = anchor;
        rt.anchorMax       = anchor;
        rt.pivot           = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta       = size;

        var t          = go.AddComponent<Text>();
        t.text         = content;
        t.fontSize     = fontSize;
        t.fontStyle    = style;
        t.color        = color;
        t.alignment    = TextAnchor.MiddleCenter;
        t.font         = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        return t;
    }

    void AddOutline(GameObject go, Color outlineColor)
    {
        var outline = go.AddComponent<Outline>();
        outline.effectColor    = outlineColor;
        outline.effectDistance = new Vector2(3f, -3f);
    }

    // ── Ball spawning ─────────────────────────────────────────────────────────

    void SpawnBalls()
    {
        BallRegistry.Clear();

        // Team 0 (Blue) spawns in left half, Team 1 (Red) in right half
        SpawnTeam(0, -arenaHalfW * 0.5f);
        SpawnTeam(1,  arenaHalfW * 0.5f);
    }

    void SpawnTeam(int teamId, float centerX)
    {
        int spawned  = 0;
        int attempts = 0;
        int maxAttempts = ballsPerTeam * 30;

        float spawnHalfW = arenaHalfW * 0.45f;
        float spawnHalfH = arenaHalfH * 0.88f;
        float minGap     = ballRadius * 2.3f;

        while (spawned < ballsPerTeam && attempts < maxAttempts)
        {
            attempts++;

            float x = centerX + Random.Range(-spawnHalfW, spawnHalfW);
            float y = Random.Range(-spawnHalfH, spawnHalfH);

            // Keep inside arena boundary
            x = Mathf.Clamp(x, -arenaHalfW + ballRadius, arenaHalfW - ballRadius);
            y = Mathf.Clamp(y, -arenaHalfH + ballRadius, arenaHalfH - ballRadius);

            Vector2 pos = new Vector2(x, y);

            // Reject overlapping positions
            bool overlaps = false;
            foreach (Ball b in BallRegistry.All)
            {
                if (Vector2.Distance(b.transform.position, pos) < minGap)
                {
                    overlaps = true;
                    break;
                }
            }
            if (overlaps) continue;

            CreateBall(teamId, pos);
            spawned++;
        }

        Debug.Log($"[Bootstrap] Team {teamId}: spawned {spawned}/{ballsPerTeam} balls.");
    }

    void CreateBall(int teamId, Vector2 pos)
    {
        var go = new GameObject($"Ball_T{teamId}");
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * ballRadius * 2f;

        // Circle collider
        var col       = go.AddComponent<CircleCollider2D>();
        col.radius    = 0.5f; // scaled by localScale to equal ballRadius

        // Rigidbody
        var rb                       = go.AddComponent<Rigidbody2D>();
        rb.gravityScale              = 0f;
        rb.drag                      = 0f;
        rb.angularDrag               = 0f;
        rb.collisionDetectionMode    = CollisionDetectionMode2D.Continuous;
        rb.interpolation             = RigidbodyInterpolation2D.Interpolate;
        rb.constraints               = RigidbodyConstraints2D.FreezeRotation;

        // Sprite
        var sr         = go.AddComponent<SpriteRenderer>();
        sr.sprite      = circleSprite;
        sr.sortingOrder = 1;

        // Ball logic
        var ball = go.AddComponent<Ball>();
        ball.Init(teamId, bouncyMat);

        BallRegistry.Register(ball);
    }

    // ── Texture helpers ───────────────────────────────────────────────────────

    /// Creates a smooth circle sprite (white on transparent).
    Sprite CreateCircleSprite(int resolution)
    {
        var tex    = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[resolution * resolution];

        float r    = resolution * 0.5f - 1f;
        float cx   = resolution * 0.5f;
        float cy   = resolution * 0.5f;

        for (int i = 0; i < pixels.Length; i++)
        {
            float px   = i % resolution;
            float py   = i / resolution;
            float dist = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            float alpha = Mathf.Clamp01(r + 0.5f - dist); // anti-aliased edge
            pixels[i] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, resolution, resolution),
                             Vector2.one * 0.5f, resolution);
    }

    /// Creates a 1×1 white square sprite.
    Sprite CreateSquareSprite()
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
    }
}
