using Avalonia;
using Avalonia.Themes.Simple;
using Avalonia.Controls.ApplicationLifetimes;
using ClassAideApp.Repository;
using ClassAideApp.ViewModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassAideApp;
class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
    }

    public override async void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, "classaide.db");
            string connString = $"Data Source={dbPath};Foreign Keys=True";

            var repo = new CourseRepository(connString);
            var vm = new CourseViewModel(repo);
         
            desktop.MainWindow = new MainWindow(vm);
        }
        base.OnFrameworkInitializationCompleted();   
    }
}