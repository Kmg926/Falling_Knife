using UnityEngine;
using UnityEngine.UI;

// result-fx 149(Grilling Q51): 승리 화면 — 전등 빛줄기 안에 금색 먼지가 천천히 떠다님.
// 이 물체(UI, 결과 화면 안)가 켜져 있는 동안만 움직임. 빛줄기 자리는 월드의 LampBeam 그림에서 화면 좌표로 바꿔 구함
// (빛줄기는 위가 좁고 아래가 넓은 원뿔 → 위로 갈수록 x 범위를 좁힘).
public class DustMotes : MonoBehaviour
{
    [SerializeField] SpriteRenderer beam;          // LampBeam
    [SerializeField] int count = 42;               // 150(Q58): 14 → 3배
    [SerializeField] Color[] colors = { new Color32(0xD9, 0xB4, 0x5A, 255), new Color32(0xB8, 0x90, 0x2C, 255), new Color32(0xF2, 0xDE, 0x9A, 255) };   // gold2·gold1·gold3
    [SerializeField] float riseSpeed = 2f;         // 위로 떠오르는 속도(캔버스 칸/초)
    [SerializeField] float swayWidth = 3f;         // 좌우로 흔들리는 폭
    [SerializeField] float topWidth = 0.3f;        // 빛줄기 맨 위 폭(맨 아래 = 1)

    RectTransform area;      // 이 물체(먼지를 그리는 판)
    Rect beamRect;           // 빛줄기가 화면에서 차지하는 칸(이 물체 기준 좌표)
    RectTransform[] motes;
    Image[] images;
    Vector2[] seed;          // 먼지마다: x = 빛줄기 안 가로 자리(-1~1), y = 흔들림·반짝임 위상
    float[] height;          // 0 = 빛줄기 맨 아래, 1 = 맨 위

    void Awake()
    {
        area = (RectTransform)transform;
        motes = new RectTransform[count];
        images = new Image[count];
        seed = new Vector2[count];
        height = new float[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Mote" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            motes[i] = (RectTransform)go.transform;
            motes[i].anchorMin = motes[i].anchorMax = motes[i].pivot = new Vector2(0.5f, 0.5f);
            motes[i].sizeDelta = Vector2.one;   // 캔버스 1칸 = 도트 하나
            images[i] = go.GetComponent<Image>();
            images[i].raycastTarget = false;
            images[i].color = colors[i % colors.Length];
            seed[i] = new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 100f));
            height[i] = Random.value;
        }
    }

    void OnEnable() => MeasureBeam();

    // LampBeam 그림의 아래 왼쪽·위 오른쪽 모서리를 화면 → 이 물체 좌표로
    void MeasureBeam()
    {
        Camera cam = Camera.main;
        if (beam == null || cam == null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Bounds b = beam.bounds;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, cam.WorldToScreenPoint(b.min), uiCam, out Vector2 lo);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, cam.WorldToScreenPoint(b.max), uiCam, out Vector2 hi);
        beamRect = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
    }

    void Update()
    {
        if (beamRect.height <= 0f) return;
        for (int i = 0; i < count; i++)
        {
            height[i] += riseSpeed * Time.deltaTime / beamRect.height;
            if (height[i] > 1f) { height[i] -= 1f; seed[i].x = Random.Range(-1f, 1f); }   // 맨 위로 나가면 아래에서 다시
            float t = Time.time + seed[i].y;
            float halfWidth = beamRect.width * 0.5f * Mathf.Lerp(1f, topWidth, height[i]);
            float x = beamRect.center.x + seed[i].x * halfWidth * 0.8f + Mathf.Sin(t * 0.7f) * swayWidth;
            float y = Mathf.Lerp(beamRect.yMin, beamRect.yMax, height[i]);
            motes[i].anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));   // 도트 칸에 맞춤
            // 반짝임: 천천히 밝아졌다 흐려짐 + 위·아래 끝에서는 사라짐
            Color c = images[i].color;
            c.a = (0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f))) * Mathf.Sin(height[i] * Mathf.PI);
            images[i].color = c;
        }
    }
}
