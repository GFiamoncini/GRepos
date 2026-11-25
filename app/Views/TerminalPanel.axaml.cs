using System.Linq;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using AvaloniaTerminal;

namespace GRepos.Views;

public partial class TerminalPanel : UserControl
{
    // Depois das do Windows, as Nerd Fonts com o nome com que se instalam no Linux (os ícones
    // do prompt do starship vivem nelas) e, por último, a monoespaçada do sistema: sem
    // nenhuma da lista o Avalonia caía na Inter, e o cursor se afastava do texto a cada
    // letra (ver o CalculateTextSize do TerminalControl)
    public const string Fonte = "Cascadia Mono,Consolas," +
        "CaskaydiaCove Nerd Font Mono,JetBrainsMono Nerd Font Mono,FiraCode Nerd Font Mono,monospace";

    public TerminalPanel() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Leva o teclado ao terminal visível: abrir o painel é para digitar.</summary>
    public void Focar() =>
        this.GetVisualDescendants().OfType<TerminalControl>().FirstOrDefault(t => t.IsVisible)?.Focus();
}
