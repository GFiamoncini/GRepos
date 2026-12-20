using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GRepos.ViewModels;
using GRepos.Views;
using Xunit;

namespace GRepos.Tests;

/// <summary>
/// A moldura do Linux (JanelaDoLinux) e os ícones fora do Windows. O estilo é ligado na própria
/// janela, e não só pelo App: assim os testes rodam nos dois sistemas.
/// </summary>
public class JanelaDoLinuxTests
{
    private static T ComMoldura<T>(T janela) where T : Window
    {
        janela.Styles.Add(JanelaDoLinux.Estilo());
        return janela;
    }

    private static string[] Ordem(BotoesDoGnome b) =>
        b.Children.Select(c => c.Classes.Single(k => !k.StartsWith(':'))).ToArray();

    private static Rect Onde(Control c, Visual janela) => new(c.TranslatePoint(default, janela)!.Value, c.Bounds.Size);

    /// <summary>
    /// O button-layout do GNOME como o gsettings devolve: antes dos dois-pontos é a esquerda; o
    /// que não é botão da janela fica de fora. Sem dois-pontos, tudo vai para a esquerda, como no GTK.
    /// </summary>
    [Fact]
    public void ButtonLayoutDoGnome()
    {
        Assert.Equal(":minimize,maximize,close", Lados("'appmenu:minimize,maximize,close'"));
        Assert.Equal(":close", Lados("'appmenu:close'"));
        Assert.Equal("close,maximize:minimize", Lados("close,maximize:icon,spacer,minimize"));
        Assert.Equal("close:", Lados("close"));
        Assert.Equal(":", Lados("''"));
        Assert.Equal(":", Lados(null));
        Assert.Equal(":minimize,maximize,close", Lados(BotoesDoGnome.LayoutPadrao));

        static string Lados(string? layout)
        {
            var (esquerda, direita) = BotoesDoGnome.Separar(layout);
            return string.Join(",", esquerda) + ":" + string.Join(",", direita);
        }
    }

    /// <summary>Como os apps GTK: diálogo modal não minimiza, e quem não redimensiona não maximiza.</summary>
    [Fact]
    public void BotoesDeCadaJanela()
    {
        string[] todos = ["minimize", "maximize", "close"];
        Assert.Equal(todos, JanelaDoLinux.Filtrar(todos, redimensiona: true, naBarraDeTarefas: true));
        Assert.Equal(["maximize", "close"], JanelaDoLinux.Filtrar(todos, redimensiona: true, naBarraDeTarefas: false));
        Assert.Equal(["close"], JanelaDoLinux.Filtrar(todos, redimensiona: false, naBarraDeTarefas: false));
        Assert.Equal(["close", "minimize"], JanelaDoLinux.Filtrar(["close", "minimize"], redimensiona: false, naBarraDeTarefas: true));
    }

    [Fact]
    public void CantosComoOsDoLibadwaita()
    {
        Assert.Equal(15, JanelaDoLinux.RaioDosCantos(WindowState.Normal, transparente: true));
        Assert.Equal(0, JanelaDoLinux.RaioDosCantos(WindowState.Maximized, transparente: true));
        Assert.Equal(0, JanelaDoLinux.RaioDosCantos(WindowState.FullScreen, transparente: true));
        Assert.Equal(0, JanelaDoLinux.RaioDosCantos(WindowState.Normal, transparente: false));
    }

    /// <summary>
    /// A janela principal: sem a moldura do sistema, a barra com o título e os três botões à direita
    /// (o layout padrão do GNOME), e o conteúdo de sempre logo abaixo dela.
    /// </summary>
    [AvaloniaFact]
    public void JanelaPrincipalComABarraDoApp()
    {
        var janela = ComMoldura(new MainWindow());
        try
        {
            janela.Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(SystemDecorations.None, janela.SystemDecorations);
            Assert.Contains(WindowTransparencyLevel.Transparent, janela.TransparencyLevelHint);
            Assert.Empty(janela.GetVisualDescendants().OfType<Avalonia.Controls.Chrome.CaptionButtons>());

            var barra = janela.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "BarraDaJanela");
            Assert.Equal(new Rect(0, 0, janela.Bounds.Width, JanelaDoLinux.AlturaDaBarra + 1), Onde(barra, janela));
            var titulo = barra.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "TituloDaJanela");
            Assert.Equal("GRepos", titulo.Text);

