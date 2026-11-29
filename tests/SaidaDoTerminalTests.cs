using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using AvaloniaTerminal;
using GRepos.Services;
using GRepos.ViewModels;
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

    /// <summary>
    /// A saída espera atrás do teclado e do desenho, sem perder nada, e o aviso de processo
    /// encerrado vem depois de tudo o que ele escreveu.
    /// </summary>
    [AvaloniaFact]
    public void DespejoGrandeNaoPassaNaFrenteDoTecladoEChegaInteiroAntesDoAviso()
    {
        // umas três vezes o que a tela interpreta de uma vez
        var texto = string.Concat(Enumerable.Range(1, 3000).Select(i => $"linha {i:0000} com acentuação ● e algum recheio\r\n"));
        var saida = new SaidaFalsa(Encoding.UTF8.GetBytes(texto));
        var pty = new PtyFalso(saida);
        using var sessao = new TerminalSessao("r1", "Financeiro", Directory.GetCurrentDirectory(), () => "");

        sessao.Ligar(pty);
        // sem await: esperando assim, a fila da tela não anda sozinha
        Assert.True(saida.Fim.Wait(TimeSpan.FromSeconds(5)));

        // tudo o que é da prioridade do teclado para cima roda, e a saída ainda não
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);
        Assert.Equal("", Linhas(sessao).Trim());

        pty.Encerrar();
        Dispatcher.UIThread.RunJobs();

        var linhas = Linhas(sessao).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(Enumerable.Range(1, 3000).Select(i => $"linha {i:0000} com acentuação ● e algum recheio"),
            linhas.Where(l => l.StartsWith("linha ")));
        Assert.Equal("[processo encerrado — Enter abre outro]", linhas[^1]);
        Assert.True(sessao.Encerrada);
    }

    private static string Linhas(TerminalSessao sessao)
    {
        var buffer = sessao.Modelo.Terminal.Buffer;
        return string.Join('\n', Enumerable.Range(0, buffer.YBase + sessao.Modelo.Terminal.Rows)
            .Select(i => buffer.Lines[i]!.TranslateToString(true)));
    }

    private sealed class SaidaFalsa(byte[] dados) : MemoryStream(dados)
    {
        /// <summary>A leitura chegou ao fim: tudo antes já foi entregue.</summary>
        public ManualResetEventSlim Fim { get; } = new();

        public override int Read(byte[] buffer, int offset, int count)
        {
            var lidos = base.Read(buffer, offset, count);
            if (lidos == 0) Fim.Set();
            return lidos;
        }
    }

    private sealed class PtyFalso(Stream saida) : IPseudoTerminal
    {
        public Stream Saida => saida;
        public event Action? Encerrou;
        public void Encerrar() => Encerrou?.Invoke();
        public void Escrever(byte[] dados) { }
        public void Redimensionar(int colunas, int linhas) { }
        public void Dispose() { }
    }
}
