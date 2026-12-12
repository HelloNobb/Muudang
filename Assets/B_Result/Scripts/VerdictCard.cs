using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 판정 후에만 쓰는 카드. 앞면은 점괘 상세 보기와 같은 HoloCard 프리팹이다.
public class VerdictCard : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    public class Truth
    {
        public SceneCardData card;
        public Sprite item;
        [TextArea(4, 6)] public string text;
    }

    public RectTransform faces;
    public HoloCard front;
    public RectTransform back;
    public Image itemImage;
    public TMP_Text title;
    public Image badge;
    public TMP_Text category;
    public TMP_Text explanation;
    public Truth[] truths;
    public Color hintColor, fakeColor, neutralColor;
    public float flipSeconds = 0.34f;
    public float enterSeconds = 0.12f;

    bool canFlip;

    public IEnumerator Reveal(SceneCardData card, Sprite picture, float frontSeconds)
    {
        title.text = card.title;
        (category.text, badge.color) = card.type switch
        {
            CardType.Fact => ("정답", hintColor),
            CardType.Fake => ("오답", fakeColor),
            _ => ("중립", neutralColor)
        };
        var truth = Array.Find(truths, entry => entry.card == card);
        explanation.text = truth?.text ?? card.description;
        itemImage.sprite = truth?.item;
        itemImage.enabled = itemImage.sprite != null;
        if (itemImage.enabled) itemImage.SetNativeSize();
        back.gameObject.SetActive(false);
        front.Show(card, picture, reveal: false);

        var rect = (RectTransform)transform;
        var home = rect.anchoredPosition;
        var group = GetComponent<CanvasGroup>();
        for (float t = 0; t < enterSeconds; t += Time.deltaTime)
        {
            float remaining = 1f - t / enterSeconds;
            group.alpha = 1f - remaining * remaining;
            rect.anchoredPosition = home + Vector2.down * Mathf.Round(6f * remaining * remaining);
            yield return null;
        }
        rect.anchoredPosition = home;
        group.alpha = 1f;
        yield return new WaitForSeconds(frontSeconds);
        yield return Flip();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (canFlip && eventData.button == PointerEventData.InputButton.Left)
            StartCoroutine(Flip());
    }

    IEnumerator Flip()
    {
        canFlip = false;
        GameAudio.Play("whoosh");
        bool showFront = !front.gameObject.activeSelf;
        // 직교 카메라에서 Y축으로 돌 때의 폭. 가운데서 면을 바꿔 글자가 거꾸로 보이지 않게 한다.
        // 클릭 영역과 앞면 자체의 홀로그램 기울기는 그대로 둔다.
        for (float t = 0; t < flipSeconds; t += Time.deltaTime)
        {
            float width = Mathf.Cos(Mathf.PI * t / flipSeconds);
            if (width < 0) SetFace(showFront);
            faces.localScale = new Vector3(Mathf.Abs(width), 1, 1);
            yield return null;
        }
        SetFace(showFront);
        faces.localScale = Vector3.one;
        canFlip = true;
    }

    void SetFace(bool showFront)
    {
        front.gameObject.SetActive(showFront);
        back.gameObject.SetActive(!showFront);
    }
}
