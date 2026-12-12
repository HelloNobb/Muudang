using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// 에피소드 1 데이터 에셋을 CLAUDE.md 표대로 만들거나 덮어쓴다.
public static class Episode1Menu
{
    const string Folder = "Assets/_Shared/Data/Episodes/Ep1";
    const string SceneArtFolder = "Assets/A_Explore/Art/Explore/Scenes"; // 장면 카드 그림 160×120. 파일명 = 소품 id
    const string ClueArtFolder = "Assets/A_Explore/Art/Explore/Clues";   // 장면 그림이 아직 없는 카드에 대신 쓴다

    static readonly (string id, string name)[] Locations =
    {
        ("home", "집"),
        ("car", "차"),
        ("office", "회사"),
    };

    // 장소 번호, 소품 id, 소품 이름, 장면 설명, 종류, 비용
    static readonly (int location, string id, string name, string scene, CardType type, int cost)[] Props =
    {
        (0, "shirt", "셔츠", "립스틱 자국 같아 보이는 걸 빠는 남편", CardType.Fake, 10),
        (0, "laundry_basket", "세탁바구니", "남편 셔츠 소매 커피 얼룩, 2주 전 날짜 영수증", CardType.Fact, 20),
        (0, "husband_drawer", "남편 서랍", "포장된 여성용 향수 상자", CardType.Fake, 10),
        (1, "shopping_bag", "명품 쇼핑백", "어두운 배경, 남편이 한 여성과 마주 앉아 심각하게 대화", CardType.Fake, 10),
        (1, "navigation", "내비게이션", "화면에 '서연…'이 보이고 남편이 초조하게 운전", CardType.Fact, 20),
        (1, "blackbox", "블랙박스 메모리칩", "조수석 흰 가방에 커피가 쏟아지고 깜짝 놀라는 남편", CardType.Fact, 30),
        (2, "monitor", "남편 모니터", "포스트잇 '서연 - 8시 전화'", CardType.Neutral, 10),
        (2, "desk_drawer", "책상 서랍", "명함 '명품 수선실, 대표 김서연'", CardType.Fact, 40),
        (2, "coat_pocket", "겉옷 주머니", "견적서 '80만 원 - '", CardType.Fact, 30),
    };

    static readonly string[] RequiredEvidenceIds = { "blackbox", "desk_drawer", "coat_pocket" };

    const string Question = "남편이 2주 전부터 밤마다 야근이라며 늦게 들어와요. 어제는 통장에서 '김서연'이란 "
        + "여자한테 80만 원을 보냈더라고요. 신령님, 제 남편... 바람피우는 걸까요?";

    // 장소·소품·카드·에피소드 에셋을 만들고 서로 연결한다. 카드 그림은 소품 id와 같은 이름의 장면 그림, 없으면 단서 그림을 넣는다.
    [MenuItem("Tools/Jam/Create Episode1")]
    public static void CreateEpisode1()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();

        var locations = new List<LocationData>();
        for (int i = 0; i < Locations.Length; i++)
        {
            var location = LoadOrCreate<LocationData>($"Location_{Locations[i].id}");
            location.id = Locations[i].id;
            location.displayName = Locations[i].name;
            location.mapPosition = new Vector2((i + 1) / 4f, 0.5f); // TODO(기획): 지도 배치
            location.props.Clear();
            locations.Add(location);
        }

        var cards = new Dictionary<string, SceneCardData>();
        foreach (var row in Props)
        {
            var card = LoadOrCreate<SceneCardData>($"Card_{row.id}");
            card.id = row.id;
            card.title = row.name; // TODO(기획): 카드 제목
            card.description = row.scene;
            card.type = row.type;
            card.image = AssetDatabase.LoadAssetAtPath<Sprite>($"{SceneArtFolder}/{row.id}.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{ClueArtFolder}/{row.id}.png");
            cards[row.id] = card;

            var location = locations[row.location];
            var prop = LoadOrCreate<PropData>($"Prop_{row.id}");
            prop.id = row.id;
            prop.displayName = row.name;
            prop.spiritCost = row.cost;
            prop.card = card;
            prop.position = new Vector2((location.props.Count + 1) / 4f, 0.5f); // TODO(기획): 소품 배치
            prop.unlockAfter = null;
            location.props.Add(prop);
        }

