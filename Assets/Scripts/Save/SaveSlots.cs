using System.IO;
using UnityEngine;

/// <summary>
/// セーブデータの保存先の組。手動セーブとオートセーブは、互いに上書きしない。
/// </summary>
public sealed class SaveSlots
{
    public SaveSlots(string directory)
    {
        Manual = new SaveFileRepository(Path.Combine(directory, "save.json"));
        Auto = new SaveFileRepository(Path.Combine(directory, "autosave.json"));
    }

    public static SaveSlots Default => new SaveSlots(Application.persistentDataPath);

    public SaveFileRepository Manual { get; }
    public SaveFileRepository Auto { get; }

    public bool AnyExists => Manual.Exists || Auto.Exists;

    /// <summary>
    /// 読み込めるもののうち、後に保存した方を返す。どちらも読み込めなければ、problemに理由を入れる。
    /// </summary>
    public bool TryLoadLatest(out GameSaveData data, out string problem)
    {
        bool hasManual = Manual.TryLoad(out GameSaveData manual, out string manualProblem);
        bool hasAuto = Auto.TryLoad(out GameSaveData auto, out string autoProblem);

        if (hasAuto && (!hasManual || auto.IsSavedAfter(manual))) data = auto;
        else data = manual;

        if (data != null) problem = null;
        else problem = Manual.Exists ? manualProblem : autoProblem;
        return data != null;
    }
}
