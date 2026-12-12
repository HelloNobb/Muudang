using System;
using System.Collections.Generic;
using UnityEngine;

// 동네 지도. 흑백 배경 위에 갈 수 있는 장소만 카드로 놓고, 고른 장소를 알린다.
public class MapView : MonoBehaviour
{
    // 장소 하나의 그림(없어도 된다)과 지도 위 자리. 자리는 카드 밑변 가운데이고, 지도 왼쪽 아래에서 잰 픽셀이다.
    [Serializable]
    public class Place
    {
        public string locationId;
        public Sprite colorSprite;
        public Sprite graySprite;
        public Vector2 position;
    }

    public MapBuilding buildingPrefab;
    public RectTransform area;
    public List<Place> places = new List<Place>();

    // 에피소드의 장소마다 카드를 만든다. places에 없는 장소는 LocationData.mapPosition에 놓는다.
    public void Setup(List<LocationData> locations, Action<LocationData> onSelect)
    {
        foreach (LocationData location in locations)
        {
            Place place = places.Find(p => p.locationId == location.id)
                ?? new Place { position = Vector2.Scale(location.mapPosition, area.rect.size) };
            MapBuilding building = Instantiate(buildingPrefab, area);
            ((RectTransform)building.transform).anchoredPosition = place.position;
            building.Setup(location, place, onSelect);
        }
    }
}
