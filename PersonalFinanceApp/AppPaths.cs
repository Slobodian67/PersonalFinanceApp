namespace PersonalFinanceApp;

/// <summary>
/// Шляхи до каталогу даних проєкту.
/// </summary>
public static class AppPaths
{
    public static string ProjectRoot
    {
        get
        {
            var dir = AppContext.BaseDirectory;
            for (var i = 0; i < 5; i++)
                dir = Path.GetFullPath(Path.Combine(dir, ".."));
            return dir;
        }
    }

    public static string DataDirectory
    {
        get
        {
            var path = Path.Combine(ProjectRoot, "data");
            Directory.CreateDirectory(path);
            return path;
        }
    }

    public static string DatabaseFile => Path.Combine(DataDirectory, "finance.db");
}