        var episode = LoadOrCreate<EpisodeData>("Episode1");
        episode.id = "ep1";
        episode.clientName = "의뢰인"; // TODO(기획): 이름 미정
        episode.birthDate = "1992년 3월 14일"; // TODO(기획): 임시
        episode.question = Question;
        episode.requestLines = new List<string> // TODO(기획): 의뢰 대사
        {
            "무당: 어서 오시게. 신령님 앞이니 편히 말해 보게.",
            "의뢰인: 남편이 2주 전부터 밤마다 야근이라며 늦게 들어와요.",
            "의뢰인: 어제는 통장에서 '김서연'이란 여자한테 80만 원을 보냈더라고요.",
            "의뢰인: 신령님, 제 남편... 바람피우는 걸까요?",
            "무당: 흠… 신령님께 여쭤볼 테니, 생년월일을 대 보게.",
            "의뢰인: 1992년 3월 14일이에요.",
        };
        episode.locations = locations;
        episode.timeLimitSeconds = 90f;
        episode.requiredEvidence = new List<SceneCardData>();
        foreach (var id in RequiredEvidenceIds) episode.requiredEvidence.Add(cards[id]);
        episode.results = new List<VerdictResult>
        {
            // TODO(기획): 의뢰인 반응 대사는 임시
            Result(Verdict.FactWithEvidence, 100, 10, 20, "바람은 무슨. 가방에 커피 쏟아 놓고, 수선집 사장한테 팔십만 원 주고 빌러 다니는 중이여.",
                "의뢰인: ....", "의뢰인: 헉!!! 그러고 보니 요즘 그 가방이 안 보였어요...", "의뢰인: 맞는 것 같아요! 신령님, 감사합니다!"),
            Result(Verdict.Fact, 60, 5, 10, "바람은 아니여. 뭘 숨기긴 하는디, 여자 문제는 아녀.",
                "의뢰인: ....", "의뢰인: 바람은 아니라니... 다행이에요.", "의뢰인: 뭘 숨기는지는 제가 직접 물어볼게요."),
            Result(Verdict.False, 0, -10, -20, "…서연이라는 년이 있구먼. 단단히 붙들어야 쓰겄어.",
                "의뢰인: ....", "의뢰인: 아닌데요...", "의뢰인: 그 사람 그럴 사람 아니에요. 괜히 왔나 봐요..."),
            Result(Verdict.Unknown, 0, -5, -5, "…오늘은 신령님이 말씀을 아끼시네.",
                "의뢰인: ....", "의뢰인: 네? 그게 다예요...?", "의뢰인: 복채가 아깝네요..."),
        };

        AssetDatabase.SaveAssets();
        Selection.activeObject = episode;
        Debug.Log($"에피소드 1 생성 완료: {Folder}");
    }

    // 경로에 에셋이 있으면 불러오고 없으면 새로 만든다. 덮어써도 GUID가 유지된다.
    static T LoadOrCreate<T>(string assetName) where T : ScriptableObject
    {
        string path = $"{Folder}/{assetName}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // 판정 하나의 대사와 보상을 묶는다.
    static VerdictResult Result(Verdict verdict, int money, int reputation, int trust, string line, params string[] clientLines)
    {
        return new VerdictResult
        {
            verdict = verdict,
            shamanLines = new List<string> { $"무당: {line}" },
            clientLines = new List<string>(clientLines),
            moneyDelta = money,
            reputationDelta = reputation,
            trustDelta = trust,
        };
    }
}
