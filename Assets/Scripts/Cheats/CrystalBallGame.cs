using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 구슬 컨닝. 수정 구슬을 문질러 안개를 걷으면, 단어가 자음과 모음으로 흩어져 떠다니고 그 사이에 방해하는 글자가 섞여 있다.
/// 1단계는 알파벳 하나, 2단계는 같은 알파벳 여러 개, 3단계는 앞 글자부터 쳐야 하는 영어 단어, 4단계는 서로 다른 알파벳, 5단계는 알파벳과 숫자, 6단계는 떠다니는 세 글자 단어 둘,
/// 7단계는 덧셈과 뺄셈 하나씩과 알파벳 둘, 8단계와 9단계는 숫자, 알파벳, 세 글자 단어, 덧셈, 뺄셈이 하나씩이다.
/// 글자와 같은 키(식은 답)를 눌러 모두 없애고 안개를 걷으면, 자음과 모음이 모여 단어가 된다. 틀린 키를 누르면 손님이 의심한다.
/// </summary>
public class CrystalBallGame : CheatGame, IDragHandler
{
    // 이만큼 문지를 때마다 반짝임이 튄다.
    private const float SparkDistance = 140f;

    // 문지르기 전에도 은은하게 빛나는 밝기
    private const float IdleGlow = 0.16f;

    // 충분히 걷은 뒤 남은 안개가 사라지는 시간(초)
    private const float ClearDuration = 0.4f;

    // 손을 멈춘 뒤 문지르는 소리가 잦아드는 시간(초)
    private const float QuietDuration = 0.25f;

    // 튜토리얼에서 손을 멈춘 뒤 문지르라고 다시 알려 주기까지의 시간(초)
    private const float RubReminder = 1.2f;

    // 안개가 이보다 옅어야 그 자리의 글자를 알아본 것으로 본다.
    private const float VisibleFog = 0.6f;

    // 겹친 글자가 서로 밀려나는 빠르기
    private const float PushSpeed = 4f;

    // 영어 단어가 가운데에서 벗어나는 거리와 빠르기
    private const float WordWander = 18f;
    private const float WordWanderSpeed = 0.35f;

    // 단어가 잘 읽히도록 다른 글자가 더 멀리 비켜나는 거리
    private const float WordMargin = 16f;
    private const float SumMargin = 10f;

    // 단어가 들어갈 원의 크기 (구슬의 반지름이 1). 가장자리에 닿지 않게 여유를 둔다.
    private const float TextRadius = 0.86f;

    // 떠다니는 단어의 빠르기와, 두 단어가 겹치지 않게 벌어지는 거리 (가로는 단어의 폭에 더하는 여유)
    private const float WordSpeed = 32f;
    private const float WordGapX = 30f;
    private const float WordGapY = 64f;

    private const int SameLettersStage = 2;
    private const int WordStage = 3;
    private const int MixedLettersStage = 4;
    private const int DigitsStage = 5;
    private const int TwoWordsStage = 6;
    private const int SumStage = 7;

    // 글자를 고르게 흩어 놓는 각도 (황금각)
    private const float SpreadAngle = 137.5f;

    // 앞 글자부터 쳐야 하는 영어 단어 하나
    private class Word
    {
        // 아직 치지 않은 글자 (순서대로)
        public readonly List<DriftingLetter> letters = new List<DriftingLetter>();
        public int length;
        public float phase;
        public Vector2 center;
        // 0이면 떠다니지 않고 가운데 근처를 맴돈다.
        public Vector2 velocity;
    }

