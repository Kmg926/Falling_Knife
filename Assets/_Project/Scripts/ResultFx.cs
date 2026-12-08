using TMPro;
using UnityEngine;
using UnityEngine.UI;

// result-fx 150(Grilling Q57~Q61): 결과 화면을 더 화려하게. 승리 화면·패배 화면에 하나씩 붙임(설정만 다름).
// ① 글자가 박힐 때 화면 전체가 잠깐 번쩍(Flash)
// ② 쏟아짐(Begin): 처음 burstSeconds 동안 많이, 그 뒤엔 가끔 한두 개. 금화(coins)는 돌며 떨어져 테이블에 한 번 튀고 누웠다 사라짐,
//    캔들은 기울며 떨어져 화면 아래로 사라짐
// ③ 글자 효과: 금화 화면은 빛이 글자 위를 지나감(shine), 캔들 화면은 짧은 글리치
// 결과 화면(이 물체)이 켜져 있는 동안만 Update가 돌므로 다시하기로 화면이 꺼지면 저절로 멈춤. 치우기는 Stop.
public class ResultFx : MonoBehaviour
{
    [Header("쏟아짐")]
    [SerializeField] RectTransform rainArea;      // 쏟아지는 그림을 놓을 판(글자 띠 뒤, 화면 전체). 왼쪽 위 기준 좌표
    [SerializeField] Sprite piece;                // 금화(HUD/coin-on) 또는 하락 캔들(Play/candle-down)
    [SerializeField] Vector2 pieceSize = new Vector2(17f, 10f);
    [SerializeField] bool coins = true;           // true = 금화(돌기·튀기·눕기), false = 캔들(기울며 떨어짐)
    [SerializeField] int burstCount = 40;         // 처음 burstSeconds 동안 쏟아지는 수
    [SerializeField] float burstSeconds = 2f;
    [SerializeField] float trickleInterval = 1.2f;   // 그 뒤 이 간격마다 1~2개
    [SerializeField] float gravity = 260f;        // 캔버스 칸/초²
    [SerializeField] Vector2 floorY = new Vector2(-112f, -170f);   // 금화가 내려앉는 높이 범위(테이블 위)
    [SerializeField] float lieSeconds = 2.5f;     // 누운 금화가 머무는 시간(그 뒤 0.5초에 사라짐)
    [SerializeField] float spinSpeed = 9f;        // 금화 도는 빠르기
    [SerializeField] int maxPieces = 60;

    [Header("번쩍")]
    [SerializeField] Image flash;                 // 화면 전체 막(맨 위), 평소 꺼짐
    [SerializeField] Color flashColor = new Color32(0xF2, 0xDE, 0x9A, 255);   // gold3 / 패배 red4
    [SerializeField] float flashAlpha = 0.6f;
    [SerializeField] float flashSeconds = 0.1f;

    [Header("글자")]
    [SerializeField] TMP_Text[] letters;
    [SerializeField] bool shine = true;           // true = 빛이 지나감, false = 글리치
    [SerializeField] float letterInterval = 3f;   // 승리 3초 / 패배 4초
    [SerializeField] Color shineColor = new Color32(0xD9, 0xB4, 0x5A, 255);   // gold2 — 크림색 글자와 구분되게
    [SerializeField] float shineSeconds = 0.6f;
    [SerializeField] float shineWidth = 30f;      // 빛 띠 반쪽 폭(캔버스 칸). 글자 하나 = 사각형 1개(꼭짓점 4개)라 글자 폭쯤 넓어야 보임
    [SerializeField] Color glitchColor = new Color32(0x3F, 0x4E, 0x7C, 255);  // navy2 — 빨강과 엇갈려 보이게
    [SerializeField] float glitchSeconds = 0.12f;

    struct Piece
    {
        public RectTransform rt;
        public Image img;
        public Vector2 pos, vel;
        public float phase, landY, lieUntil, turn;
        public int bounces;
        public bool lying, live;
    }

    Piece[] pieces;
    bool running;
    float startTime, spawnDebt, nextTrickle, nextLetter, letterUntil;
    bool burst;
    Vector2[] letterHome;
    Color[] letterColor;
    float flashUntil = -1f;

    void Awake()
    {
        pieces = new Piece[maxPieces];
        for (int i = 0; i < maxPieces; i++)
        {
            var go = new GameObject("Piece" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rainArea, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);   // 왼쪽 위 기준(다른 결과 화면 칸과 같음)
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = pieceSize;
            var img = go.GetComponent<Image>();
            img.sprite = piece;
            img.raycastTarget = false;
            go.SetActive(false);
            pieces[i] = new Piece { rt = rt, img = img };
        }
        if (flash != null) flash.enabled = false;
    }

