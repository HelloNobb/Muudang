using UnityEngine;

// 업그레이드별 구매 횟수. GameState 오브젝트에 붙어 같은 수명으로 유지되고, 새 게임이면 함께 사라진다.
public class ShopProgress : MonoBehaviour
{
    public int spirit;
    public int money;
    public int trust;
}