    [Header("안개")]
    [Tooltip("안개를 이만큼 걷으면 나머지도 저절로 걷힌다 (1 = 전부)")]
    [SerializeField, Range(0.1f, 1f)] private float requiredClear = 0.8f;
    [Tooltip("한 번에 닦이는 넓이 (구슬 반지름의 몇 배인지)")]
    [SerializeField, Range(0.05f, 1f)] private float brushRadius = 0.34f;
    [Tooltip("닦이는 정도. 클수록 적게 문질러도 걷힌다")]
    [SerializeField, Range(0.01f, 1f)] private float brushStrength = 0.34f;
    [Tooltip("구슬 부분의 영역. 이 원 안에서 문질러야 한다")]
    [SerializeField] private RectTransform ball;
    [Tooltip("UI/CrystalFog 셰이더를 쓰는 안개 그림. 글자보다 앞에 둔다")]
    [SerializeField] private RawImage fog;
    [SerializeField] private Image glow;
    [Tooltip("문지르는 손끝에서 튀는 반짝임")]
    [SerializeField] private ParticleStyle rubSparks;
    [Tooltip("문지르는 동안 나는 소리")]
    [SerializeField] private LoopSound rubSound;

    [Header("떠다니는 글자")]
    [Tooltip("복제해서 사용할 글자 (비활성 상태로 둔다)")]
    [SerializeField] private DriftingLetter letterTemplate;
    [Tooltip("섞일 수 있는 알파벳 (대문자). ㅇ을 닮은 O, ㄴ을 닮은 L처럼 한글 자모와 헷갈리는 것은 넣지 않는다")]
    [SerializeField] private string intruders = "GKMNPRSW";
    [Tooltip("같은 알파벳이 여러 개 나오는 단계(2단계)에서의 수")]
    [SerializeField, Min(1)] private int sameLetterCount = 4;
    [Tooltip("서로 다른 알파벳이 나오는 단계(4단계)에서의 수")]
    [SerializeField, Min(0)] private int intruderCount = 5;
    [Tooltip("섞일 수 있는 숫자. ㅇ을 닮은 0, ㅣ를 닮은 1, ㄱ을 닮은 7은 넣지 않는다")]
    [SerializeField] private string digits = "2345689";
    [Tooltip("식의 색. 옆에 떠다니는 자음과 모음이 식의 일부로 보이지 않게 한다")]
    [SerializeField] private Color sumColor = new Color(1f, 0.85f, 0.45f);
    [Tooltip("3단계에서 나올 수 있는 영어 단어 (대문자 A~Z만). 한글 자모와 헷갈리는 알파벳이 든 단어는 넣지 않는다")]
    [SerializeField] private string[] englishWords = { "WAND", "DWARF", "GUARD", "SWARM", "SPARK", "KARMA", "SWAMP", "DAWN", "DUSK", "MAGMA" };
    [Tooltip("6, 8, 9단계에서 나올 수 있는 세 글자 영어 단어. 위와 같은 알파벳만 쓴다")]
    [SerializeField] private string[] shortWords = { "WAR", "RAM", "SUN", "RUN", "MUD", "MAD", "SAD", "FAN", "MAP", "RAW", "SAW", "GAS", "DAM", "MUG", "PAN", "RUG", "FUR", "GUM", "NAP", "RAG" };
    [Tooltip("영어 단어의 글자 사이 간격")]
    [SerializeField, Min(0f)] private float wordSpacing = 42f;
    [Tooltip("글자가 떠다니는 넓이 (구슬 반지름의 몇 배인지)")]
    [SerializeField, Range(0.1f, 1f)] private float driftArea = 0.78f;
    [Tooltip("글자끼리 이보다 가까워지면 겹치지 않게 서로 밀어낸다")]
    [SerializeField, Min(0f)] private float spacing = 50f;
    [Tooltip("알파벳을 없앴을 때 튀는 반짝임")]
    [SerializeField] private ParticleStyle eraseBurst;
    [SerializeField] private AudioClip eraseSound;
    [Tooltip("틀린 키를 눌렀을 때 나는 소리")]
    [SerializeField] private AudioClip missSound;
    [Tooltip("안개를 다 걷었는데 알파벳이 남아 있으면 나타나는 안내")]
    [SerializeField] private CanvasGroup keyHint;
    [SerializeField] private TMP_Text keyHintText;
    [SerializeField] private string letterHint = "알파벳과 같은 키를 눌러 없애세요";
    [SerializeField] private string wordHint = "단어를 앞 글자부터 차례로 치세요";
    [SerializeField] private string digitHint = "같은 글자의 키를 눌러 없애세요";
    [SerializeField] private string sumHint = "식의 답을 숫자 키로 누르세요";
    [SerializeField] private string mixHint = "단어는 앞 글자부터, 식은 답을 누르세요";

