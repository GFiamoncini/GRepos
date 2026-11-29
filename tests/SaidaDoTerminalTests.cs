using System.Linq;
using System.Text;
using Avalonia.Headless.XUnit;
using AvaloniaTerminal;
using Xunit;

namespace GRepos.Tests;

/// <summary>O caminho da saída do processo até a tela do terminal embutido.</summary>
public class SaidaDoTerminalTests
{
    /// <summary>
    /// A leitura para onde o pseudoconsole quiser, e cada pedaço vai sozinho para o terminal:
    /// em qualquer corte, o caractere pela metade espera o resto, e nada vira "�".
    /// </summary>
    [Fact]
    public void CaractereCortadoEntreDuasLeiturasChegaInteiro()
    {
        const string texto = "ação ● ⎿ fim 😀";
        var bytes = Encoding.UTF8.GetBytes(texto);
        var inteiro = new Terminal(new TerminalOptions { Cols = 40, Rows = 5 });
        inteiro.Feed(bytes);
        var esperado = inteiro.Buffer.Lines[0]!.TranslateToString(true);
        Assert.DoesNotContain('�', esperado);

        for (var corte = 1; corte < bytes.Length; corte++)
        {
            var terminal = new Terminal(new TerminalOptions { Cols = 40, Rows = 5 });
            terminal.Feed(bytes[..corte]);
            terminal.Feed(bytes[corte..]);

            Assert.Equal(esperado, terminal.Buffer.Lines[0]!.TranslateToString(true));
        }

        // um byte por leitura, e o comprimento menor que o vetor, como o buffer da leitura
        var aosPoucos = new Terminal(new TerminalOptions { Cols = 40, Rows = 5 });
        var buffer = new byte[16];
        foreach (var b in bytes)
        {
            buffer[0] = b;
            aosPoucos.Feed(buffer, 1);
        }

        Assert.Equal(esperado, aosPoucos.Buffer.Lines[0]!.TranslateToString(true));
    }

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
