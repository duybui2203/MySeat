using UnityEngine;

[CreateAssetMenu(fileName = "NewHintProfile", menuName = "Duck Game/Hint Profile (Kịch bản thoại)")]
public class HintProfile : ScriptableObject
{
    [Header("Lời thoại bình thường (Lúc bấm vào Vịt)")]
    [TextArea(2, 4)]
    public string normalHint = "Tôi muốn ngồi chỗ...";

    [Header("Lời thoại khi ngồi SAI (Chữ gõ phím)")]
    [TextArea(2, 4)]
    public string wrongHint = "Đây không phải chỗ tôi thích!";
}
