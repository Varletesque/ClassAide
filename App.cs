using Avalonia;
using Avalonia.Themes.Simple;
using Avalonia.Controls.ApplicationLifetimes;
using ClassAideApp.Repository;
using ClassAideApp.ViewModel;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Data.Sqlite;
using ClassAideApp.Data;

namespace ClassAideApp;
class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, "classaide.db");
            string connString = $"Data Source={dbPath};Foreign Keys=True";

            var repo = new CourseRepository(connString);
            var vm = new CourseViewModel(repo);
            desktop.MainWindow = new MainWindow(vm);

            _ = IntializeDatabaseAsync(connString, vm);
        }
        base.OnFrameworkInitializationCompleted();   
    }

    private static async Task IntializeDatabaseAsync(string conn, CourseViewModel vm)
    {
        try
        {
            await Task.Run(() => DatabaseInitializer.InitializeAsync(conn, "classaide_schema.sql"));
            await vm.LoadCoursesAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            vm.StatusMessage = "Failed to Initialize database";
        }
    }
}