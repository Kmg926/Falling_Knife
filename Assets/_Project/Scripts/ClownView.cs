using UnityEngine;

// 광대 (clown-idle 46): 그림을 직접 바꾸지 않고 Animator에 "지금 상태"만 알려 준다. 읽기만 한다(판정 없음).
// - 몸 레이어: 생각 중 / 평소(조명 받음) / 어둡게(내 차례, ui-revamp 30) — 각 상태가 숨쉬기 클립(2.4초)을 돈다
// - 눈 레이어: 열림 / 깜빡임(0.12초) / 힐끗(0.6초). 불규칙한 간격은 Animator만으로 만들기 어려워서 여기서 신호(trigger)를 보낸다
public class ClownView : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] Animator animator;

    [Header("깜빡임 (Spec 제안 3)")]
    [SerializeField] float blinkMin = 3f;
    [SerializeField] float blinkMax = 6f;
    [SerializeField] float doubleBlinkChance = 0.15f;  // 가끔 두 번 연속
    [SerializeField] float doubleBlinkGap = 0.25f;

    [Header("힐끗 (Spec 제안 4)")]
    [SerializeField] float glanceMin = 15f;
    [SerializeField] float glanceMax = 25f;

    static readonly int IsThinking = Animator.StringToHash("IsThinking");
    static readonly int IsLit = Animator.StringToHash("IsLit");
    static readonly int Blink = Animator.StringToHash("Blink");
    static readonly int Glance = Animator.StringToHash("Glance");

    float blinkTimer;
    float glanceTimer;

    void Awake()
    {
        blinkTimer = Random.Range(blinkMin, blinkMax);
        glanceTimer = Random.Range(glanceMin, glanceMax);
    }

    // 타이틀 광대(title-menu 58): 게임이 없으면 Refresh가 불리지 않으므로, 처음부터 밝은 평소 상태로 숨쉬고 깜빡임
    void Start()
    {
        if (game == null) animator.SetBool(IsLit, true);
    }

    public void Refresh(GameManager game)
    {
        // 광대 차례이거나 라운드가 끝났으면 광대에게 조명(전과 같은 규칙) — 어떤 그림을 쓸지는 Animator가 정함
        bool lit = game.Current == game.Clown || game.IsRoundOver;
        animator.SetBool(IsThinking, game.IsClownThinking);
        animator.SetBool(IsLit, lit && !lightsOut);   // result-fx 137: 전등이 꺼졌으면 어둡게
    }

    // result-fx 137: 승리 연출에서 전등이 꺼지면 광대도 어둡게(다시하기 때 false로 되돌림). 바로 반영
    bool lightsOut;
    public void SetLightsOut(bool on)
    {
        lightsOut = on;
        if (on) animator.SetBool(IsLit, false);
    }

    // ── result-fx 143: 다른 얼굴로 덮기·광대 숨기기 (clown-hurt 145도 같은 칸을 씀) ──
    // Animator는 그대로 돌게 두고(숨쉬기 상태가 끊기지 않게), 매 프레임 Animator가 그림을 정한 뒤(LateUpdate) 몸 그림만 바꿔 끼운다.
    // 덮는 동안 눈 덮개(Eyes)는 그리지 않는다 — 평소 눈이 그늘 진 얼굴 위에 밝게 그려지지 않게.
    Sprite faceOverride;
    SpriteRenderer body;
    Renderer[] parts;   // 몸 + 눈 덮개(자식 포함)

    public void SetFace(Sprite face)
    {
        CacheParts();
        faceOverride = face;
        foreach (Renderer r in parts)
            if (r != body) r.forceRenderingOff = face != null || hidden;
    }

    // 광대가 자리를 떠남(승리 에필로그): 그리기만 끔. Animator·타이머는 그대로
    bool hidden;
    public void SetHidden(bool on)
    {
        CacheParts();
        hidden = on;
        foreach (Renderer r in parts) r.forceRenderingOff = on || (r != body && faceOverride != null);
    }

    void CacheParts()
    {
        if (parts != null) return;
        body = GetComponent<SpriteRenderer>();
        parts = GetComponentsInChildren<Renderer>(true);
    }

    void LateUpdate()
    {
        if (faceOverride != null && body != null) body.sprite = faceOverride;
    }

    // ── result-fx 147(사용자 "내가 매수해서 맞으면 웃는 표정으로 바꾸고 몸을 위아래로 빠르게 왕복 두 번") ──
    // 얼굴은 위 SetFace 칸을 그대로 씀. 몸(이 물체)을 잠깐 위로 들썩였다 제자리 — Animator는 눈 자리만 움직이므로 겹치지 않음
    [Header("웃음 — 내 매수 + 하락(\"하하.\") 때")]
    [SerializeField] Sprite laughFace;            // 142·147: 머리를 들고 입을 크게 벌려 웃는 광대
    [SerializeField] float laughSeconds = 1.5f;   // 웃는 얼굴을 보여 주는 시간
    [SerializeField] float bobSeconds = 0.4f;     // 위아래 두 번 왕복에 걸리는 시간
    [SerializeField] float bobHeight = 2f;        // 위로 올라가는 높이(월드 단위, 0.5 = 그림 1칸)
    Coroutine laughing;
    Vector3 home;                                 // 들썩이기 전 제자리
    bool homeSet;

    public void Laugh()
    {
        if (laughFace == null) return;
        if (laughing != null) StopCoroutine(laughing);
        laughing = StartCoroutine(LaughRoutine());
    }

    System.Collections.IEnumerator LaughRoutine()
    {
        if (!homeSet) { home = transform.localPosition; homeSet = true; }
        SetFace(laughFace);
        for (float t = 0f; t < bobSeconds; t += Time.deltaTime)
        {
            // |sin|을 한 바퀴(2π) 돌리면 0 → 위 → 0 → 위 → 0 = 두 번 들썩임
            float up = Mathf.Abs(Mathf.Sin(t / bobSeconds * 2f * Mathf.PI)) * bobHeight;
            transform.localPosition = home + Vector3.up * (Mathf.Round(up * 2f) / 2f);   // 그림 1칸(0.5) 단위로 끊어 도트가 안 흐려지게
            yield return null;
        }
        transform.localPosition = home;
        yield return new WaitForSeconds(Mathf.Max(0f, laughSeconds - bobSeconds));
        // 한 판이 끝났으면(파산) 결과 연출(ResultPanel)이 웃는 얼굴을 계속 쓰므로 그대로 둠
        if (faceOverride == laughFace && (game == null || !game.IsGameOver)) SetFace(null);
        laughing = null;
    }

    // 매 프레임: 깜빡임·힐끗 타이머. Time.deltaTime이라 일시정지(timeScale 0)면 같이 멈춤
    void Update()
    {
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f)
        {
            animator.SetTrigger(Blink);
            bool twice = Random.value < doubleBlinkChance;
            blinkTimer = twice ? doubleBlinkGap : Random.Range(blinkMin, blinkMax);
        }

        glanceTimer -= Time.deltaTime;
        if (glanceTimer <= 0f)
        {
            // 생각 중(눈동자가 위)·캔들 공개 중에는 힐끗하지 않고 조금 뒤로 미룸
            if (game != null && (game.IsClownThinking || game.IsRevealing)) glanceTimer = 1f;
            else
            {
                animator.SetTrigger(Glance);
                glanceTimer = Random.Range(glanceMin, glanceMax);
            }
        }
    }
}