    [Header("단어")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("자음과 모음이 모여 단어가 되는 시간(초)")]
    [SerializeField, Min(0.1f)] private float gatherDuration = 0.9f;

    [Header("튜토리얼 안내")]
    [SerializeField] private string rubGuide = "구슬을 누른 채 문질러 안개를 걷으세요";
    [Tooltip("{0}에는 눌러야 하는 알파벳이 들어간다")]
    [SerializeField] private string keyGuide = "키보드에서 {0} 키를 누르세요";

    private readonly List<DriftingLetter> jamo = new List<DriftingLetter>();
    private readonly List<DriftingLetter> aliens = new List<DriftingLetter>();
    // 지금 떠 있는 영어 단어. 글자는 aliens에도 들어 있다.
    private readonly List<Word> words = new List<Word>();
    private FogMask mask;
    private float rubbed;
    private float lastRubTime;
    private float nextSpark;
    private bool isClear;
    private bool isSolved;
    private float gathered;
    // 줄이기 전 단어의 글자 크기. 아직 재지 않았으면 0.
    private float wordSize;

    // 단어가 모이는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    public override TutorialStep? Step
    {
        get
        {
            // 문지르는 동안에는 시간이 흐르게 두고, 손을 멈추면 다시 알려 준다.
            if (!isClear)
            {
                return TutorialStep.Circle(0, rubGuide, ball.position, Radius + 14f, rubbed > 0f ? RubReminder : 0.3f, lastRubTime);
            }
            if (isSolved || aliens.Count == 0 || fog.color.a > 0f)
            {
                return null;
            }
            DriftingLetter next = aliens[0];
            return TutorialStep.Circle(1 + aliens.Count, string.Format(keyGuide, next.Letter), next.transform.position, 40f, 0.4f);
        }
    }

    protected override Vector3 Center => ball.position;

    private FogMask Mask => mask ??= new FogMask();
    // 축복을 받으면 조금만 닦아도 모두 걷힌다.
    private float RequiredClear => Blessings.Amount(BlessingKind.ClearBall, requiredClear);
    private float Radius => ball.rect.width * 0.5f;

    private void OnDestroy()
    {
        if (mask != null)
        {
            Destroy(mask.Texture);
        }
    }

    protected override void OnPrepare()
    {
        rubGuide = SageTutorialLines.Read("CrystalBallGame", "rubGuide", rubGuide);
        keyGuide = SageTutorialLines.Read("CrystalBallGame", "keyGuide", keyGuide);
        letterHint = SageTutorialLines.Read("CrystalBallGame", "letterHint", letterHint);
        wordHint = SageTutorialLines.Read("CrystalBallGame", "wordHint", wordHint);
        digitHint = SageTutorialLines.Read("CrystalBallGame", "digitHint", digitHint);
        sumHint = SageTutorialLines.Read("CrystalBallGame", "sumHint", sumHint);
        mixHint = SageTutorialLines.Read("CrystalBallGame", "mixHint", mixHint);
        rubbed = 0f;
        nextSpark = SparkDistance;
        isClear = false;
        isSolved = false;
        gathered = 0f;
        keyHint.alpha = 0f;
        Mask.Fill();
        fog.texture = Mask.Texture;
        SetFogAlpha(1f);

        keyHintText.text = Stage switch
        {
            WordStage or TwoWordsStage => wordHint,
            DigitsStage => digitHint,
            SumStage => sumHint,
            > SumStage => mixHint,
            _ => letterHint,
        };
        ScatterIntruders();
        Refresh();
    }

