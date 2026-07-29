using UnityEngine;

[CreateAssetMenu(fileName = "New Requirement", menuName = "Duck/Requirement Data")]
public class DuckRequirementData : ScriptableObject
{
    [Header("Loại điều kiện")]
    public DuckRequirementType requirementType;

    [HideInInspector] public string normalHintText; // Tạm ẩn, giữ lại để Tool cào dữ liệu
    [HideInInspector] public string wrongHintText;  // Tạm ẩn, giữ lại để Tool cào dữ liệu

    [Header("Lời thoại khi chưa làm gì (Localization)")]
    public UnityEngine.Localization.LocalizedString normalHint;

    [Header("Lời thoại khi sai điều kiện (Localization)")]
    public UnityEngine.Localization.LocalizedString wrongHint;

    // Lấy chuỗi hiển thị bình thường. Có thay thế các từ khoá {friend}, {enemy}
    public string GetNormalHintText(DuckDragController duck)
    {
        string text = normalHintText; // Mặc định dùng text cứng cũ
        try 
        {
            if (normalHint != null && !normalHint.IsEmpty)
            {
                // Nếu chưa load xong thì bắt ép load xong
                if (!UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.IsDone)
                {
                    UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.WaitForCompletion();
                }
                
                // Nếu hệ thống bị lỗi chưa chọn ngôn ngữ, tự động gán ngôn ngữ đầu tiên
                if (UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale == null)
                {
                    if (UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales.Count > 0)
                        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales[0];
                }

                if (UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale != null)
                {
                    text = normalHint.GetLocalizedString();
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Localization chưa sẵn sàng, dùng text cũ: " + e.Message);
        }
        
        return ProcessText(duck, text);
    }

    // Lấy chuỗi cảnh báo cho UI. Có thay thế các từ khoá {friend}, {enemy}
    public string GetWrongHintText(DuckDragController duck)
    {
        string text = wrongHintText;
        try 
        {
            if (wrongHint != null && !wrongHint.IsEmpty)
            {
                if (!UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.IsDone)
                {
                    UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.WaitForCompletion();
                }
                
                if (UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale == null)
                {
                    if (UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales.Count > 0)
                        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales[0];
                }

                if (UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale != null)
                {
                    text = wrongHint.GetLocalizedString();
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Localization chưa sẵn sàng, dùng text cũ: " + e.Message);
        }
        
        return ProcessText(duck, text);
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
