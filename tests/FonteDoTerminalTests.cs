using System.Globalization;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using AvaloniaTerminal;
using GRepos.Views;
using Xunit;

namespace GRepos.Tests;

/// <summary>
/// O terminal desenha cada trecho de texto corrido, com a largura de cada letra, e põe o
/// cursor em coluna × largura da célula. As duas contas só batem com fonte monoespaçada: com
/// proporcional, o cursor se afastava do texto a cada letra digitada. Foi o que aconteceu no
/// Linux, onde nem a Cascadia Mono nem a Consolas existem e o Avalonia caía numa proporcional.
/// </summary>
public class FonteDoTerminalTests
{
    private static double Largura(Typeface fonte, double tamanho, string texto) =>
        new FormattedText(texto, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, fonte, tamanho, Brushes.White)
            .WidthIncludingTrailingWhitespace;

    // Vale o que o TerminalControl usa, não a lista de fontes do painel: numa máquina sem
    // nenhuma delas (a esteira, por exemplo) o Avalonia resolve a lista numa proporcional,
    // e é o TerminalControl que troca pela monoespaçada do sistema.
    [AvaloniaFact]
    public void FonteProporcionalOuAusenteCaiNumaMonoespacada()
    {
        foreach (var pedida in new[] { "Fonte Que Nao Existe", "Cascadia Mono, Consolas", TerminalPanel.Fonte })
        {
            var terminal = new TerminalControl { FontFamily = pedida, FontSize = 13 };
            var celula = terminal.CellSizeForTests.Width;

            // o trecho de dez letras tem de ocupar dez células, seja qual for a letra
            foreach (var texto in new[] { "iiiiiiiiii", "MMMMMMMMMM", "não, ação!" })
                Assert.Equal(10 * celula, Largura(terminal.TypefaceForTests, 13, texto), 2);
        }
    }
}
