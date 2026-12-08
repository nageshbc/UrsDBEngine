using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using UrsDBEngine.Engine;
using UrsDBEngine.Mcp;

namespace UrsDBEngine.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton(_ =>
            new SqlEngine(Path.Combine(FileSystem.AppDataDirectory, "data")));
        builder.Services.AddSingleton<HttpMcpServer>();
        builder.Services.AddSingleton<MainPage>();

#if WINDOWS
        builder.ConfigureLifecycleEvents(events =>
        {
            events.AddWindows(windows => windows.OnWindowCreated(window =>
            {
                window.AppWindow.SetPresenter(Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped);
                if (window.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
                {
                    presenter.Maximize();
                }
            }));
        });
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
