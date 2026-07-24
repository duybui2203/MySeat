using UnityEngine;

[CreateAssetMenu(fileName = "New Requirement", menuName = "Duck/Requirement Data")]
public class DuckRequirementData : ScriptableObject
{
    [Header("Loại điều kiện")]
    public DuckRequirementType requirementType;

    [Header("Lời thoại khi chưa làm gì (Hiển thị đầu game)")]
    public string normalHintText;

    [Header("Lời thoại khi không thỏa mãn điều kiện")]
    public string wrongHintText;

    // Lấy chuỗi hiển thị bình thường. Có thay thế các từ khoá {friend}, {enemy}
    public string GetNormalHintText(DuckDragController duck)
    {
        return ProcessText(duck, normalHintText);
    }

    // Lấy chuỗi cảnh báo cho UI. Có thay thế các từ khoá {friend}, {enemy}
    public string GetWrongHintText(DuckDragController duck)
    {
        return ProcessText(duck, wrongHintText);
    }

    private string ProcessText(DuckDragController duck, string text)
    {
        if (duck.targetFriend != null && !string.IsNullOrEmpty(text))
        {
            text = text.Replace("{friend}", duck.targetFriend.GetDuckName());
        }
        if (duck.targetEnemy != null && !string.IsNullOrEmpty(text))
        {
            text = text.Replace("{enemy}", duck.targetEnemy.GetDuckName());
        }
        return text;
    }
}