    private void ScatterIntruders()
    {
        Clear(aliens);
        words.Clear();
        switch (Stage)
        {
            case SameLettersStage:
                ScatterTargets(Enumerable.Repeat(Pick(intruders, 1)[0], sameLetterCount));
                break;
            case WordStage:
                Spell(englishWords[Random.Range(0, englishWords.Length)], Vector2.zero, false);
                break;
            case MixedLettersStage:
                ScatterTargets(Pick(intruders, intruderCount));
                break;
            case DigitsStage:
                // 알파벳 셋과 숫자 둘, 또는 알파벳 둘과 숫자 셋
                int letterCount = Random.Range(2, 4);
                ScatterTargets(Pick(intruders, letterCount).Concat(Pick(digits, 5 - letterCount)));
                break;
            case TwoWordsStage:
                string first = shortWords[Random.Range(0, shortWords.Length)];
                // 어느 단어를 치는지 헷갈리지 않도록 같은 알파벳이 없는 단어와 짝짓는다.
                string second = PickOne(shortWords.Where(each => !each.Intersect(first).Any()), each => each != first);
                Spell(first, Vector2.up * WordGapY, true);
                Spell(second, Vector2.down * WordGapY, true);
                break;
            case SumStage:
                ScatterTargets(Pick(intruders, 2), true);
                break;
            case > SumStage:
                string word = shortWords[Random.Range(0, shortWords.Length)];
                char letter = Pick(new string(intruders.Where(each => !word.Contains(each)).ToArray()), 1)[0];
                ScatterTargets(new[] { letter, Pick(digits, 1)[0] }, true);
                Spell(word, Vector2.zero, true);
                break;
            default:
                ScatterTargets(Pick(intruders, 1));
                break;
        }
    }

    private string PickOne(IEnumerable<string> choices, System.Func<string, bool> otherwise)
    {
        string[] list = choices.ToArray();
        if (list.Length == 0)
        {
            list = shortWords.Where(otherwise).ToArray();
        }
        return list[Random.Range(0, list.Length)];
    }

    // 서로 다른 글자를 count개 고른다.
    private static char[] Pick(string letters, int count) => letters.OrderBy(_ => Random.value).Take(count).ToArray();

    // 없애야 하는 글자를 흩어 놓는다. 식도 나오면 덧셈과 뺄셈을 하나씩 더하고, 식 하나는 한 덩어리로 떠다닌다.
    private void ScatterTargets(IEnumerable<char> letters, bool hasSums = false)
    {
        char[] plain = letters.ToArray();
        Vector2[] places = Spread(plain.Length + (hasSums ? 2 : 0));
        for (int i = 0; i < plain.Length; i++)
        {
            aliens.Add(CreateLetter(plain[i], places[i]));
        }
        if (!hasSums)
        {
            return;
        }
        // 키 하나가 둘에 맞지 않도록, 답은 서로 다르고 떠다니는 숫자와도 다르다. 0과 1은 덧셈으로, 9는 뺄셈으로 만들 수 없다.
        int plus = PickAnswer(2, 9, plain);
        int minus = PickAnswer(0, 8, plain.Append((char)('0' + plus)));
        AddSum(plus, true, places[plain.Length]);
        AddSum(minus, false, places[plain.Length + 1]);
    }

    private static int PickAnswer(int min, int max, IEnumerable<char> used)
    {
        int[] choices = Enumerable.Range(min, max - min + 1).Where(each => !used.Contains((char)('0' + each))).ToArray();
        return choices[Random.Range(0, choices.Length)];
    }

    // 1부터 9까지의 수 두 개로 답이 answer인 식을 만든다.
    private void AddSum(int answer, bool isPlus, Vector2 place)
    {
        int second = isPlus ? Random.Range(1, answer) : Random.Range(1, 10 - answer);
        string shown = isPlus ? $"{answer - second}+{second}" : $"{answer + second}-{second}";
        DriftingLetter sum = CreateLetter((char)('0' + answer), place, shown);
        sum.Tint(sumColor);
        aliens.Add(sum);
    }

    protected override void OnPieceChanged()
    {
        wordText.text = Piece;
        IEnumerable<char> letters = (Piece ?? string.Empty).Where(each => !char.IsWhiteSpace(each));
        Scatter(jamo, letters.SelectMany(Hangul.Split).ToArray());
    }

