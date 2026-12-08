using Microsoft.Extensions.DependencyInjection;

namespace UrsDBEngine.App;

public partial class App : Application
{
    private readonly IServiceProvider services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        this.services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(services.GetRequiredService<MainPage>()) { Title = "UrsDBEngine SQL Workbench" };
}
