using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 배경음악과 효과음. 다른 스크립트를 고치지 않도록, 게임 상태와 입력을 지켜보다가 맞는 소리를 낸다.
public class GameAudio : MonoBehaviour
{
    [Serializable]
    public class Sound
    {
        public string name;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Serializable]
    public class SceneMusic
    {
        public string scene;
        public AudioClip clip;
    }

    public List<Sound> sounds = new List<Sound>();
    public List<SceneMusic> music = new List<SceneMusic>();
    public AudioClip introMusic;      // 인트로 컷신
    public AudioClip mapMusic;        // 탐색 중 동네 지도. 방 안에서는 씬 음악을 튼다
    public AudioClip verdictMusic;    // 판정을 듣는 동안
    public AudioClip endingGoodMusic; // 맞혔을 때의 엔딩
    public AudioClip endingBadMusic;  // 틀렸거나 모를 때의 엔딩
    public AudioClip spiritMusic;     // 영적능력에 따라 변하는 곡(탐색)
    public AudioClip spiritMusicThin; // 같은 곡에서 저음과 타악만 남긴 판. 영적능력이 줄수록 이쪽이 들린다
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    public float musicFadeSeconds = 0.8f;
    public float blipInterval = 0.07f; // 대사 글자 소리 사이의 최소 간격

    public static readonly List<string> History = new List<string>(); // 최근에 낸 소리 이름. 자동 점검용

    static GameAudio instance;

    AudioSource musicSource, thinSource, sfxSource, blipSource;
    AudioClip sceneMusic;
    float musicLevel, fullness = 1f;
    PropMarker marker;
    IntroScreen intro;
    LocationView location;
    TMP_Text popupTitle;
    GameObject timeWarning;
    bool linked, warned;
    GameState state;
    int spirit, money, reputation, slotted;
    CardSlot[] slots = new CardSlot[0];
    readonly List<(TypingDialogue dialogue, TMP_Text body)> dialogues = new List<(TypingDialogue, TMP_Text)>();
    readonly List<int> visible = new List<int>();
    readonly List<RaycastResult> hits = new List<RaycastResult>();
    float nextBlip;
    string scene;

    void Awake()
    {
        instance = this;
        History.Clear();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = 0f;
        thinSource = gameObject.AddComponent<AudioSource>();
        thinSource.loop = true;
        thinSource.volume = 0f;
        sfxSource = gameObject.AddComponent<AudioSource>();
        blipSource = gameObject.AddComponent<AudioSource>();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    public static void Play(string name)
    {
        if (instance != null) instance.PlaySound(name);
    }

    void PlaySound(string name)
    {
        Sound sound = sounds.Find(candidate => candidate.name == name);
        if (sound == null || sound.clip == null) return;
        Note(name);
        sfxSource.PlayOneShot(sound.clip, sound.volume * sfxVolume);
    }

    static void Note(string name)
    {
        if (History.Count >= 64) History.RemoveAt(0);
        History.Add(name);
    }

    // 씬이 바뀌면 그 씬의 음악을 고르고, 지켜볼 대사창과 카드 칸을 다시 찾는다.
    void OnSceneLoaded(Scene loaded, LoadSceneMode mode)
    {
        if (scene != null) PlaySound("whoosh");
        scene = loaded.name;
        SceneMusic match = music.Find(candidate => candidate.scene == scene);
        if (match != null) sceneMusic = match.clip;
        marker = null;
        linked = warned = false;
        var view = FindAnyObjectByType<LocationView>(FindObjectsInactive.Include);
        location = view;
        intro = FindAnyObjectByType<IntroScreen>(FindObjectsInactive.Include);
        Transform popup = view != null ? view.transform.Find("CardPopup") : null;
        popupTitle = popup == null ? null : System.Array.Find(popup.GetComponentsInChildren<TMP_Text>(true), text => text.name == "Title");
        timeWarning = null;
        foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (text.name == "TimeWarning") timeWarning = text.gameObject;

        slots = FindObjectsByType<CardSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        slotted = 0;
        dialogues.Clear();
        visible.Clear();
        foreach (var dialogue in FindObjectsByType<TypingDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform body = dialogue.transform.Find("Box/Body");
            if (body == null || !body.TryGetComponent(out TMP_Text text)) continue;
            dialogues.Add((dialogue, text));
            visible.Add(0);
        }
    }

    void Update()
    {
        UpdateMusic();
        WatchState();
        WatchClicks();
        WatchDialogues();
        WatchSlots();
        WatchExplore();
        var keys = Keyboard.current;
        if (scene == "Explore" && keys != null && keys.eKey.wasPressedThisFrame) PlaySound("inspect");
    }

    // 지금 틀 곡. 판정 중과 엔딩은 씬 음악 대신 상황에 맞는 곡을 튼다.
    AudioClip WantedMusic()
    {
        if (intro != null && intro.isActiveAndEnabled && introMusic != null) return introMusic;
        if (scene == "Explore" && mapMusic != null && location != null && !location.isActiveAndEnabled) return mapMusic;
        if (scene == "Result" && GameFlow.Current == Phase.Verdict && verdictMusic != null) return verdictMusic;
        if (scene == "Ending" && endingGoodMusic != null && endingBadMusic != null)
            return VerdictPanel.Last >= Verdict.Fact ? endingGoodMusic : endingBadMusic;
        return sceneMusic;
    }

    // 다른 곡으로 바뀔 때는 줄였다가 바꾸고 다시 키운다.
    // 탐색 곡은 영적능력이 줄수록 선율이 빠져, 0이 되면 저음과 타악만 남는다.
    void UpdateMusic()
    {
        AudioClip wanted = WantedMusic();
        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, musicFadeSeconds);
        if (musicSource.clip != wanted)
        {
            musicLevel = Mathf.MoveTowards(musicLevel, 0f, step);
            if (musicLevel <= 0f)
            {
                musicSource.clip = wanted;
                thinSource.clip = wanted != null && wanted == spiritMusic ? spiritMusicThin : null;
                if (wanted != null) musicSource.Play();
                if (thinSource.clip != null) thinSource.Play();
            }
        }
        else musicLevel = Mathf.MoveTowards(musicLevel, 1f, step);

        bool reacts = thinSource.clip != null && state != null && state.SpiritMax > 0;
        fullness = Mathf.MoveTowards(fullness, reacts ? Mathf.Clamp01((float)state.SpiritCurrent / state.SpiritMax) : 1f, Time.unscaledDeltaTime);
        musicSource.volume = musicVolume * musicLevel * (thinSource.clip != null ? fullness : 1f);
        thinSource.volume = musicVolume * musicLevel * (1f - fullness);
        if (thinSource.clip != null && Mathf.Abs(thinSource.timeSamples - musicSource.timeSamples) > 4000)
            thinSource.timeSamples = musicSource.timeSamples; // 두 판이 어긋나면 다시 맞춘다
    }