    // 문장의 순서를 알 수 없도록 아무 데나 흩어 놓되, 한곳에 몰리지 않게 나선을 따라 놓는다.
    private void Scatter(List<DriftingLetter> list, char[] letters)
    {
        Clear(list);
        Vector2[] places = Spread(letters.Length);
        for (int i = 0; i < letters.Length; i++)
        {
            list.Add(CreateLetter(letters[i], places[i]));
        }
    }

    private Vector2[] Spread(int count)
    {
        float turn = Random.Range(0f, 360f);
        return Enumerable.Range(0, count).OrderBy(_ => Random.value).Select(place =>
        {
            float angle = (turn + place * SpreadAngle) * Mathf.Deg2Rad;
            float distance = Radius * driftArea * Mathf.Sqrt((place + 0.5f) / count);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }).ToArray();
    }

    private void Spell(string text, Vector2 center, bool isDrifting)
    {
        float angle = Random.value * 2f * Mathf.PI;
        var word = new Word
        {
            length = text.Length,
            phase = Random.value * 100f,
            center = center,
            velocity = isDrifting ? new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * WordSpeed : Vector2.zero,
        };
        foreach (char each in text)
        {
            DriftingLetter letter = CreateLetter(each, center);
            letter.Hold();
            word.letters.Add(letter);
            aliens.Add(letter);
        }
        words.Add(word);
        Arrange(word);
    }

    private DriftingLetter CreateLetter(char character, Vector2 position, string shown = null)
    {
        DriftingLetter letter = Instantiate(letterTemplate, letterTemplate.transform.parent);
        letter.gameObject.SetActive(true);
        letter.Launch(character, position, Radius * driftArea, shown);
        return letter;
    }

    // 단어의 글자는 흩어지지 않고 함께 움직인다.
    private void MoveWords()
    {
        for (int i = 0; i < words.Count; i++)
        {
            for (int j = i + 1; j < words.Count; j++)
            {
                PushApart(words[i], words[j]);
            }
        }
        foreach (Word word in words)
        {
            if (word.velocity != Vector2.zero)
            {
                word.center += word.velocity * Time.deltaTime;
                float limit = Radius * driftArea - HalfWidth(word);
                if (word.center.magnitude > limit)
                {
                    Vector2 normal = word.center.normalized;
                    word.center = normal * limit;
                    if (Vector2.Dot(word.velocity, normal) > 0f)
                    {
                        word.velocity = Vector2.Reflect(word.velocity, normal);
                    }
                }
            }
            Arrange(word);
        }
    }

    private float HalfWidth(Word word) => (word.length - 1) * 0.5f * wordSpacing;

    // 두 단어가 겹치려 하면 위아래로 비켜 간다.
    private void PushApart(Word a, Word b)
    {
        Vector2 way = b.center - a.center;
        float overlap = WordGapY - Mathf.Abs(way.y);
        if (overlap > 0f && Mathf.Abs(way.x) < HalfWidth(a) + HalfWidth(b) + WordGapX)
        {
            float push = (way.y < 0f ? -1f : 1f) * overlap * 0.5f * PushSpeed * Time.deltaTime;
            a.center.y -= push;
            b.center.y += push;
        }
    }

    private void Arrange(Word word)
    {
        Vector2 center = word.center;
        if (word.velocity == Vector2.zero)
        {
            float time = word.phase + Time.time * WordWanderSpeed;
            center += new Vector2(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f) * (2f * WordWander);
        }
        // 앞 글자부터 없어지므로 남은 글자는 뒤쪽 자리를 지킨다.
        int first = word.length - word.letters.Count;
        for (int i = 0; i < word.letters.Count; i++)
        {
            word.letters[i].MoveTo(center + new Vector2((first + i) * wordSpacing - HalfWidth(word), 0f));
        }
    }

