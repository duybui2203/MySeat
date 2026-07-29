using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;
using System.Collections.Generic;

public class LocalizationMigrationTool : EditorWindow
{
    [MenuItem("MySeat/Migrate Duck Texts to Localization")]
    public static void Migrate()
    {
        // 1. Tìm bảng Duck_Strings
        var collection = LocalizationEditorSettings.GetStringTableCollection("Duck_Strings");
        if (collection == null)
        {
            Debug.LogError("Không tìm thấy String Table Collection tên là 'Duck_Strings'! Hãy tạo nó trước.");
            return;
        }

        // 2. Lấy bảng Tiếng Việt (vì text cũ của bạn đang là Tiếng Việt)
        StringTable viTable = null;
        foreach (var table in collection.StringTables)
        {
            if (table.LocaleIdentifier.Code.StartsWith("vi"))
            {
                viTable = table; // Đã sửa lỗi ở đây (bỏ .asset)
                break;
            }
        }

        if (viTable == null)
        {
            Debug.LogError("Không tìm thấy ngôn ngữ Tiếng Việt (vi) trong bảng Duck_Strings!");
            return;
        }

        // 3. Quét toàn bộ file DuckRequirementData
        string[] guids = AssetDatabase.FindAssets("t:DuckRequirementData");
        int count = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            DuckRequirementData data = AssetDatabase.LoadAssetAtPath<DuckRequirementData>(path);
            
            if (data != null)
            {
                string reqName = data.requirementType.ToString();
                bool isDirty = false;
                
                // --- Migrate Normal Hint ---
                string normalKey = "hint_normal_" + reqName;
                if (!string.IsNullOrEmpty(data.normalHintText))
                {
                    // Thêm Key vào Shared Data
                    collection.SharedData.AddKey(normalKey);
                    // Thêm Text tiếng Việt vào Table
                    viTable.AddEntry(normalKey, data.normalHintText);
                    
                    // Gán link từ bảng về file Vịt
                    data.normalHint = new LocalizedString { 
                        TableReference = collection.SharedData.TableCollectionName, 
                        TableEntryReference = normalKey 
                    };
                    isDirty = true;
                }

                // --- Migrate Wrong Hint ---
                string wrongKey = "hint_wrong_" + reqName;
                if (!string.IsNullOrEmpty(data.wrongHintText))
                {
                    // Thêm Key vào Shared Data
                    collection.SharedData.AddKey(wrongKey);
                    // Thêm Text tiếng Việt vào Table
                    viTable.AddEntry(wrongKey, data.wrongHintText);
                    
                    // Gán link từ bảng về file Vịt
                    data.wrongHint = new LocalizedString { 
                        TableReference = collection.SharedData.TableCollectionName, 
                        TableEntryReference = wrongKey 
                    };
                    isDirty = true;
                }
                
                if (isDirty)
                {
                    EditorUtility.SetDirty(data);
                    count++;
                }
            }
        }
        
        // 4. Lưu toàn bộ thay đổi
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(viTable);
        AssetDatabase.SaveAssets();
        
        Debug.Log($"<color=green><b>Đã chuyển đổi thành công {count} file DuckRequirementData sang Localization!</b></color>");
    }
}