    // 탐색: 방을 드나들 때, 단서가 이어져 값이 깎일 때, 시간이 얼마 안 남았을 때.
    void WatchExplore()
    {
        if (scene != "Explore") return;
        var view = popupTitle != null ? popupTitle.GetComponentInParent<LocationView>(true) : null;
        PropMarker first = view != null ? view.GetComponentInChildren<PropMarker>() : null;
        if (first != null && first != marker) PlaySound("door");
        marker = first;

        bool link = popupTitle != null && popupTitle.isActiveAndEnabled && popupTitle.text.Contains("단서 연결");
        if (link && !linked) PlaySound("link");
        linked = link;

        bool warn = timeWarning != null && timeWarning.activeInHierarchy;
        if (warn && !warned) PlaySound("warning");
        warned = warn;
    }

    // 영적능력·복채·평판이 바뀐 순간을 잡는다. GameState는 판마다 새로 만들어지므로 매번 확인한다.
    void WatchState()
    {
        GameState now = GameState.Instance;
        if (now != state)
        {
            state = now;
            Remember();
            return;
        }
        if (state == null) return;
        if (state.SpiritCurrent < spirit) PlaySound("memory");
        if (state.Reputation > reputation) PlaySound("verdict_good");
        else if (state.Reputation < reputation) PlaySound("verdict_bad");
        if (state.Money > money) PlaySound("coin");
        else if (state.Money < money) PlaySound("buy");
        Remember();
    }

    void Remember()
    {
        if (state == null) return;
        spirit = state.SpiritCurrent;
        money = state.Money;
        reputation = state.Reputation;
    }

    // 마우스로 누른 것이 버튼·카드·고양이·달이면 소리를 낸다.
    void WatchClicks()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return;
        var pointer = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
        hits.Clear();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0) return;
        GameObject top = hits[0].gameObject;
        var button = top.GetComponentInParent<Button>();
        if (button != null)
        {
            if (button.interactable) PlaySound("click");
        }
        else if (top.GetComponentInParent<DraggableCard>() != null) PlaySound("card_pick");
        else if (top.GetComponentInParent<TitleCat>() != null) PlaySound("cat");
        else if (top.GetComponentInParent<TitleShootingStar>() != null) PlaySound("star");
    }

    // 대사가 한 글자씩 나올 때 톡톡 소리를 낸다.
    void WatchDialogues()
    {
        for (int i = 0; i < dialogues.Count; i++)
        {
            (TypingDialogue dialogue, TMP_Text body) = dialogues[i];
            if (dialogue == null || !dialogue.isActiveAndEnabled) continue;
            int now = Mathf.Min(body.maxVisibleCharacters, body.text.Length);
            if (now > visible[i] && Time.unscaledTime >= nextBlip)
            {
                Sound blip = sounds.Find(candidate => candidate.name == "blip");
                if (blip != null && blip.clip != null)
                {
                    blipSource.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
                    blipSource.PlayOneShot(blip.clip, blip.volume * sfxVolume);
                    Note("blip");
                }
                nextBlip = Time.unscaledTime + blipInterval;
            }
            visible[i] = now;
        }
    }

    // 제출 칸에 카드가 들어가거나 빠지면 소리를 낸다.
    void WatchSlots()
    {
        int count = 0;
        foreach (CardSlot slot in slots)
            if (slot != null && slot.Card != null) count++;
        if (count != slotted) PlaySound("card_place");
        slotted = count;
    }
}