    private static void Clear(List<DriftingLetter> list)
    {
        foreach (DriftingLetter letter in list)
        {
            // 사라지는 연출이 끝나 이미 없어졌을 수 있다.
            if (letter != null)
            {
                Destroy(letter.gameObject);
            }
        }
        list.Clear();
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pointer = ToBall(eventData.position, eventData);
        if (!IsLeft(eventData) || GameClock.IsPaused || !IsPlaying || isClear || pointer.magnitude > 1f)
        {
            return;
        }

        Mask.Wipe(ToBall(eventData.position - eventData.delta, eventData), pointer, brushRadius, brushStrength);
        rubbed += DragDelta(ball, eventData).magnitude;
        rubSound.Level = 1f;
        lastRubTime = Time.unscaledTime;
        if (rubbed >= nextSpark)
        {
            nextSpark = rubbed + SparkDistance;
            particles.Emit(PointerPosition(ball, eventData), rubSparks);
            spring.Punch(0.1f);
        }
        isClear = Mask.Cleared >= RequiredClear;
        if (isClear) SageAudio.Play("crystal_ball_cleaned", 0.75f);
        Refresh();
    }

    // 구슬 가운데가 (0, 0), 가장자리까지의 거리가 1인 좌표
    private Vector2 ToBall(Vector2 screenPosition, PointerEventData eventData)
    {
        return (ToLocal(ball, screenPosition, eventData) - ball.rect.center) / Radius;
    }

    private void Update()
    {
        rubSound.Level = Mathf.MoveTowards(rubSound.Level, 0f, Time.deltaTime / QuietDuration);
        if (isClear || IsFound)
        {
            SetFogAlpha(Mathf.MoveTowards(fog.color.a, 0f, Time.deltaTime / ClearDuration));
        }

        if (isSolved)
        {
            Assemble();
        }
        else if (IsPlaying && !GameClock.IsPaused)
        {
            MoveWords();
            Separate();
            ReadKeys();
            if (isClear && aliens.Count == 0)
            {
                Solve();
            }
        }
        // 튜토리얼에서는 안내가 같은 말을 한다.
        bool needsKey = isClear && aliens.Count > 0 && !IsGuided;
        keyHint.alpha = Mathf.MoveTowards(keyHint.alpha, needsKey ? 1f : 0f, Time.deltaTime * 4f);
        Refresh();
    }

    private void Separate()
    {
        // 단어는 밀려나지 않고, 다른 글자만 비켜난다.
        DriftingLetter[] letters = jamo.Concat(aliens).OrderBy(each => each.IsHeld).ToArray();
        int free = letters.Count(each => !each.IsHeld);
        for (int i = 0; i < free; i++)
        {
            for (int j = i + 1; j < letters.Length; j++)
            {
                Vector2 way = Between(letters[i], letters[j]);
                float overlap = spacing + MarginOf(letters[j], j >= free) + MarginOf(letters[i], false) - way.magnitude;
                if (overlap > 0f)
                {
                    Vector2 push = way.normalized * (overlap * 0.5f * PushSpeed * Time.deltaTime);
                    letters[i].Nudge(-push);
                    if (j < free)
                    {
                        letters[j].Nudge(push);
                    }
                }
            }
        }
    }

    private static float MarginOf(DriftingLetter letter, bool isHeld)
    {
        return isHeld ? WordMargin : letter.HalfLength > 0f ? SumMargin : 0f;
    }

    // a에서 b까지의 거리와 방향. 식은 가로로 긴 덩어리이므로 양 끝에서부터 잰다.
    private static Vector2 Between(DriftingLetter a, DriftingLetter b)
    {
        Vector2 way = b.Position - a.Position;
        way.x = Mathf.Sign(way.x) * Mathf.Max(0f, Mathf.Abs(way.x) - a.HalfLength - b.HalfLength);
        // 완전히 겹치면 어디로든 밀려나야 한다.
        return way.sqrMagnitude > 0.01f ? way : Vector2.up * 0.1f;
    }

