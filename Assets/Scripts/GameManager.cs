using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages match state: timer, hit-stop, winner declaration.
/// Created and wired up by GameBootstrap.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ── Match settings ────────────────────────────────────────────────────────
    [HideInInspector] public float matchDuration  = 30f;
    [HideInInspector] public float hitStopSeconds = 0.08f;

    // ── Runtime state ─────────────────────────────────────────────────────────
    public bool MatchActive { get; private set; }
    float timeLeft;
    bool  hitStopping;

    // ── UI refs (assigned by GameBootstrap) ───────────────────────────────────
    [HideInInspector] public Text timerText;
    [HideInInspector] public Text statusText;
    [HideInInspector] public Text winnerText;

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        timeLeft    = matchDuration;
        MatchActive = true;
    }

    void Update()
    {
        if (!MatchActive) return;

        timeLeft -= Time.deltaTime;
        RefreshHud();

        if (timeLeft <= 0f) EndMatch();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void OnBallDied()
    {
        // Winner check happens in RefreshHud each frame
    }

    public void TriggerHitStop()
    {
        if (!hitStopping)
            StartCoroutine(HitStopRoutine());
    }

    // ─────────────────────────────────────────────────────────────────────────

    void RefreshHud()
    {
        var (blueAlive, redAlive, blueHp, redHp) = BallRegistry.GetStats();

        if (timerText  != null) timerText.text  = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)).ToString();
        if (statusText != null) statusText.text  = $"BLUE  {blueAlive}  vs  {redAlive}  RED";

        // Early finish when one side is wiped
        if (blueAlive == 0 || redAlive == 0) EndMatch();
    }

    IEnumerator HitStopRoutine()
    {
        hitStopping        = true;
        Time.timeScale     = 0f;
        yield return new WaitForSecondsRealtime(hitStopSeconds);
        Time.timeScale     = 1f;
        hitStopping        = false;
    }

    void EndMatch()
    {
        if (!MatchActive) return;
        MatchActive = false;

        var (_, _, blueHp, redHp) = BallRegistry.GetStats();

        // Slow-motion finale
        Time.timeScale = 0.25f;

        if (winnerText == null) return;
        winnerText.gameObject.SetActive(true);

        if (blueHp > redHp)
        {
            winnerText.text  = "BLUE WINS!";
            winnerText.color = new Color(0.25f, 0.6f, 1f);
        }
        else if (redHp > blueHp)
        {
            winnerText.text  = "RED WINS!";
            winnerText.color = new Color(1f, 0.28f, 0.2f);
        }
        else
        {
            winnerText.text  = "DRAW!";
            winnerText.color = Color.white;
        }
    }
}
