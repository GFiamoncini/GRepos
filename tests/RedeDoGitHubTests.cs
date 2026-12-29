using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GRepos.Services;
using GRepos.ViewModels;
using Xunit;

namespace GRepos.Tests;

/// <summary>
/// O que o app faz com as respostas do GitHub, sem rede e sem o chaveiro da máquina: a API é o
/// <see cref="GitHubService.RedeDeTeste"/>, e a credencial, um script num gitconfig só do teste.
/// </summary>
[Collection(WorkspaceGlobal.Nome)]
public sealed class RedeDoGitHubTests : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "grepos-rede-" + Path.GetRandomFileName());
    private readonly string? _configAntes = Environment.GetEnvironmentVariable("GIT_CONFIG_GLOBAL");
    private readonly string? _sistemaAntes = Environment.GetEnvironmentVariable("GIT_CONFIG_NOSYSTEM");
    private readonly string _conta = "teste-" + Guid.NewGuid().ToString("n")[..8];

    /// <summary>"MÉTODO caminho" de cada chamada, com o corpo.</summary>
    private readonly List<(string Chamada, string Corpo)> _pedidos = new();

    public RedeDoGitHubTests()
    {
        Directory.CreateDirectory(_pasta);

        // "devagar" segura a leitura já feita, como o credential manager que demora a responder
        File.WriteAllText(Arquivo("helper.sh"), """
            cd "$(dirname "$0")"
            case "$1" in
              get)
                lido=$(cat guardado 2>/dev/null)
                if [ -e devagar ]; then rm devagar; touch comecou; sleep 1; fi
                if [ -n "$lido" ]; then echo "$lido"; else echo quit=1; fi ;;
              store) cat > guardado ;;
              erase) rm -f guardado ;;
            esac
            """.Replace("\r\n", "\n"));
        File.WriteAllText(Arquivo("gitconfig"),
            $"[credential]\n\thelper = \"!sh '{Arquivo("helper.sh").Replace('\\', '/')}'\"\n");

        Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", Arquivo("gitconfig"));
        Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", "1");
    }

    public void Dispose()
    {
        GitHubService.RedeDeTeste = null;
        Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", _configAntes);
        Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", _sistemaAntes);
        try { Directory.Delete(_pasta, true); } catch (Exception) { /* temporária */ }
    }

    private string Arquivo(string nome) => Path.Combine(_pasta, nome);

    private void Guardar(string token) => File.WriteAllText(Arquivo("guardado"),
        $"protocol=https\nhost=github.com\nusername={_conta}\npassword={token}\n");

    private void Responder(Func<string, (int Codigo, string Json)> resposta) =>
        GitHubService.RedeDeTeste = req =>
        {
            var chamada = $"{req.Method} {req.RequestUri!.PathAndQuery}";
            var corpo = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult() ?? "";
            lock (_pedidos) _pedidos.Add((chamada, corpo));
            var (codigo, json) = resposta(chamada);
            return new HttpResponseMessage((HttpStatusCode)codigo) { Content = new StringContent(json) };
        };

    // ------------------------------------------------------------ credencial

    [Fact]
    public async Task Token_salvo_durante_uma_busca_antiga_nao_e_dado_como_perdido()
    {
        Assert.Contains("helper.sh", await GitHubService.HelperAsync()); // nunca o chaveiro de verdade

        File.WriteAllText(Arquivo("devagar"), "");
        var antiga = GitHubService.TokenDoUsuarioAsync(_conta);
        await Espera.Ate(() => File.Exists(Arquivo("comecou")));
        await GitHubService.SalvarCredencialAsync(_conta, "novo");

        Assert.True(string.IsNullOrEmpty(await antiga)); // começou antes de o token existir
        Assert.Equal("novo", await GitHubService.TokenDoUsuarioAsync(_conta));
    }

    [Fact]
    public async Task Token_removido_durante_uma_busca_antiga_nao_volta()
    {
        Assert.Contains("helper.sh", await GitHubService.HelperAsync());

        Guardar("velho");
        File.WriteAllText(Arquivo("devagar"), "");
        var antiga = GitHubService.TokenDoUsuarioAsync(_conta);
        await Espera.Ate(() => File.Exists(Arquivo("comecou")));
        await GitHubService.RemoverCredencialAsync(_conta);

        Assert.Equal("velho", await antiga);
        Assert.True(string.IsNullOrEmpty(await GitHubService.TokenDoUsuarioAsync(_conta)));
    }

    // ------------------------------------------------------------ variáveis

    [Theory]
    [InlineData(0, 1)]
    [InlineData(30, 2)] // página cheia: só a seguinte, vazia, diz que acabou
    [InlineData(65, 3)]
    public async Task Variaveis_vem_de_todas_as_paginas(int total, int paginas)
    {
        Guardar("t");
        Responder(chamada =>
        {
            var pagina = int.Parse(chamada[(chamada.LastIndexOf('=') + 1)..]);
            var itens = Enumerable.Range(0, total).Skip((pagina - 1) * 30).Take(30)
                .Select(i => $$"""{"name":"V{{i:000}}","value":"{{i}}"}""");
            return (200, $$"""{"total_count":{{total}},"variables":[{{string.Join(",", itens)}}]}""");
        });

        var variaveis = await GitHubService.VariaveisAsync("a/b", _conta);

        Assert.Equal(Enumerable.Range(0, total).Select(i => $"V{i:000}"), variaveis.Select(v => v.Nome));
        Assert.Equal(paginas, _pedidos.Count);
    }

    // -------------------------------------------------------- pull requests

    /// <summary>
    /// Fork apagado vem sem o repositório de origem, e a branch dele costuma se chamar main: a
    /// daqui, de mesmo nome, vinha no lugar do PR.
    /// </summary>
    [Fact]
    public async Task PR_de_fork_apagado_nao_traz_a_branch_daqui_de_mesmo_nome()
    {
        var remoto = Arquivo("remoto");
        var local = Arquivo("local");
        Directory.CreateDirectory(remoto);
        async Task Git(string dir, params string[] args) => await GitService.RunAsync(dir, args);
        async Task Commit(string texto) =>
            await Git(remoto, "-c", "user.name=T", "-c", "user.email=t@t", "commit", "-q", "--allow-empty", "-m", texto);

        await Git(remoto, "init", "-q", "-b", "main");
        await Commit("daqui");
        await Git(remoto, "checkout", "-q", "--detach");
        await Commit("do fork");
        await Git(remoto, "update-ref", "refs/pull/7/head", "HEAD");
        await Git(remoto, "checkout", "-q", "main");
        await Git(_pasta, "clone", "-q", remoto, local);

        Responder(_ => (404, "{}"));
        var vm = new PullRequestsViewModel(new ContextoPr("a/b", "main", _conta, "b") { RepoPath = local });
        vm.Aplicar(new[] { GitHubService.LerPullRequest("""{"number":7,"state":"open","head":{"ref":"main","repo":null}}""")! });
        await Espera.Ate(() => vm.Selecionada is not null && !vm.CarregandoDetalhe);

        await vm.TrazerCommand.ExecuteAsync(null);

        Assert.Contains("pr/7", vm.Info);
        Assert.Equal("do fork", await GitService.UltimaMensagemAsync(local));
    }

    // ------------------------------------------------------------ releases

    private ReleasesViewModel NovaRelease()
    {
        Guardar("t");
        var vm = new ReleasesViewModel("a/b", _conta, branch: "main");
        vm.NovaReleaseCommand.Execute(null);
        vm.FormTag = "1.0";
        foreach (var nome in new[] { "um.zip", "dois.zip" }) File.WriteAllText(Arquivo(nome), nome);
        vm.AcrescentarArquivos(new[] { Arquivo("um.zip"), Arquivo("dois.zip") });
        return vm;
    }

    private const string Rascunho = """{"id":77,"tag_name":"1.0","draft":true,"assets":[]}""";

    [Fact]
    public async Task Envio_que_falha_continua_na_mesma_release_e_manda_so_o_que_faltou()
    {
        var vm = NovaRelease();
        var cair = true;
        Responder(chamada =>
            chamada.Contains("dois.zip") && cair ? (502, "{}")
            : chamada.StartsWith("GET") ? (200, $"[{Rascunho}]")
            : (200, Rascunho));

        await vm.SalvarFormCommand.ExecuteAsync(null);

        Assert.True(vm.TemErro);
        Assert.True(vm.Editando);
        Assert.Equal(new[] { "dois.zip" }, vm.FormArquivos.Select(a => a.Nome));
        Assert.Equal(77, vm.Lista.Single().Release.Id); // o rascunho que ficou aparece na lista

        cair = false;
        _pedidos.Clear();
        vm.FormAlvo = "develop"; // mudar o ponto de partida entre as tentativas também vale
        await vm.SalvarFormCommand.ExecuteAsync(null);

        Assert.False(vm.TemErro, vm.Erro);
        Assert.False(vm.Editando);
        Assert.Equal(new[]
        {
            "PATCH /repos/a/b/releases/77",
            "POST /repos/a/b/releases/77/assets?name=dois.zip",
            "PATCH /repos/a/b/releases/77",
            "GET /repos/a/b/releases?per_page=30",
        }, _pedidos.Select(p => p.Chamada));
        Assert.Contains("\"draft\":true", _pedidos[0].Corpo); // só publica depois de o arquivo subir
        Assert.Contains("\"target_commitish\":\"develop\"", _pedidos[0].Corpo);
        Assert.Contains("\"draft\":false", _pedidos[2].Corpo);
    }

    [Fact]
    public async Task Publicar_que_falha_com_tudo_enviado_so_publica_na_nova_tentativa()
    {
        var vm = NovaRelease();
        var cair = true;
        Responder(chamada =>
            chamada.StartsWith("PATCH") && cair ? (502, "{}")
            : chamada.StartsWith("GET") ? (200, $"[{Rascunho}]")
            : (200, Rascunho));

        await vm.SalvarFormCommand.ExecuteAsync(null);
        Assert.True(vm.Editando);
        Assert.False(vm.TemFormArquivos);

        cair = false;
        _pedidos.Clear();
        await vm.SalvarFormCommand.ExecuteAsync(null);

        Assert.False(vm.Editando);
        Assert.Equal("PATCH /repos/a/b/releases/77", _pedidos[0].Chamada);
        Assert.Contains("\"draft\":false", _pedidos[0].Corpo);
        Assert.DoesNotContain(_pedidos, p => p.Chamada.StartsWith("POST"));
    }

    [Fact]
    public async Task Formulario_novo_depois_de_uma_falha_cria_outra_release()
    {
        var vm = NovaRelease();
        Responder(chamada => chamada.Contains("assets") ? (502, "{}")
            : chamada.StartsWith("GET") ? (200, $"[{Rascunho}]") : (200, Rascunho));
        await vm.SalvarFormCommand.ExecuteAsync(null);
        vm.CancelarFormCommand.Execute(null);

        _pedidos.Clear();
        vm.NovaReleaseCommand.Execute(null);
        vm.FormTag = "2.0";
        await vm.SalvarFormCommand.ExecuteAsync(null);

        Assert.Equal("POST /repos/a/b/releases", _pedidos[0].Chamada);
    }
}
