using UnityEngine;

/// <summary>
/// Base ball entity. Team 0 = Blue (Dash + Shockwave), Team 1 = Red (Shield + Magnet).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class Ball : MonoBehaviour
{
    // ── Identity ─────────────────────────────────────────────────────────────
    public int   teamId;
    public float hp;
    public const float MAX_HP = 100f;

    // ── Physics limits ───────────────────────────────────────────────────────
    const float MIN_SPEED = 3.5f;
    const float MAX_SPEED = 9f;

    // ── Hit damage ───────────────────────────────────────────────────────────
    const float HIT_DAMAGE = 12f;

    // ── Skill A: Dash (Blue team active, every 3-6 s) ────────────────────────
    const float DASH_SPEED    = 20f;
    const float DASH_DURATION = 0.35f;
    const float DASH_CD_MIN   = 3f;
    const float DASH_CD_MAX   = 6f;

    // ── Skill B: Shockwave (Blue team passive, triggered on each enemy hit) ──
    const float SHOCK_RADIUS = 3f;
    const float SHOCK_FORCE  = 15f;

    // ── Skill A: Shield (Red team active, every 4-7 s) ───────────────────────
    const float SHIELD_CD_MIN = 4f;
    const float SHIELD_CD_MAX = 7f;

    // ── Skill B: Magnet (Red team passive, steer toward closest enemy) ───────
    const float MAGNET_CD_MIN  = 1.5f;
    const float MAGNET_CD_MAX  = 3.5f;
    const float MAGNET_FORCE   = 5f;
    const float MAGNET_RANGE   = 6f;

    // ── State ─────────────────────────────────────────────────────────────────
    bool  isDashing;
    float dashTimer;
    float skill1Cd;

    bool  shielded;
    float skill2Cd;
    float magnetCd;

    // ── Visuals ───────────────────────────────────────────────────────────────
    static readonly Color BLUE_BASE   = new Color(0.25f, 0.60f, 1.00f);
    static readonly Color BLUE_DASH   = new Color(0.80f, 0.95f, 1.00f);
    static readonly Color RED_BASE    = new Color(1.00f, 0.28f, 0.20f);
    static readonly Color RED_SHIELD  = new Color(1.00f, 0.90f, 0.10f);

    float flashTimer;    // seconds remaining on white flash
    float shieldPulse;

    Rigidbody2D    rb;
    SpriteRenderer sr;

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    /// <summary>Called by GameBootstrap after the GO is created.</summary>
    public void Init(int team, PhysicsMaterial2D mat)
    {
        teamId = team;
        hp     = MAX_HP;

        var col = GetComponent<CircleCollider2D>();
        col.sharedMaterial = mat;
        rb.sharedMaterial  = mat;

        rb.gravityScale = 0f;
        rb.drag         = 0f;
        rb.angularDrag  = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation          = RigidbodyInterpolation2D.Interpolate;

        sr.color = team == 0 ? BLUE_BASE : RED_BASE;

        // Random velocity kick-off
        rb.velocity = Random.insideUnitCircle.normalized * Random.Range(MIN_SPEED + 1f, MAX_SPEED);

        // Stagger cooldowns so all 100 balls don't act simultaneously
        skill1Cd = Random.Range(0.5f, 3f);
        skill2Cd = Random.Range(1f,   5f);
        magnetCd = Random.Range(0.5f, 2f);
    }

    // ─────────────────────────────────────────────────────────────────────────

    void Update()
    {
        if (!GameManager.Instance.MatchActive) return;

        float dt = Time.deltaTime;

        EnforceSpeed();
        TickSkills(dt);
        UpdateColor(dt);
    }

    void EnforceSpeed()
    {
        float mag = rb.velocity.magnitude;
        if (mag < 0.01f)
        {
            rb.velocity = Random.insideUnitCircle.normalized * MIN_SPEED;
            return;
        }

        float cap = isDashing ? DASH_SPEED : MAX_SPEED;
        if (mag < MIN_SPEED && !isDashing)
            rb.velocity = rb.velocity.normalized * MIN_SPEED;
        else if (mag > cap)
            rb.velocity = rb.velocity.normalized * cap;
    }

    void TickSkills(float dt)
    {
        flashTimer -= dt;
        skill1Cd   -= dt;

        if (teamId == 0) // ──── Blue: Dash + Shockwave ────
        {
            if (skill1Cd <= 0f && !isDashing)
            {
                DoDash();
                skill1Cd = Random.Range(DASH_CD_MIN, DASH_CD_MAX);
            }

            if (isDashing)
            {
                dashTimer -= dt;
                if (dashTimer <= 0f) isDashing = false;
            }
        }
        else              // ──── Red: Shield + Magnet ────
        {
            if (skill1Cd <= 0f && !shielded)
            {
                shielded = true;
                skill1Cd = Random.Range(SHIELD_CD_MIN, SHIELD_CD_MAX);
            }

            magnetCd -= dt;
            if (magnetCd <= 0f)
            {
                DoMagnet();
                magnetCd = Random.Range(MAGNET_CD_MIN, MAGNET_CD_MAX);
            }
        }
    }

    void DoDash()
    {
        Ball target = BallRegistry.GetNearestEnemy(this);
        if (target == null) return;

        Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        rb.velocity = dir * DASH_SPEED;
        isDashing   = true;
        dashTimer   = DASH_DURATION;
    }

    void DoMagnet()
    {
        Ball target = BallRegistry.GetNearestEnemy(this);
        if (target == null) return;

        float d = Vector2.Distance(transform.position, target.transform.position);
        if (d > MAGNET_RANGE) return;

        Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        rb.AddForce(dir * MAGNET_FORCE, ForceMode2D.Impulse);
    }

    void DoShockwave()
    {
        foreach (Ball b in BallRegistry.All)
        {
            if (b == null || !b.isActiveAndEnabled || b.teamId == teamId) continue;
            float d = Vector2.Distance(transform.position, b.transform.position);
            if (d >= SHOCK_RADIUS || d < 0.05f) continue;

            Vector2 dir = ((Vector2)b.transform.position - (Vector2)transform.position).normalized;
            float   fac = 1f - d / SHOCK_RADIUS;
            b.rb.AddForce(dir * SHOCK_FORCE * fac, ForceMode2D.Impulse);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────

    void OnCollisionEnter2D(Collision2D col)
    {
        Ball other = col.gameObject.GetComponent<Ball>();
        if (other == null || other.teamId == teamId) return; // same team: physics-only

        if (shielded)
        {
            shielded = false; // absorb hit
        }
        else
        {
            hp        -= HIT_DAMAGE;
            flashTimer = 0.12f;
            if (hp <= 0f) { Die(); return; }
        }

        // Blue passive: shockwave on every enemy hit
        if (teamId == 0) DoShockwave();

        GameManager.Instance.TriggerHitStop();
    }

    void Die()
    {
        gameObject.SetActive(false);
        GameManager.Instance.OnBallDied();
    }

    // ── Color ─────────────────────────────────────────────────────────────────

    void UpdateColor(float dt)
    {
        if (flashTimer > 0f)
        {
            sr.color = Color.Lerp(teamId == 0 ? BLUE_BASE : RED_BASE,
                                  Color.white, flashTimer / 0.12f);
            return;
        }

        if (teamId == 0)
        {
            sr.color = isDashing
                ? Color.Lerp(BLUE_BASE, BLUE_DASH, Mathf.PingPong(Time.time * 12f, 1f))
                : BLUE_BASE;
        }
        else
        {
            if (shielded)
            {
                shieldPulse += dt * 5f;
                sr.color = Color.Lerp(RED_BASE, RED_SHIELD, Mathf.PingPong(shieldPulse, 1f));
            }
            else
            {
                shieldPulse = 0f;
                sr.color = RED_BASE;
            }
        }
    }
}
