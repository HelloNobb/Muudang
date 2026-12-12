using System.Collections.Generic;
using UnityEngine;

// 의뢰 하나(에피소드)의 전체 데이터.
[CreateAssetMenu(menuName = "Jam/Episode")]
public class EpisodeData : ScriptableObject
{
    public string id;
    public string clientName;
    public string birthDate;
    [TextArea] public string question;
    public List<string> requestLines = new List<string>(); // "화자: 내용" 형식
    public List<LocationData> locations = new List<LocationData>();
    public float timeLimitSeconds = 90f;
    public List<SceneCardData> requiredEvidence = new List<SceneCardData>();
    public List<VerdictResult> results = new List<VerdictResult>(); // Verdict별 1개
}
