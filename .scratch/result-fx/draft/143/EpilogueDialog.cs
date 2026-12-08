using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 에필로그 대사 (result-fx 143·144, Grilling Q31). 시작 스토리(IntroStory)와 같은 아래 대사 상자·글꼴·글자 속도·광대 목소리로
// 한 줄씩 보여 주고, 한 줄이 다 나오면 autoNextSeconds 뒤 저절로 다음 줄로 넘어간다(누를 필요 없음 — 누르면 에필로그 전체 건너뛰기).
// 판정은 하지 않는다: 언제 무엇을 말할지는 ResultPanel이 정하고, 여기는 글자를 보여 주기만 한다.
public class EpilogueDialog : MonoBehaviour
{
    [SerializeField] AudioManager audioManager;
    [SerializeField] GameObject dialogBox;       // 대사 상자(창 그림 + 이름 + 대사) — 시작 스토리의 것을 복사해 둔 것
    [SerializeField] TMP_Text lineText;
    [SerializeField] Image black;                // 화면 전체 검정(144 패배 대사 뒤 배경). 평소 꺼짐

    [Header("시간 (시작 스토리와 같은 값)")]
    [SerializeField] float charSeconds = 0.03f;
    [SerializeField] float punctSeconds = 0.2f;
    [SerializeField] float ellipsisSeconds = 0.4f;
    [SerializeField] float dotSeconds = 0.12f;
    [SerializeField] int charsPerSound = 2;
    [SerializeField, Range(0f, 1f)] float typeVolume = 0.3f;
    [SerializeField] float voicePitch = 0.75f;
    [SerializeField] float voicePitchJitter = 0.05f;
    [SerializeField] float autoNextSeconds = 1.2f;   // 한 줄이 다 나오고 다음 줄까지(Q31)

    // 여러 줄을 차례로. skip()이 true가 되면 그 자리에서 끝(상자는 숨김)
    public IEnumerator Say(string[] lines, Func<bool> skip)
    {
        dialogBox.SetActive(true);
        foreach (string line in lines)
        {
            if (skip()) break;
            yield return Type(line, skip);
            for (float t = 0f; t < autoNextSeconds && !skip(); t += Time.unscaledDeltaTime) yield return null;
        }
        dialogBox.SetActive(false);
    }

    // 한 줄을 한 글자씩(IntroStory.Type과 같은 규칙: 글은 다 넣고 보이는 글자 수만 늘림, 문장부호 뒤 멈춤, 2글자마다 목소리)
    IEnumerator Type(string line, Func<bool> skip)
    {
        lineText.text = line;
        lineText.maxVisibleCharacters = 0;
        int sounded = 0;
        for (int shown = 1; shown <= line.Length && !skip(); shown++)
        {
            lineText.maxVisibleCharacters = shown;
            char c = line[shown - 1];
            if (!char.IsWhiteSpace(c) && ".,?!…".IndexOf(c) < 0 && sounded++ % charsPerSound == 0)
                audioManager.PlayClownVoice(typeVolume, voicePitch + UnityEngine.Random.Range(-voicePitchJitter, voicePitchJitter));
            float wait = IntroStory.PauseAfter(line, shown - 1, charSeconds, punctSeconds, ellipsisSeconds, dotSeconds);
            for (float t = 0f; t < wait && !skip(); t += Time.unscaledDeltaTime) yield return null;
        }
        lineText.maxVisibleCharacters = line.Length;
    }

    public void SetBlack(bool on)
    {
        if (black != null) black.gameObject.SetActive(on);
    }

    // 끝·건너뛰기·다시하기: 상자와 검정을 모두 숨김
    public void Hide()
    {
        dialogBox.SetActive(false);
        SetBlack(false);
    }
}
