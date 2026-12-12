using UnityEngine;
using UnityEngine.UI;

// 그림 여러 장을 차례로 돌려 보여 준다.
[RequireComponent(typeof(Image))]
public class SpriteLoop : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 3f;

    Image image;

    void Awake()
    {
        image = GetComponent<Image>();
    }

    void Update()
    {
        image.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length];
    }
}
