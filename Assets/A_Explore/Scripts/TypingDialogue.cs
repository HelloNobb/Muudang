using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 대사창: 말하는 사람의 얼굴과 이름을 띄우고 대사를 한 글자씩 타이핑한다.
// 클릭하면 타이핑 중엔 줄을 바로 다 보여 주고, 다 보였으면 다음 줄로 간다.
public class TypingDialogue : MonoBehaviour, IPointerClickHandler
{
    // 화자 이름별 얼굴 그림.
    [Serializable]
    public class Speaker
    {
        public string name;
        public Sprite face;
    }

    [SerializeField] List<Speaker> speakers = new List<Speaker>();
    [SerializeField] Image face;
    [SerializeField] GameObject nameplate;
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
        lines = newLines;
        index = -1;
        onFinished = finished;
        Next();
    }

    // 클릭·키보드로 타이핑을 건너뛰거나 다음 줄로 넘긴다.
    public void OnPointerClick(PointerEventData eventData) => Advance();

    void Advance()
    {
        if (lines == null) return;
        if (bodyText.maxVisibleCharacters < bodyText.text.Length) bodyText.maxVisibleCharacters = bodyText.text.Length;
        else Next();
    }

    // 보이는 글자 수를 시간에 따라 늘리고, Space/Enter/E 입력도 받는다.
    void Update()
    {
        if (lines == null) return;
        var keys = Keyboard.current;
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
        {
            Advance();
            return;
        }
        if (bodyText.maxVisibleCharacters >= bodyText.text.Length) return;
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

        nameplate.SetActive(speakerName.Length > 0);
        nameText.text = speakerName;
        Speaker speaker = speakers.Find(candidate => candidate.name == speakerName);
        face.sprite = speaker?.face;
        face.enabled = face.sprite != null;
    }
}
