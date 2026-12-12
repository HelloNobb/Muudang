using System.Collections.Generic;
using UnityEngine;

// 지도에 표시되는 탐색 장소 하나.
[CreateAssetMenu(menuName = "Jam/Location")]
public class LocationData : ScriptableObject
{
    public string id;
    public string displayName;
    public Sprite background;
    public Vector2 mapPosition; // 지도 위 위치 (0~1 비율)
    public List<PropData> props = new List<PropData>();
}
