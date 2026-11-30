using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// polish-fx 130: 화면 전체 검정 판으로 어두워짐·밝아짐(튜토리얼 시작·끝, 다시하기가 같이 씀).
// 판은 그 Canvas 맨 위에 코드로 한 번 만들고(클릭은 통과), 투명도만 바꾼다. 판정과 상관없는 연출이라 static 도구로 둠.
public static class ScreenFade
{
    // canvas 맨 위에 화면을 꽉 채우는 검정 Image를 만든다(처음엔 꺼 둠)
    public static Image CreateCover(Canvas canvas, string name)
    {
        if (canvas == null) return null;
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = canvas.gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(canvas.transform, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;   // 앵커 0~1 = 부모(Canvas) 전체
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = false;
        go.SetActive(false);
        return img;
    }

    // 투명도를 from → to로 seconds 동안(일시정지·timeScale과 상관없는 unscaled 시간). 0이 되면 판을 끔
    public static IEnumerator Fade(Image img, float from, float to, float seconds)
    {
        if (img == null) yield break;
        img.gameObject.SetActive(true);
        img.transform.SetAsLastSibling();   // 그 사이 생긴 다른 판보다 위에
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            img.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        img.color = new Color(0f, 0f, 0f, to);
        if (to <= 0f) img.gameObject.SetActive(false);
    }
}
