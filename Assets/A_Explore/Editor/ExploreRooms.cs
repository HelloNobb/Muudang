using UnityEditor;
using UnityEngine;
using static LocationView;

// 에피소드 1. 좌표는 배경 왼쪽 위 기준이며, 기억이 있는 물건은 PropData.id를 쓴다.
internal static class ExploreRooms
{
    const string Art = "Assets/A_Explore/Art/Explore";

    static Room Area(string id, string title, params Clue[] clues) => new Room
    {
        exitLabel = id == "copyroom" ? "사무실로 [E]" : "거실로 [E]",
        title = title, background = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{id}.png"), clues = clues
    };

    static Clue Spot(string id, int x, int y, string label, string note,
        string requires = null, string blocked = null, string discountFrom = null) => new Clue
    {
        id = id, label = label, position = new Vector2(x - 320, 180 - y), observation = note,
        requires = requires, blocked = blocked, discountFrom = discountFrom,
        preview = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Clues/{id}.png")
    };

    static Clue Door(string id, int x, string title) => new Clue
    {
        door = true, id = id, label = title, position = new Vector2(x - 320, 53)
    };

    static Clue Puzzle(Clue clue, string question, string retry, int answer, params string[] options)
    {
        clue.question = question;
        clue.retry = retry;
        clue.options = options;
        clue.answer = answer;
        return clue;
    }

