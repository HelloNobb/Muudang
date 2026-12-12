using UnityEngine;
using UnityEngine.UI;

// 가로로 이어 붙인 그림을 한 칸씩 차례로 돌려 보여 준다.
[RequireComponent(typeof(RawImage))]
public class SheetLoop : MonoBehaviour
{
    public int count;
    public float framesPerSecond = 8f;

    RawImage image;
    float offset; // 같은 그림이 여럿 있어도 똑같이 움직이지 않게 한다.

    void Awake()
    {
        image = GetComponent<RawImage>();
        offset = Random.Range(0, count);
    }

    void Update()
    {
        int frame = (int)(Time.time * framesPerSecond + offset) % count;
        image.uvRect = new Rect((float)frame / count, 0f, 1f / count, 1f);
    }
}
