using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 대사 목록을 클릭할 때마다 한 줄씩 보여주는 상자.
public class DialogueBox : MonoBehaviour, IPointerClickHandler
{
    public GameObject speakerRoot; // 화자가 없는 줄에서는 숨긴다.
    public TMP_Text speakerText;
    public TMP_Text bodyText;

    List<string> lines;
    int index;
    Action onFinished;

    // 첫 줄부터 출력한다. 마지막 줄에서 한 번 더 클릭하면 onFinished를 부른다.
    public void Play(List<string> newLines, Action onFinished = null)
    {
        lines = newLines;
        index = -1;
        this.onFinished = onFinished;
        Next();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (lines != null) Next();
    }

    void Update()
    {
        if (lines == null) return;
        var keys = Keyboard.current;
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
            Next();
    }

    // 다음 줄을 보여주거나, 남은 줄이 없으면 끝낸다.
    void Next()
    {
        index++;
        if (index < lines.Count)
        {
            Show(lines[index]);
            return;
        }
        lines = null; // 끝난 뒤의 클릭은 무시한다. 콜백에서 Play를 다시 불러도 되게 먼저 비운다.
        onFinished?.Invoke();
    }

    // "화자: 내용"이면 화자를 따로 표시한다.
    void Show(string line)
    {
        int split = line.IndexOf(": ", StringComparison.Ordinal);
        speakerRoot.SetActive(split > 0);
        speakerText.text = split > 0 ? line.Substring(0, split) : "";
        bodyText.text = split > 0 ? line.Substring(split + 2) : line;
    }
}
