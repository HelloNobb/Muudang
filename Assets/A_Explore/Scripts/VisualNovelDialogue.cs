using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 비주얼노벨식 대화: 화자 초상화를 왼쪽·오른쪽에 띄우고, 대사를 한 글자씩 타이핑한다.
// 클릭하면 타이핑 중엔 줄을 바로 다 보여 주고, 다 보였으면 다음 줄로 간다.
public class VisualNovelDialogue : MonoBehaviour, IPointerClickHandler
{
    // 화자 이름별 초상화와 서는 쪽.
    [Serializable]
    public class Speaker
    {
        public string name;
        public Sprite portrait;
        public bool rightSide;
    }

    [SerializeField] List<Speaker> speakers = new List<Speaker>();
    [SerializeField] Image leftPortrait;
    [SerializeField] Image rightPortrait;
    [SerializeField] Color listenerTint = new Color(0.45f, 0.45f, 0.5f); // 말하지 않는 쪽 초상화 색
    [SerializeField] RectTransform nameplate;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] float charactersPerSecond = 30f;

    List<string> lines;
    int index;
    float visibleCharacters;
    Action onFinished;

    // 첫 줄부터 재생한다. 마지막 줄을 넘기면 onFinished를 부른다.
    public void Play(List<string> newLines, Action finished)
    {
        gameObject.SetActive(true);
        leftPortrait.enabled = false;
        rightPortrait.enabled = false;
        lines = newLines;
        index = -1;
        onFinished = finished;
        Next();
    }

    // 클릭으로 타이핑을 건너뛰거나 다음 줄로 넘긴다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (lines == null) return;
        if (bodyText.maxVisibleCharacters < bodyText.text.Length) bodyText.maxVisibleCharacters = bodyText.text.Length;
        else Next();
    }

    // 보이는 글자 수를 시간에 따라 늘린다.
    void Update()
    {
        if (lines == null || bodyText.maxVisibleCharacters >= bodyText.text.Length) return;
        visibleCharacters += charactersPerSecond * Time.deltaTime;
        bodyText.maxVisibleCharacters = Mathf.Min((int)visibleCharacters, bodyText.text.Length);
    }

    // 다음 줄을 띄우거나, 남은 줄이 없으면 끝낸다.
    void Next()
    {
        index++;
        if (index >= lines.Count)
        {
            lines = null;
            gameObject.SetActive(false);
            onFinished?.Invoke();
            return;
        }

        string line = lines[index];
        int split = line.IndexOf(": ", StringComparison.Ordinal);
        string speakerName = split > 0 ? line.Substring(0, split) : "";
        bodyText.text = split > 0 ? line.Substring(split + 2) : line;
        bodyText.maxVisibleCharacters = 0;
        visibleCharacters = 0f;
        ShowSpeaker(speakerName);
    }

    // 화자 초상화를 자기 쪽에 밝게 띄우고 반대쪽은 어둡게 한다. 이름표도 화자 쪽으로 옮긴다.
    void ShowSpeaker(string speakerName)
    {
        nameplate.gameObject.SetActive(speakerName.Length > 0);
        nameText.text = speakerName;

        Speaker speaker = speakers.Find(candidate => candidate.name == speakerName);
        bool right = speaker != null && speaker.rightSide;
        float side = right ? 1f : 0f;
        nameplate.anchorMin = new Vector2(side, nameplate.anchorMin.y);
        nameplate.anchorMax = new Vector2(side, nameplate.anchorMax.y);
        nameplate.pivot = new Vector2(side, nameplate.pivot.y);
        nameplate.anchoredPosition = new Vector2(right ? -10f : 10f, nameplate.anchoredPosition.y);

        Image talking = right ? rightPortrait : leftPortrait;
        Image listening = right ? leftPortrait : rightPortrait;
        if (speaker != null && speaker.portrait != null)
        {
            talking.sprite = speaker.portrait;
            talking.SetNativeSize();
            talking.enabled = true;
        }
        talking.color = Color.white;
        listening.color = listenerTint;
    }
}
