using UnityEngine;

// 장소 안에서 조회할 수 있는 소품 하나.
[CreateAssetMenu(menuName = "Jam/Prop")]
public class PropData : ScriptableObject
{
    public string id;
    public string displayName;
    public int spiritCost;
    public SceneCardData card;
    public Vector2 position;   // 장소 화면 안 위치 (0~1 비율)
    public PropData unlockAfter; // 비어 있으면 처음부터 조회 가능
}