    internal static Room[] Build() => new[]
    {
        Area("home", "집 / 거실",
            Door("bedroom", 131, "안방"), Door("bath", 325, "욕실"), Door("laundry", 458, "세탁실"),
            Spot("photo", 210, 104, "결혼사진", "액자 뒤에 기념사진이 한 장 더 있다. 아내가 흰 가방을 안고 활짝 웃는다. 안방에 두는 걸까?"),
            Spot("shoes", 562, 301, "구두 한 켤레", "뒤축에 마른 진흙이 묻었다. 구두 안에서 접힌 주차권이 나온다. 밤 9시가 넘은 시각, 상가 지하 주차장."),
            Spot("mug", 179, 269, "빨간 머그잔", "커피 위에 얇은 막이 앉았다. 입술이 닿는 곳에 붉은 자국이 남아 있다."),
            Spot("sofa", 83, 227, "소파 담요", "담요 안쪽이 축축하다. 옆에 벗어 놓은 양말에서 욕실 비누 냄새가 난다."),
            Spot("coffee", 568, 115, "커피 메이커", "유리 주전자에 두 잔 분량의 눈금이 닳았다. 한 잔은 늘 차에 갖고 나갔나 보다."),
            Spot("fridge", 519, 139, "냉장고", "도시락 두 개가 날짜순으로 놓여 있다. 야근하는 날은 저녁까지 싸 가는 모양이다.")),
        Area("bedroom", "집 / 안방",
            Spot("wardrobe", 83, 58, "옷장 위칸", "사진 속 가방과 딱 맞는 빈자리. 보관 주머니에는 차 열쇠 모양의 자국이 남았다. 차의 기억을 더 쉽게 읽을 수 있겠다.",
                "photo", "반듯한 네모를 남기고 먼지가 쌓였다. 거실의 결혼사진에서 본 물건일까?"),
            Spot("vanity", 563, 98, "화장대", "향수병이 거의 비었다. 병목에 묶인 분홍 리본이 저쪽 서랍에서 삐져나온 것과 똑같다."),
            Spot("husband_drawer", 579, 262, "남편 서랍", "살짝 열린 서랍 안에 작은 상자가 있다. 리본 매듭이 서툴다. 누구에게 줄 생각이었을까?"),
            Spot("bed", 322, 78, "베개", "한쪽만 푹 꺼졌다. 빈 베개 밑에 진동으로 맞춘 새벽 두 시 알람이 숨어 있다."),
            Spot("diary", 408, 123, "침대 옆 수첩", "두 주 전 토요일에 동그라미가 쳐져 있다. 옆에 휘갈긴 글씨. '얼룩 지우는 법 알아보기'."),
            Spot("lamp", 230, 73, "협탁", "스탠드 뒤에서 영수증 조각이 나왔다. 세탁소 도장이 반만 찍혀 있다.")),
        Area("bath", "집 / 욕실",
            Spot("sink", 328, 130, "세면대", "찬물이 똑똑 떨어진다. 비누에 흰 실밥이 붙었다. 물방울이 오른쪽으로 이어진다."),
            Spot("shirt", 468, 121, "젖은 셔츠", "소매에 붉은 얼룩이 졌다. 목깃을 푸른 실로 꿰맸다.\n세탁바구니에도 같은 셔츠가 있을까?"),
            Spot("mirror", 326, 60, "거울", "김이 서린 거울에 손가락으로 쓴 글자가 나타난다. '제발 지워져라.'"),
            Spot("medicine", 572, 73, "약장", "소독약과 면봉. 면봉 끝이 갈색으로 물들었다. 피 냄새는 나지 않는다."),
            Spot("duck", 147, 147, "고무 오리", "손을 넣자 오리가 몸을 통과한다. 물에 뜨는 동지인 줄 알았는데.")),
        Area("laundry", "집 / 세탁실",
            Spot("washer", 169, 146, "세탁기", "통 안쪽에 푸른 실이 붙었다. 아직 빨지 않은 흰옷은 오른쪽 바구니에 모아 뒀다."),
            Spot("sewing", 105, 233, "반짇고리", "파란 실만 거의 다 썼다. 뚜껑 안쪽에 '여보 셔츠 두 벌 수선'이라고 적혀 있다."),
            Spot("detergent", 92, 79, "얼룩 제거제", "뚜껑을 열어 보니 텅 비었다. 병 뒷면에 '가죽 사용 금지'라는 경고가 있다."),
            Spot("laundry_basket", 588, 210, "세탁바구니", "푸른 실밥이 같은 셔츠를 찾았다. 갈색 얼룩에 커피 향이 밴다. 주머니에 두 주 전 주차 영수증이 있다. 입차 시각은 21시 40분.",
                "shirt", "흰옷이 잔뜩 섞였다. 욕실에 따로 걸어 둔 셔츠에서 남편 옷을 구별할 표식을 찾아보자."),
            Spot("slip", 535, 254, "젖은 종이", "주차비 영수증 뒷장이다. 윗부분이 뜯겼다. 나머지는 옷 주머니에 남았을까?"),
            Spot("line", 295, 123, "빨랫줄", "짝이 맞지 않는 양말들이 걸렸다. 저녁마다 급하게 빨래를 돌렸나 보다.")),
        Area("car", "차 안",
            Spot("cup", 308, 214, "컵 홀더", "뚜껑 한쪽이 찌그러졌다. 마른 커피 자국이 조수석까지 길게 튀었다. 앞 유리 위 카메라는 이쪽을 향해 있다."),
            Spot("keys", 215, 203, "차 열쇠", "열쇠에 달린 가죽 꼬리표가 얼룩덜룩하다. 뒷면에는 수선집 도장이 찍혀 있다."),
            Spot("parking", 416, 312, "주차권", "같은 상가에 열 번이나 들렀다. 첫 방문 날짜만 지워졌다. 집에서 빨래할 때 빠진 주차권이 있지 않을까?"),
            Spot("umbrella", 255, 310, "접힌 우산", "비가 쏟아지는데 우산은 뽀송하다. 차에서 내리지 않고 누군가를 기다렸을까?"),
            Spot("navigation", 320, 101, "내비게이션", "최근 목적지는 늘 같은 골목이다. 즐겨찾기 이름은 딱 두 글자. '서연'."),
            Spot("shopping_bag", 419, 181, "명품 쇼핑백", "쇼핑백은 비어 있다. 바닥에 얇은 포장지만 남았다. 가게에서 무슨 얘기를 했을까?"),
            Puzzle(Spot("blackbox", 225, 43, "블랙박스", "주차 영수증에 찍힌 시각과 같은 녹화 파일을 찾았다. 첫 방문 직전, 차 안을 비추는 영상이다.",
                "laundry_basket", "녹화 파일이 수백 개다. 집 세탁바구니에 남은 주차 영수증에서 날짜를 먼저 찾아야겠다.", "wardrobe"),
                "그날 밤의 녹화 파일이 세 개다. 영수증에 적힌 입차 시각과 맞는 기록은 어느 쪽일까?",
                "이때는 주차장 입구가 보이지 않는다. 영수증에 찍힌 시각은 밤 9시 40분이었다.",
                2, "20:40", "21:40", "22:10")),
        Area("office", "회사 / 사무실",
            Door("copyroom", 375, "복사실"),
            Spot("monitor", 161, 99, "남편 모니터", "오늘은 야근 기록이 없다. 화면 한쪽에 노란 메모지가 붙어 있다."),
            Spot("phone", 211, 113, "빨간 전화기", "마지막 발신 시각은 저녁 여덟 시. 통화가 끝난 직후 복사실 복합기가 작동한 기록이 보인다."),
            Puzzle(Spot("desk_drawer", 256, 152, "책상 서랍", "아래 칸의 계약서 사이에 명함 한 장이 끼었다. 뒷면에 '견적서는 외투에'라는 메모가 있다.",
                "printer", "파일이 수십 권이다. 복사실 복합기에 방금 복사한 종이가 남았다. 어떤 서류부터 볼지 알아내자."),
                "서류함 안에 파일이 가득하다. 복사된 명함에 원본을 넣어 둔 자리가 적혀 있었다.",
                "매출 장부만 가득하다. 명함 뒷면에는 서류함 맨 아래라고 쓰여 있었다.",
                3, "위", "가운데", "아래"),
            Spot("coat_pocket", 480, 124, "겉옷 주머니", "안주머니의 봉투에 명함과 같은 도장이 찍혔다. 봉투 너머로 금액이 어렴풋이 비친다.",
                "desk_drawer", "여러 업체의 봉투가 섞여 있다. 남편 책상 서랍에서 거래처 이름부터 확인하자.", "bin"),
            Spot("cups", 110, 269, "찻잔 두 개", "잔 두 개가 나란히 놓였다. 하나는 뜨거운데 다른 하나는 먼지가 앉았다."),
            Spot("shelf", 527, 139, "거래 장부", "회사 거래처 목록에는 서연이라는 이름이 없다. 개인적으로 맡긴 일인가 보다.")),
        Area("copyroom", "회사 / 복사실",
            Spot("printer", 198, 172, "복합기", "복사된 명함 뒷면에 '원본은 사무실 왼쪽 서류함 아래 칸'이라고 적혀 있다."),
            Spot("bin", 562, 221, "휴지통", "구겨진 견적서 초안. '특급 요금 포함'이라고 적혀 있다. 원본과 대조하면 사무실 겉옷의 기억을 더 쉽게 읽을 수 있겠다."))
    };
}