    // 자판의 위치로 확인하므로 한글 입력 상태에서도 그대로 눌린다.
    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        bool isWrong = false;
        // Key는 문장 부호, A~Z, 숫자의 순서로 이어져 있다. Esc나 Tab처럼 글자를 치지 않는 키는 틀린 키로 보지 않는다.
        for (Key key = Key.Backquote; key <= Key.Digit0; key++)
        {
            if (keyboard[key].wasPressedThisFrame)
            {
                isWrong |= !TryType(ToCharacter(key));
            }
        }
        for (Key key = Key.Numpad0; key <= Key.Numpad9; key++)
        {
            if (keyboard[key].wasPressedThisFrame)
            {
                isWrong |= !TryType(ToCharacter(key));
            }
        }
        if (isWrong)
        {
            Slip(missSound);
        }
    }

    // 알파벳이나 숫자가 아니면 아무 글자와도 맞지 않는 값을 준다.
    private static char ToCharacter(Key key)
    {
        return key switch
        {
            >= Key.A and <= Key.Z => (char)('A' + (key - Key.A)),
            >= Key.Digit1 and <= Key.Digit9 => (char)('1' + (key - Key.Digit1)),
            >= Key.Numpad0 and <= Key.Numpad9 => (char)('0' + (key - Key.Numpad0)),
            Key.Digit0 => '0',
            _ => default,
        };
    }

    // 틀린 글자를 쳤으면 false. 안개에 가려 아직 알아볼 수 없는 글자를 친 것은 없던 일로 한다.
    private bool TryType(char character)
    {
        // 단어는 앞 글자부터 쳐야 하므로 첫 글자만 칠 수 있다.
        DriftingLetter[] choices = aliens.Where(each => !each.IsHeld || words.Any(word => word.letters[0] == each)).ToArray();
        // 같은 글자가 여러 개면 안개가 걷혀 보이는 것부터 없앤다.
        DriftingLetter letter = choices.FirstOrDefault(each => each.Letter == character && IsVisible(each));
        if (letter != null)
        {
            Erase(letter);
            return true;
        }
        // 단어만 있을 때는 첫 글자가 보이기 전에 무엇을 쳐도 없던 일로 한다.
        return choices.Any(each => each.Letter == character)
            || choices.Length > 0 && choices.All(each => each.IsHeld && !IsVisible(each));
    }

    private bool IsVisible(DriftingLetter letter)
    {
        return isClear || Mask.AmountAt(letter.Position / Radius) < VisibleFog;
    }

    private void Erase(DriftingLetter letter)
    {
        aliens.Remove(letter);
        foreach (Word word in words)
        {
            word.letters.Remove(letter);
        }
        words.RemoveAll(word => word.letters.Count == 0);
        letter.Vanish();
        particles.Emit(letter.transform.position, eraseBurst);
        PlaySound(eraseSound);
        spring.Punch(0.2f);
    }

    // 자음과 모음이 자기 글자가 놓일 자리로 모여든다.
    private void Solve()
    {
        isSolved = true;
        gathered = 0f;
        if (wordSize <= 0f)
        {
            wordSize = wordText.fontSize;
        }
        RoundText.Fit(wordText, Piece, Radius * TextRadius, wordSize);
        wordText.ForceMeshUpdate();
        TMP_TextInfo info = wordText.textInfo;
        int index = 0;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo letter = info.characterInfo[i];
            if (char.IsWhiteSpace(letter.character))
            {
                continue;
            }

            // 줄이 바뀌어도 글자마다 실제로 놓인 자리로 모인다.
            Vector2 place = (letter.bottomLeft + letter.topRight) * 0.5f;
            foreach (char _ in Hangul.Split(letter.character))
            {
                jamo[index++].Gather(place, gatherDuration);
            }
        }
        jamo.Clear();
    }

    private void Assemble()
    {
        gathered = Mathf.Min(1f, gathered + Time.deltaTime / gatherDuration);
        if (gathered >= 1f && !IsFound)
        {
            Complete();
        }
    }

    private void SetFogAlpha(float alpha)
    {
        fog.color = new Color(1f, 1f, 1f, alpha);
    }

    private void Refresh()
    {
        float progress = Mathf.Clamp01(Mask.Cleared / RequiredClear);
        float idle = IdleGlow * (1f + 0.5f * Mathf.Sin(Time.time * 2f));
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, Mathf.Max(progress, idle));
        // 자모가 거의 다 모였을 때 단어가 또렷해진다.
        wordText.alpha = Mathf.InverseLerp(0.6f, 1f, gathered);
    }
}
