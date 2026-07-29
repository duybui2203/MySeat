using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;
using System.Collections.Generic;

public class LocalizationTranslatorTool : EditorWindow
{
    [MenuItem("MySeat/Translate to English")]
    public static void Translate()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection("Duck_Strings");
        if (collection == null)
        {
            Debug.LogError("Không tìm thấy String Table Collection tên là 'Duck_Strings'!");
            return;
        }

        StringTable enTable = null;
        foreach (var table in collection.StringTables)
        {
            if (table.LocaleIdentifier.Code.StartsWith("en"))
            {
                enTable = table;
                break;
            }
        }
        
        if (enTable == null)
        {
            Debug.LogError("Không tìm thấy ngôn ngữ Tiếng Anh (en) trong bảng Duck_Strings!");
            return;
        }

        // Từ điển tôi đã dịch sẵn từ file Tiếng Việt của bạn
        Dictionary<string, string> translations = new Dictionary<string, string>()
        {
            {"hint_normal_AnySeat", "I can sit anywhere"},
            {"hint_normal_HatesBadSmell", "I don't like bad smells"},
            {"hint_wrong_HatesBadSmell", "It stinks!"},
            {"hint_normal_HatesDirtySeat", "I don't like dirty seats"},
            {"hint_wrong_HatesDirtySeat", "The seat is too dirty, I won't sit here!"},
            {"hint_normal_HatesLoudMusic", "I can't stand loud music"},
            {"hint_wrong_HatesLoudMusic", "Too noisy!"},
            {"hint_normal_IsolatedSeat", "I want to sit alone"},
            {"hint_wrong_IsolatedSeat", "Let me sit alone!"},
            {"hint_normal_LikesPerfume", "I want to sit near someone with perfume"},
            {"hint_wrong_LikesPerfume", "There's no perfume smell here"},
            {"hint_normal_NextToFriend", "I want to sit next to {friend}"},
            {"hint_wrong_NextToFriend", "I want to sit next to {friend}!"},
            {"hint_normal_NextToTwoFriends", "I want to sit next to 2 friends"},
            {"hint_wrong_NextToTwoFriends", "Let me sit next to my friends!"},
            {"hint_normal_NotNextToEnemy", "I don't want to be with {enemy}"},
            {"hint_wrong_NotNextToEnemy", "I told you I won't sit next to {enemy}!"},
            {"hint_normal_PlaysLoudMusic", "I'm playing loud music"},
            {"hint_normal_Row1Seat", "I want to sit in row 1"},
            {"hint_wrong_Row1Seat", "This is not row 1"},
            {"hint_normal_Row2Seat", "I want to sit in row 2"},
            {"hint_wrong_Row2Seat", "This is not row 2"},
            {"hint_normal_Row3Seat", "I want to sit in row 3"},
            {"hint_wrong_Row3Seat", "This is not row 3"},
            {"hint_normal_SmellsBad", "I smell bad"},
            {"hint_normal_WantsBrightSeat", "I want a bright seat"},
            {"hint_wrong_WantsBrightSeat", "It's too dark, I want a seat with a light!"},
            {"hint_normal_WantsDarkSeat", "I want a dark seat"},
            {"hint_wrong_WantsDarkSeat", "Too bright, I want a dark seat!"},
            {"hint_normal_WearsPerfume", "I like wearing a lot of perfume"},
            {"hint_normal_WindowSeat", "I want to sit by the window"},
            {"hint_wrong_WindowSeat", "This is not by the window"}
        };

        int count = 0;
        foreach (var kvp in translations)
        {
            enTable.AddEntry(kvp.Key, kvp.Value);
            count++;
        }

        EditorUtility.SetDirty(enTable);
        AssetDatabase.SaveAssets();

        Debug.Log($"<color=cyan><b>Đã tự động dịch {count} dòng sang Tiếng Anh thành công!</b></color>");
    }
}
