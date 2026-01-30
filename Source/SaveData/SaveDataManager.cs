using RPG.Core.IO;

namespace RPG.SaveData;

internal static class SaveDataManager
{
    private static string DIR_ROOT => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Application.Company, Application.Name);
    private static string DIR_SAVE_DATA => Path.Combine(DIR_ROOT, "SaveData");
    private static string PATH_SETTINGS => Path.Combine(DIR_ROOT, "Settings.txt");

    static SaveDataManager()
    {
        if (!Directory.Exists(DIR_ROOT))
        {
            Directory.CreateDirectory(DIR_ROOT);
        }
    }

    public static void LoadSettings()
    {
        if (!File.Exists(PATH_SETTINGS))
        {
            return;
        }

        var data = new SingleFieldData(PATH_SETTINGS);

        GameSettings.Volume = int.Parse(data[nameof(GameSettings.Volume)]);
    }

    public static void SaveSettings()
    {
        var data = new SingleFieldData();

        data[nameof(GameSettings.Volume)] = GameSettings.Volume.ToString();

        data.Save(PATH_SETTINGS);
    }
}
