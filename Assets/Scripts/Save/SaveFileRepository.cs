using System;
using System.IO;
using UnityEngine;

/// <summary>
/// セーブデータを1つのJSONファイルに読み書きする。
/// </summary>
public sealed class SaveFileRepository
{
    private readonly string path;

    public SaveFileRepository(string path)
    {
        this.path = path;
    }

    public static string DefaultPath => Path.Combine(Application.persistentDataPath, "save.json");

    public bool Exists => File.Exists(path);

    /// <summary>
    /// 失敗したときは例外を投げる。その場合も、以前のセーブデータは残る。
    /// </summary>
    public void Save(GameSaveData data)
    {
        string problem = data.FindProblem();
        if (problem != null) throw new InvalidOperationException(problem);

        Directory.CreateDirectory(Path.GetDirectoryName(path));

        // 書き込みの途中で止まっても元のファイルを壊さないよう、別名で書いてから置き換える
        string temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
        if (File.Exists(path)) File.Replace(temporaryPath, path, null);
        else File.Move(temporaryPath, path);
    }

    /// <summary>
    /// 読み込めなければfalseを返し、problemに理由を入れる。
    /// </summary>
    public bool TryLoad(out GameSaveData data, out string problem)
    {
        data = null;
        if (!Exists)
        {
            problem = "セーブデータがありません";
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
        }
        catch (Exception exception) when (exception is ArgumentException || exception is IOException
            || exception is UnauthorizedAccessException)
        {
            problem = "セーブデータを読み込めません: " + exception.Message;
            return false;
        }

        problem = data == null ? "セーブデータが空です" : data.FindProblem();
        if (problem == null) return true;

        data = null;
        return false;
    }
}
