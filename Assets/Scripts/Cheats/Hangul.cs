using System.Collections.Generic;

/// <summary>한글 글자를 자음과 모음으로 나눈다.</summary>
public static class Hangul
{
    private const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
    private const string Vowels = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
    // 받침이 없는 경우가 0번이다.
    private const string Finals = " ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
    private const char First = '가';
    private const char Last = '힣';

    /// <summary>한 글자를 이루는 자모를 순서대로 돌려준다. 한글이 아니면 그 글자를 그대로 돌려준다.</summary>
    public static IEnumerable<char> Split(char letter)
    {
        if (letter < First || letter > Last)
        {
            yield return letter;
            yield break;
        }

        int code = letter - First;
        yield return Initials[code / (Vowels.Length * Finals.Length)];
        yield return Vowels[code / Finals.Length % Vowels.Length];
        if (code % Finals.Length > 0)
        {
            yield return Finals[code % Finals.Length];
        }
    }
}
