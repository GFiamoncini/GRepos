using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GRepos.Services;
using GRepos.Views;

namespace GRepos;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        // fora do Windows a moldura é do app, como no GTerm: a barra que o GNOME põe nas
        // janelas X11 não segue o tema (ver JanelaDoLinux)
        if (!OperatingSystem.IsWindows()) Styles.Add(JanelaDoLinux.Estilo());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // toda janela, diálogos inclusive: no Windows 10 a barra de título não segue o tema sozinha
        Window.WindowOpenedEvent.AddClassHandler<Window>((janela, _) => BarraDeTitulo.Acompanhar(janela));

        Tempos.Marcar("Avalonia pronto");
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        Tempos.Marcar("MainWindow construída");

        base.OnFrameworkInitializationCompleted();
    }
}
