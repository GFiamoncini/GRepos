using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaTerminal;
using CommunityToolkit.Mvvm.ComponentModel;
using GRepos.Services;

namespace GRepos.ViewModels;

/// <summary>
/// Um Git Bash embutido (no Linux, o shell do usuário), preso a um repositório. Continua vivo ao trocar de repositório
/// (como as abas de terminal do VS Code): voltar a ele devolve o mesmo shell, com o
/// histórico e o que estiver rodando.
/// </summary>
public sealed partial class TerminalSessao : ObservableObject, IDisposable
{
    private readonly Func<string?> _gitBashConfigurado;
    private IPseudoTerminal? _pty;
    private int _colunas = 100;
    private int _linhas = 24;

    // guardado na criação: a thread de leitura só publica aqui. Pedindo Dispatcher.UIThread de
    // lá, nos testes ela poderia criar o dispatcher do processo no lugar errado
    private readonly Dispatcher _ui = Dispatcher.UIThread;

    // o que a tela interpreta de uma vez: uns 30 ms. Entre uma vez e outra a janela desenha
    // e atende o teclado
    private const int SaidaPorVez = 64 * 1024;

    public string RepoId { get; }
    public string Nome { get; }
    public string Pasta { get; }
    public TerminalControlModel Modelo { get; }

    /// <summary>A sessão do repositório selecionado — a única visível no painel.</summary>
    [ObservableProperty] private bool _ativa;

    /// <summary>O shell saiu (exit, Ctrl+D): Enter abre outro na mesma pasta.</summary>
    [ObservableProperty] private bool _encerrada;

    public TerminalSessao(string repoId, string nome, string pasta, Func<string?> gitBashConfigurado)
    {
        RepoId = repoId;
        Nome = nome;
        Pasta = pasta;
        _gitBashConfigurado = gitBashConfigurado;

        // sem reflow: TUIs de tela cheia (vim, less, git log) se desmancham ao redimensionar
        Modelo = new TerminalControlModel(new TerminalOptions
        {
            Cols = _colunas,
            Rows = _linhas,
            Scrollback = 5000,
            ReflowOnResize = false,
        });

        Modelo.UserInput += bytes =>
        {
            if (!Encerrada)
                _pty?.Escrever(bytes);
            else if (Array.IndexOf(bytes, (byte)'\r') >= 0)
                Iniciar();
        };
        Modelo.SizeChanged += (colunas, linhas, _, _) =>
        {
            _colunas = colunas;
            _linhas = linhas;
            _pty?.Redimensionar(colunas, linhas);
        };
    }

    public void Iniciar()
    {
        if (!Directory.Exists(Pasta))
            throw new DirectoryNotFoundException("Pasta não encontrada: " + Pasta);

        var configurado = _gitBashConfigurado();
        var bash = GitBash.LocalizarBash(configurado) ?? throw new FileNotFoundException(
            !OperatingSystem.IsWindows()
                ? "Nenhum shell encontrado: a variável SHELL não aponta para um executável."
                : string.IsNullOrWhiteSpace(configurado)
                    ? "Git Bash não encontrado. Informe a pasta do Git em Configurações → Terminal."
                    : "bash.exe não encontrado em " + configurado.Trim() + ". Confira o caminho em Configurações → Terminal.");

        _pty?.Dispose();
        Ligar(PseudoTerminal.Iniciar(bash, GitBash.ArgumentosDoShell, Pasta, _colunas, _linhas, Ambiente()));
    }

    /// <summary>Passa a mostrar este processo. Separado do <see cref="Iniciar"/> para os testes darem um de mentira.</summary>
    internal void Ligar(IPseudoTerminal pty)
    {
        _pty = pty;
        Encerrada = false;
        var fila = new FilaDeSaida();

        pty.Encerrou += () => _ui.Post(() =>
        {
            if (_pty != pty) return; // já foi trocado por um novo
            Escoar(pty, fila, int.MaxValue); // o que ele escreveu antes de sair vem antes do aviso
            Encerrada = true;
            Modelo.Feed("\r\n\x1b[2m[processo encerrado — Enter abre outro]\x1b[0m\r\n");
        });

        Task.Run(() => LerSaida(pty, fila));
    }

    /// <summary>
    /// Junta o que o processo escreve, e a tela escoa na prioridade de fundo. Antes ia um
    /// pedaço por vez para a fila na prioridade normal, acima do desenho e do teclado: num
    /// despejo grande (o Claude retomando uma conversa) a janela parava até o fim.
    /// </summary>
    private void LerSaida(IPseudoTerminal pty, FilaDeSaida fila)
    {
        var buffer = new byte[16 * 1024];
        try
        {
            while (true)
            {
                var lidos = pty.Saida.Read(buffer, 0, buffer.Length);
                if (lidos <= 0) break;

                if (fila.Juntar(buffer, lidos))
                    _ui.Post(() => Escoar(pty, fila, SaidaPorVez), DispatcherPriority.Background);
            }
        }
        catch (IOException)
        {
            // pipe fechado: o processo saiu ou a sessão foi descartada
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void Escoar(IPseudoTerminal pty, FilaDeSaida fila, int maximo)
    {
        if (_pty != pty) return; // resto de um shell já trocado

        var (dados, falta) = fila.Tirar(maximo);
        if (falta) _ui.Post(() => Escoar(pty, fila, SaidaPorVez), DispatcherPriority.Background);
        if (dados.Length > 0) Modelo.Feed(dados, dados.Length);
    }

    internal static Dictionary<string, string?> Ambiente()
    {
        var ambiente = AmbienteComum();
        if (OperatingSystem.IsWindows())
        {
            // o /etc/profile do Git Bash vai para o HOME sem isto
            ambiente["CHERE_INVOKING"] = "1";
            ambiente["MSYSTEM"] = "MINGW64";
        }
        return ambiente;
    }

    private static Dictionary<string, string?> AmbienteComum() => new()
    {
        ["TERM"] = "xterm-256color",

        // mesmas que o GitService não herda: com elas o git do terminal não pede login
        ["GIT_TERMINAL_PROMPT"] = null,
        ["GCM_INTERACTIVE"] = null,
        ["GIT_ASKPASS"] = null,
        ["SSH_ASKPASS"] = null,
    };

    public void Dispose()
    {
        var pty = _pty;
        _pty = null;
        pty?.Dispose();
    }
}
