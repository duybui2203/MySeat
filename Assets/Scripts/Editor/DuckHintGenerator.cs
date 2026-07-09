using UnityEngine;
using UnityEditor;

public class DuckHintGenerator
{
    // Tạo thêm một menu trên cùng của Unity để bạn bấm click tạo nhanh
    [MenuItem("MySeat/Tạo Các Lời Thoại Mặc Định")]
    public static void GenerateDefaultHints()
    {
        // Tạo 3 kịch bản mặc định giống như code cũ của bạn
        CreateHint("Hint_NgoiMotMinh", "Tôi muốn ngồi 1 mình", "Tôi muốn ngồi 1 mình");
        CreateHint("Hint_CuaSo", "Tôi muốn ngồi cạnh cửa sổ", "có phải cạnh cửa sổ đâu");
        CreateHint("Hint_CanhBan", "Tôi muốn ngồi cạnh {friend}", "{friend}, bạn đâu rồi ?");
        
        // Lưu lại
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Đã tạo thành công 3 kịch bản thoại mặc định trong thư mục Data!");
    }

    private static void CreateHint(string fileName, string normal, string wrong)
    {
        string path = $"Assets/Scripts/Data/{fileName}.asset";
        
        // Tránh tạo đè nếu đã có
        if (AssetDatabase.LoadAssetAtPath<HintProfile>(path) == null)
        {
            HintProfile profile = ScriptableObject.CreateInstance<HintProfile>();
            profile.normalHint = normal;
            profile.wrongHint = wrong;
            AssetDatabase.CreateAsset(profile, path);
        }
    }
}
