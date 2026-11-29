using System;

namespace GRepos.Services;

/// <summary>
/// A saída lida do processo, à espera da tela: a leitura junta e a tela tira, de threads
/// diferentes, com uma tirada só agendada por vez. Como no GTerm, de onde veio; lá a fila
/// também evita cortar um caractere UTF-8, aqui quem guarda o pedaço é o próprio terminal.
/// </summary>
internal sealed class FilaDeSaida
{
    private readonly object _trava = new();
    private byte[] _dados = new byte[16 * 1024];
    private int _tamanho;
    private bool _agendada;

    /// <returns>Se quem chamou deve agendar a tirada: não havia uma agendada.</returns>
    public bool Juntar(byte[] origem, int quantos)
    {
        lock (_trava)
        {
            if (_tamanho + quantos > _dados.Length)
                Array.Resize(ref _dados, Math.Max(_dados.Length * 2, _tamanho + quantos));
            Buffer.BlockCopy(origem, 0, _dados, _tamanho, quantos);
            _tamanho += quantos;
            if (_agendada) return false;
            _agendada = true;
            return true;
        }
    }

    /// <summary>
    /// Até <paramref name="maximo"/> bytes do começo. <c>Falta</c> diz que sobrou o que
    /// tirar, e quem tirou agenda a próxima.
    /// </summary>
    public (byte[] Dados, bool Falta) Tirar(int maximo)
    {
        lock (_trava)
        {
            var n = Math.Min(_tamanho, maximo);
            var dados = _dados.AsSpan(0, n).ToArray();
            Buffer.BlockCopy(_dados, n, _dados, 0, _tamanho - n);
            _tamanho -= n;
            _agendada = _tamanho > 0;
            return (dados, _agendada);
        }
    }
}
