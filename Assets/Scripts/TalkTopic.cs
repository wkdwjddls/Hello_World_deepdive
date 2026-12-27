using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 현자가 손님에게 말을 걸 때의 이야깃거리 하나. 손님의 사연에 맞는 질문 하나와 엉뚱한 질문들로 이루어진다.
/// </summary>
[Serializable]
public class TalkTopic
{
    /// <summary>엉뚱한 질문과, 그 질문을 들은 손님의 짧은 반응.</summary>
    [Serializable]
    public class Mistake
    {
        public string question;
        public string reaction;
    }

    [Tooltip("손님의 사연과 방문 목적에 맞는 질문")]
    [SerializeField] private string rightQuestion;
    [SerializeField] private Mistake[] mistakes;
    [Tooltip("올바른 질문을 들은 손님이 털어놓는 말. 한숨, 생각, 평소 모습을 돌아가며 한 줄씩 말한다")]
    [SerializeField, TextArea(1, 3)] private string[] confession;

    public static TalkTopic FromCsv(string right, Mistake[] wrong, string[] lines)
    {
        return new TalkTopic { rightQuestion = right, mistakes = wrong, confession = lines };
    }

    public string RightQuestion => rightQuestion;
    public IReadOnlyList<Mistake> Mistakes => mistakes;
    public IReadOnlyList<string> Confession => confession;
}

