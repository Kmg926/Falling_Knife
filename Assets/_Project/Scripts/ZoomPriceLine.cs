using UnityEngine;
using UnityEngine.UI;

// stock-screen 155: 확대 모니터 화면 뒤에 흐르는 시세 선. 꾸밈일 뿐 덱·캔들·결과와 아무 관계가 없다(GameManager를 읽지 않음).
// 가로 칸마다 높이를 계산해 작은 그림(Texture2D)에 직접 찍는다. 시계(step)가 1 늘 때마다 왼쪽으로 1칸 흐른다.
[RequireComponent(typeof(RawImage))]
public class ZoomPriceLine : MonoBehaviour
{
    [SerializeField] int width = 456;               // 새 도트(지금 좌표 228칸)
    [SerializeField] int height = 120;              // 새 도트(60칸). 가운데 줄 = 금색 기준선
    [SerializeField] float stepsPerSecond = 24f;    // 흐르는 빠르기
    [SerializeField] Color32 line = new Color32(0x3F, 0x4E, 0x7C, 255);    // navy2
    [SerializeField] Color32 shade = new Color32(0x1A, 0x22, 0x38, 255);   // navy0: 선 아래 성긴 점

    Texture2D tex;
    Color32[] pixels;
    float clock;
    int drawn = -1;

    void Awake()
    {
        tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[width * height];
        GetComponent<RawImage>().texture = tex;
    }

    void OnDestroy() { Destroy(tex); }

    void Update()
    {
        clock += Time.deltaTime * stepsPerSecond;
        int step = (int)clock;
        if (step != drawn) Draw(step);   // 한 칸 움직였을 때만 다시 그림
    }

    void Draw(int step)
    {
        drawn = step;
        System.Array.Clear(pixels, 0, pixels.Length);   // 모두 투명
        int prev = HeightAt(step - 1);
        for (int x = 0; x < width; x++)
        {
            int y = HeightAt(step + x);
            int low = Mathf.Min(prev, y), high = Mathf.Max(prev, y);
            for (int py = low; py <= high + 1; py++) pixels[py * width + x] = line;   // 앞 칸 높이까지 세로로 이어 끊기지 않게
            for (int py = low - 4; py >= 0; py--)
                if (py % 4 == 0 && (step + x + py / 2) % 4 == 0) pixels[py * width + x] = shade;
            prev = y;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false);
    }

    // n번째 값의 높이: 느린 물결 2개 + 3칸마다 바뀌는 잔 흔들림
    int HeightAt(int n)
    {
        float wave = Mathf.Sin(n * 0.031f) * 15f + Mathf.Sin(n * 0.083f + 1f) * 7f;
        float jitter = Mathf.Repeat(Mathf.Sin(Mathf.Floor(n / 3f) * 12.9898f) * 43758.5f, 1f) * 8f - 4f;
        return Mathf.Clamp(Mathf.RoundToInt(height / 2f + wave + jitter), 4, height - 4);
    }
}
