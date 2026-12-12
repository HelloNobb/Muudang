using UnityEngine;

// 소품을 조회하면 얻는 장면 카드 한 장.
[CreateAssetMenu(menuName = "Jam/Scene Card")]
public class SceneCardData : ScriptableObject
{
    public string id;
    public string title;
    [TextArea] public string description;
    public Sprite image;
    public CardType type;
}