            var botoes = Assert.Single(barra.GetVisualDescendants().OfType<BotoesDoGnome>());
            Assert.Equal(["minimize", "maximize", "close"], Ordem(botoes));
            Assert.Equal(HorizontalAlignment.Right, botoes.HorizontalAlignment);
            Assert.Equal(janela.Bounds.Width - 5, Onde(botoes, janela).Right);

            // o conteúdo continua sendo o do XAML, e começa embaixo da barra
            var layout = janela.FindControl<Grid>("Layout")!;
            Assert.Same(layout, janela.Content);
            Assert.Equal(JanelaDoLinux.AlturaDaBarra + 1, Onde(layout, janela).Y);

            // os cantos: sem tela não há transparência, e o canto fica reto para não sair preto
            var moldura = layout.GetVisualAncestors().OfType<Border>().Last();
            Assert.True(moldura.ClipToBounds);
            Assert.Equal(new CornerRadius(JanelaDoLinux.RaioDosCantos(janela.WindowState,
                janela.ActualTransparencyLevel == WindowTransparencyLevel.Transparent)), moldura.CornerRadius);
        }
        finally
        {
            janela.Close();
        }
    }

    /// <summary>
    /// Os botões são os do GNOME do usuário: círculos de 14 nas cores do macOS, o símbolo só com o
    /// ponteiro em cima, e maximizar/restaurar pelo botão e pelo clique duplo na barra. Maximizada,
    /// as beiradas e o fio somem.
    /// </summary>
    [AvaloniaFact]
    public void BotoesEBarraMexemNaJanela()
    {
        var lerLayout = BotoesDoGnome.LerLayout;
        BotoesDoGnome.LerLayout = () => "'close,minimize:appmenu,maximize'";
        var janela = ComMoldura(new MainWindow());
        try
        {
            janela.Show();
            Dispatcher.UIThread.RunJobs();

            var lados = janela.GetVisualDescendants().OfType<BotoesDoGnome>().ToList();
            var esquerda = Assert.Single(lados, b => b.HorizontalAlignment == HorizontalAlignment.Left);
            var direita = Assert.Single(lados, b => b.HorizontalAlignment == HorizontalAlignment.Right);
            Assert.Equal(["close", "minimize"], Ordem(esquerda));
            Assert.Equal(["maximize"], Ordem(direita));
            Assert.Equal(new Rect(5, 6, 2 * 22 + 3, 22), Onde(esquerda, janela));

            var maximizar = (Button)direita.Children[0];
            var circulo = maximizar.GetVisualDescendants().OfType<Ellipse>().Single();
            var simbolo = maximizar.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
            Assert.Equal(14, circulo.Bounds.Width);
            Assert.Equal(Color.Parse(janela.IsActive ? "#28c840" : "#3a3a3a"), ((ISolidColorBrush)circulo.Fill!).Color);
            Assert.False(simbolo.IsVisible);

            var meio = Onde(maximizar, janela).Center;
            janela.MouseMove(meio);
            Dispatcher.UIThread.RunJobs();
            Assert.True(simbolo.IsVisible);

            janela.MouseDown(meio, MouseButton.Left);
            janela.MouseUp(meio, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(WindowState.Maximized, janela.WindowState);

            // maximizada não há o que redimensionar, nem fio em volta
            var beiradas = janela.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "BeiradasDaJanela");
            var contorno = janela.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "ContornoDaJanela");
            Assert.Equal(8, beiradas.Children.Count);
            Assert.False(beiradas.IsVisible);
            Assert.False(contorno.IsVisible);

            // clique duplo no meio da barra (longe dos botões) volta ao normal
            var naBarra = new Point(janela.Bounds.Width / 2, JanelaDoLinux.AlturaDaBarra / 2);
            janela.MouseMove(naBarra);
            janela.MouseDown(naBarra, MouseButton.Left);
            janela.MouseUp(naBarra, MouseButton.Left);
            janela.MouseDown(naBarra, MouseButton.Left);
            janela.MouseUp(naBarra, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(WindowState.Normal, janela.WindowState);
            Assert.True(beiradas.IsVisible);
            Assert.True(contorno.IsVisible);
        }
        finally
        {
            BotoesDoGnome.LerLayout = lerLayout;
            janela.Close();
        }
    }

    /// <summary>Diálogo modal: só o fechar, que fecha. E a paleta não tem barra nenhuma.</summary>
    [AvaloniaFact]
    public void DialogosSoFecham()
    {
        var confirmar = ComMoldura(new ConfirmWindow("Descartar", "Descartar as alterações?"));
        confirmar.Show();
        Dispatcher.UIThread.RunJobs();
        var botoes = Assert.Single(confirmar.GetVisualDescendants().OfType<BotoesDoGnome>());
        Assert.Equal(["close"], Ordem(botoes));
        var titulo = confirmar.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "TituloDaJanela");
        Assert.Equal("Descartar", titulo.Text);

        var fechar = (Button)botoes.Children[0];
        var meio = Onde(fechar, confirmar).Center;
        var fechou = false;
        confirmar.Closed += (_, _) => fechou = true;
        confirmar.MouseMove(meio);
        confirmar.MouseDown(meio, MouseButton.Left);
        confirmar.MouseUp(meio, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(fechou);

        var paleta = ComMoldura(new PaletaWindow(new PaletaViewModel(Array.Empty<GRepos.Services.ItemDaPaleta>())));
        try
        {
            paleta.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(paleta.GetVisualDescendants().OfType<BotoesDoGnome>());
            Assert.DoesNotContain(paleta.GetVisualDescendants().OfType<Border>(), b => b.Name == "BarraDaJanela");
            // a caixa no alto, só com a margem do XAML; sem barra, nem beirada para redimensionar
            Assert.Equal(10, Onde(paleta.FindControl<TextBox>("Caixa")!, paleta).Y);
            Assert.False(paleta.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "BeiradasDaJanela").IsVisible);
        }
        finally
        {
            paleta.Close();
        }
    }

    /// <summary>
    /// A Segoe só existe no Windows. No resto, quem desenha os ícones é a GRepos Glifos (gerada por
    /// ferramentas/glifos/gerar.py), e ela precisa ter todo código da Segoe que o app usa: sem ele, o
    /// Linux põe o que achar naquele código (com uma Nerd Font instalada, o ícone de outra coisa).
    /// </summary>
    [AvaloniaFact]
    public void GlifosDoLinuxCobremOsDoWindows()
    {
        Assert.True(FontManager.Current.TryGetGlyphTypeface(
            new Typeface(new FontFamily("avares://GRepos/Assets/Fontes#GRepos Glifos")), out var fonte));
        Assert.Equal("GRepos Glifos", fonte!.FamilyName);

        var raiz = AppContext.BaseDirectory;
        while (!File.Exists(System.IO.Path.Combine(raiz, "GRepos.sln")))
            raiz = Directory.GetParent(raiz)?.FullName ?? throw new DirectoryNotFoundException("GRepos.sln");
        var pasta = System.IO.Path.Combine(raiz, "app");

        // o glifo escrito direto, como  no C# ou &#xE70D; no XAML
        var codigos = Directory.EnumerateFiles(pasta, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".axaml"))
            .Where(f => !f.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}")
                        && !f.Contains($"{System.IO.Path.DirectorySeparatorChar}bin{System.IO.Path.DirectorySeparatorChar}"))
            .SelectMany(f =>
            {
                var texto = File.ReadAllText(f);
                return texto.Where(c => c is >= '' and <= '').Select(c => (uint)c)
                    .Concat(Regex.Matches(texto, @"\\u([EeFf][0-9A-Fa-f]{3})|&#x([EeFf][0-9A-Fa-f]{3});")
                        .Select(m => Convert.ToUInt32(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, 16)));
            })
            // os ícones da Segoe ficam na área de uso privado; o \uFEFF (o BOM, no log da esteira) não é ícone
            .Where(c => c is >= 0xE000 and <= 0xF8FF)
            .Distinct()
            .ToList();
        Assert.NotEmpty(codigos);

        var faltam = codigos.Where(c => !fonte.TryGetGlyph(c, out var g) || g == 0).Select(c => $"{c:X4}").ToList();
        Assert.Empty(faltam);
    }

    /// <summary>Os ícones saem todos do recurso do tema, que termina na GRepos Glifos.</summary>
    [AvaloniaFact]
    public void IconesUsamAFonteDoTema()
    {
        var janela = new MainWindow();
        try
        {
            janela.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.True(janela.TryFindResource("IconFont", out var recurso));
            var familia = Assert.IsType<FontFamily>(recurso);
            Assert.Contains("GRepos Glifos", familia.FamilyNames);

            // os glifos soltos (o + da lista, as pílulas) e os botões só de ícone
            var glifos = janela.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("glifo")).ToList();
            Assert.Contains(glifos, t => t.Text == GRepos.Controls.Glifos.Adicionar);
            Assert.All(glifos, t => Assert.Equal(familia, t.FontFamily));
            Assert.All(janela.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("icon")),
                b => Assert.Equal(familia, b.FontFamily));
        }
        finally
        {
            janela.Close();
        }
    }
}