    // 글자가 박히는 순간(ResultPanel.SlamLetter)
    public void Flash()
    {
        if (flash == null) return;
        Color c = flashColor;
        c.a = flashAlpha;
        flash.color = c;
        flash.enabled = true;
        flashUntil = Time.unscaledTime + flashSeconds;
    }

    // 쏟아짐·글자 효과 시작. withBurst = false(건너뛰기)면 처음 쏟아짐 없이 잔잔한 것만. 이미 돌고 있으면 그대로
    public void Begin(bool withBurst)
    {
        if (running) return;
        running = true;
        burst = withBurst;
        startTime = Time.time;
        spawnDebt = 0f;
        nextTrickle = Time.time + (withBurst ? burstSeconds : 0.3f);
        nextLetter = Time.time + letterInterval;
        letterUntil = -1f;
        letterHome = new Vector2[letters.Length];
        letterColor = new Color[letters.Length];
        for (int i = 0; i < letters.Length; i++)
        {
            letterHome[i] = letters[i].rectTransform.anchoredPosition;
            letterColor[i] = letters[i].color;
        }
    }

    // 다시하기: 모두 치우고 글자를 원래대로
    public void Stop()
    {
        if (pieces != null)
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].live = false;
                if (pieces[i].rt != null) pieces[i].rt.gameObject.SetActive(false);
            }
        if (running) RestoreLetters();
        running = false;
        if (flash != null) flash.enabled = false;
        flashUntil = -1f;
    }

    void Update()
    {
        if (flashUntil >= 0f && Time.unscaledTime >= flashUntil)
        {
            flash.enabled = false;
            flashUntil = -1f;
        }
        if (!running) return;

        // 새로 떨어뜨림: 처음엔 1초에 burstCount/burstSeconds 개, 그 뒤엔 가끔
        if (burst && Time.time - startTime < burstSeconds)
        {
            spawnDebt += burstCount / burstSeconds * Time.deltaTime;
            while (spawnDebt >= 1f) { Spawn(); spawnDebt -= 1f; }
        }
        else if (Time.time >= nextTrickle)
        {
            int n = Random.Range(1, 3);
            for (int i = 0; i < n; i++) Spawn();
            nextTrickle = Time.time + trickleInterval * Random.Range(0.7f, 1.3f);
        }

        for (int i = 0; i < pieces.Length; i++)
            if (pieces[i].live) Step(ref pieces[i], Time.deltaTime);

        UpdateLetters();
    }

    void Spawn()
    {
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i].live) continue;
            ref Piece p = ref pieces[i];
            p.live = true;
            p.lying = false;
            p.bounces = 0;
            p.pos = new Vector2(Random.Range(16f, 304f), Random.Range(10f, 40f));   // 화면 위 바깥
            p.vel = coins ? new Vector2(Random.Range(-25f, 25f), -Random.Range(10f, 50f))
                          : new Vector2(Random.Range(-10f, 10f), -Random.Range(40f, 90f));
            p.phase = Random.Range(0f, 6.3f);
            p.turn = Random.Range(-90f, 90f);     // 캔들 기우는 빠르기(도/초)
            p.landY = Random.Range(floorY.y, floorY.x);
            p.img.color = Color.white;
            p.rt.localRotation = Quaternion.identity;
            p.rt.localScale = Vector3.one;
            p.rt.gameObject.SetActive(true);
            p.rt.SetAsLastSibling();   // 나중 것이 위에
            Place(ref p);
            return;
        }
    }

    void Step(ref Piece p, float dt)
    {
        if (p.lying)
        {
            float left = p.lieUntil - Time.time;   // 마지막 0.5초 동안 흐려짐
            Color c = p.img.color;
            c.a = Mathf.Clamp01(left / 0.5f);
            p.img.color = c;
            if (left <= 0f) Kill(ref p);
            return;
        }
        p.vel.y -= gravity * dt;
        p.pos += p.vel * dt;
        if (coins)
        {
            // 도는 금화: 가로 폭이 |cos|로 줄었다 늘었다(옆면이 보이는 순간도 아주 얇게는 남김)
            p.phase += spinSpeed * dt;
            p.rt.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(p.phase))), 1f, 1f);
            if (p.pos.y <= p.landY && p.vel.y < 0f)
            {
                p.pos.y = p.landY;
                if (p.bounces == 0)
                {
                    p.vel = new Vector2(p.vel.x * 0.5f, -p.vel.y * 0.3f);   // 한 번 작게 튐
                    p.bounces = 1;
                }
                else
                {
                    p.lying = true;                    // 누움 = 앞면 그대로
                    p.rt.localScale = Vector3.one;
                    p.lieUntil = Time.time + lieSeconds + 0.5f;
                }
            }
        }
        else
        {
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rt.localEulerAngles.z + p.turn * dt);
            if (p.pos.y < -200f) { Kill(ref p); return; }
        }
        Place(ref p);
    }

    static void Place(ref Piece p) => p.rt.anchoredPosition = new Vector2(Mathf.Round(p.pos.x), Mathf.Round(p.pos.y));   // 도트 칸에 맞춤

    static void Kill(ref Piece p)
    {
        p.live = false;
        p.rt.gameObject.SetActive(false);
    }

    // ── 글자: 빛 지나감(승리) / 글리치(패배) ──
    void UpdateLetters()
    {
        if (letters.Length == 0) return;
        if (letterUntil < 0f && Time.time >= nextLetter)
        {
            letterUntil = Time.time + (shine ? shineSeconds : glitchSeconds);
            nextLetter = Time.time + letterInterval;
        }
        if (letterUntil < 0f) return;
        if (Time.time >= letterUntil)
        {
            letterUntil = -1f;
            RestoreLetters();
            return;
        }
        if (shine) Shine(1f - (letterUntil - Time.time) / shineSeconds);
        else Glitch();
    }

    // k = 0 → 1: 빛 띠가 글자 묶음의 왼쪽 밖에서 오른쪽 밖으로. 꼭짓점마다 띠와 가까울수록 shineColor(살짝 기울게 y도 섞음)
    void Shine(float k)
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (TMP_Text l in letters)
        {
            Vector3 c = rainArea.InverseTransformPoint(l.transform.position);
            minX = Mathf.Min(minX, c.x - l.rectTransform.rect.width * 0.5f);
            maxX = Mathf.Max(maxX, c.x + l.rectTransform.rect.width * 0.5f);
        }
        float sweep = Mathf.Lerp(minX - shineWidth * 2f, maxX + shineWidth * 2f, k);
        for (int li = 0; li < letters.Length; li++)
        {
            TMP_Text l = letters[li];
            l.ForceMeshUpdate();
            TMP_TextInfo info = l.textInfo;
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                Vector3[] v = info.meshInfo[m].vertices;
                Color32[] col = info.meshInfo[m].colors32;
                if (v == null || col == null) continue;
                for (int i = 0; i < info.meshInfo[m].vertexCount; i++)
                {
                    Vector3 p = rainArea.InverseTransformPoint(l.transform.TransformPoint(v[i]));
                    float d = Mathf.Abs(p.x + p.y * 0.4f - sweep);
                    float a = Mathf.Clamp01(1f - d / shineWidth);
                    col[i] = Color.Lerp(letterColor[li], shineColor, a);
                }
            }
            Upload(l, info);
        }
    }

    // TMP의 UpdateVertexData는 글자가 두 번째 아틀라스(Galmuri Multi Atlas)에만 있을 때 빈 칸에서 멈춤(NullReference)
    // → 꼭짓점이 있는 칸만 직접 올림. 0번 = 글자 자신, 나머지 = 같은 mesh를 가진 SubMeshUI 자식
    static void Upload(TMP_Text l, TMP_TextInfo info)
    {
        TMP_SubMeshUI[] subs = null;
        for (int m = 0; m < info.meshInfo.Length; m++)
        {
            Mesh mesh = info.meshInfo[m].mesh;
            if (mesh == null || info.meshInfo[m].vertexCount == 0) continue;
            mesh.colors32 = info.meshInfo[m].colors32;
            if (m == 0) { l.canvasRenderer.SetMesh(mesh); continue; }
            if (subs == null) subs = l.GetComponentsInChildren<TMP_SubMeshUI>(true);
            foreach (TMP_SubMeshUI s in subs)
                if (s.mesh == mesh) s.canvasRenderer.SetMesh(mesh);
        }
    }

    // 프레임마다 글자를 가로로 1~2칸 엇갈려 밀고 색을 번갈아
    void Glitch()
    {
        for (int i = 0; i < letters.Length; i++)
        {
            float dx = Random.Range(1, 3) * (Random.value < 0.5f ? -1f : 1f);
            letters[i].rectTransform.anchoredPosition = letterHome[i] + new Vector2(dx, 0f);
            letters[i].color = Random.value < 0.5f ? glitchColor : letterColor[i];
        }
    }

    void RestoreLetters()
    {
        if (letterHome == null) return;
        for (int i = 0; i < letters.Length; i++)
        {
            letters[i].rectTransform.anchoredPosition = letterHome[i];
            letters[i].color = letterColor[i];
            letters[i].ForceMeshUpdate();   // 빛 지나감으로 바꾼 꼭짓점 색을 원래대로
        }
    }
}
