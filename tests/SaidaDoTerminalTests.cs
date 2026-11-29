using System.Linq;
using Avalonia.Headless.XUnit;
using AvaloniaTerminal;
using Xunit;

namespace GRepos.Tests;

/// <summary>O caminho da saída do processo até a tela do terminal embutido.</summary>
public class SaidaDoTerminalTests
{
    /// <summary>
    /// O ESC[3J apaga o histórico e deixa a tela, como no Windows Terminal. O Claude manda ao
    /// redesenhar a conversa; a 1.0.12 do XTerm.NET apagava a tela e guardava o histórico.
    /// </summary>
    [AvaloniaFact]
    public void ApagarOHistoricoDeixaATela()
    {
        var modelo = new TerminalControlModel(new TerminalOptions { Cols = 40, Rows = 5, Scrollback = 100 });
        modelo.Feed(string.Join("\r\n", Enumerable.Range(1, 20).Select(i => "linha " + i)));
        Assert.True(modelo.MaxScrollback > 0);

        modelo.Feed("\x1b[3J");

        Assert.Equal(0, modelo.MaxScrollback);
        var tela = Enumerable.Range(0, 5)
            .Select(i => modelo.Terminal.Buffer.Lines[modelo.Terminal.Buffer.YBase + i]!.TranslateToString(true));
        Assert.Equal(new[] { "linha 16", "linha 17", "linha 18", "linha 19", "linha 20" }, tela);
    }
}
