using System;
using UnityEngine;

/// <summary>
/// 검사 도구 종류. 도구를 추가할 때는 맨 아래에 다음 번호(1 &lt;&lt; 4, 1 &lt;&lt; 5 ...)로 한 줄을 넣는다.
/// 이미 쓰고 있는 번호를 바꾸면 프리팹에 저장된 값이 달라지므로 바꾸지 않는다.
/// </summary>
[Flags]
public enum InspectionTool
{
    [InspectorName("온도계")] Thermometer = 1 << 0,
    [InspectorName("금속 탐지기")] MetalDetector = 1 << 1,
    [InspectorName("자외선 램프")] UVLamp = 1 << 2,
    /// <summary>소지품의 설명을 볼 때만 쓰는 도구. 대상에게는 쓸 수 없다.</summary>
    [InspectorName("돋보기 (소지품 전용)")] Magnifier = 1 << 3,
}
