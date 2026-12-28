using System;
using System.IO;
using UnityEditor;

/// <summary>
/// ゲームを起動するテストの保存先を一時フォルダに差し替え、手元で遊ぶセーブデータに触れないようにする。
/// 再生の開始時にC#の状態が初期化されるため、フォルダの場所はSessionStateで引き継ぐ。
/// </summary>
internal static class TestSaves
{
    private const string Key = "TestSaves.Directory";

    public static string SaveDirectory => SessionState.GetString(Key, "");

    public static void Use()
    {
        SessionState.SetString(Key, Path.Combine(Path.GetTempPath(), "y-rpg-save-test-" + Guid.NewGuid()));
        Apply();
    }

    public static void Release()
    {
        string directory = SaveDirectory;
        if (directory != "" && Directory.Exists(directory)) Directory.Delete(directory, true);
        SessionState.EraseString(Key);
        GameSaveService.Slots = null;
    }

    // 再生が始まり、シーンのAwakeが動くより前に差し替える
    [InitializeOnLoadMethod]
    private static void Apply()
    {
        string directory = SaveDirectory;
        if (directory != "") GameSaveService.Slots = new SaveSlots(directory);
    }
}
