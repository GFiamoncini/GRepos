# CLAUDE.md

Orientações para trabalhar neste repositório.

## O que é

GRepos: cliente Git desktop (C# / .NET 8 + Avalonia, Windows e Linux) para gerenciar muitos
repositórios sem uma aba por repositório. Diferencial: grupos na sidebar e o **par Origem × Destino** — o
mesmo módulo em dois bancos (DBISAM/MySQL) tratado como uma entidade só.

## Comandos

```bash
dotnet run --project app   # abre o aplicativo
dotnet publish app -c Release -r win-x64 --self-contained false -o dist   # gera dist/GRepos.exe
dotnet publish app -c Release -r linux-x64 --self-contained false -o dist # gera dist/GRepos
dotnet build               # compila
dotnet test                # xunit (parser, grafo, workspace e telas headless)
```

`GREPOS_HOME` aponta o workspace para outra pasta — use sempre isso ao testar, para não
escrever no `%APPDATA%\GRepos\workspace.json` real do usuário.

**Nos testes, `GREPOS_HOME` não basta.** O xunit roda classes em paralelo e variável de
ambiente é global ao processo: uma classe zerando a variável enquanto outra grava manda a
gravação para o `%APPDATA%` real — foi assim que o workspace do usuário já foi apagado uma
vez. Quem trava isso é `tests/IsolamentoDoWorkspace.cs`, um `ModuleInitializer` que
redireciona `WorkspaceStore.PastaPadraoDeTeste` e `PastaDoAppDeTeste` antes de qualquer
teste rodar. Não zere esses desvios num `finally`: guarde e restaure o valor anterior.

Arquivo único, quando a ideia é levar só o .exe (o `dist` normal são ~20 arquivos):

```bash
# precisa do .NET 8 Desktop Runtime instalado (~25 MB)
dotnet publish app -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist-unico

# não precisa de nada instalado (~89 MB)
dotnet publish app -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist-standalone
```

`IncludeNativeLibrariesForSelfExtract` vale para os **dois**: o Avalonia carrega Skia e
HarfBuzz nativos e, sem ele, essas DLLs ficam soltas ao lado do .exe — que era o que o
arquivo único deveria evitar. O workflow `.github/workflows/build.yml` gera os dois a cada
push na main (artefato de 30 dias) e, num push de tag `1.0.0.N`, publica a Release.

## Arquitetura

- **Services** — `GitService` executa o `git` CLI (`git -C <repo> ...`) e faz o parsing;
  `WorkspaceStore` persiste o workspace em JSON (grava em `.tmp` e renomeia);
  `DiffParser` e `GraphBuilder` são lógica pura, sem dependência de UI.
- **ViewModels** — CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`).
  `MainViewModel` é o centro: workspace, árvore da sidebar, seleção e comandos do repositório.
  Diálogos e seletor de pasta entram por `IDialogService` (implementado pela `MainWindow`).
- **Views** — Avalonia XAML; `DiffView` é reutilizada por Alterações e Histórico.

## Publicação

**Sempre publicar com `-o dist`.** Sem isso o `dotnet publish -r win-x64` grava em
`app/bin/Release/net8.0/win-x64/publish/`, e sobra um executável antigo em
`app/bin/Release/net8.0/` — já aconteceu de o usuário abrir o errado e testar a versão
velha. A barra de status mostra a data do executável em uso, justamente para conferir —
no build local; o da Release mostra só a versão carimbada (a data seria a do download).

**Notas da versão.** Antes de criar a tag `1.0.0.N`, acrescente a versão no topo de
`app/Assets/notas-da-versao.md` (`## 1.0.0.N — dd/mm/aaaa` e os itens), escrita para quem
usa o app, não como assunto de commit. É o que aparece em Preferências → Notas da versão;
`NotasDaVersaoTests` falha se o arquivo sair do formato ou da ordem.

## Windows e Linux

O código é um só; o que é de cada sistema fica atrás de `OperatingSystem.IsWindows()`:

- **Terminal embutido**: `PseudoTerminal.Iniciar` devolve o `ConPty` (Windows) ou o
  `PtyUnix` (Linux). O `PtyUnix` não faz `fork`: quem cria o processo é o `Process`, e um
  `sh` de uma linha liga a ponta escrava e chama `setsid -c`. A escrava é aberta **uma vez
  só** nesse `sh` — abrir e fechar no meio faz o kernel avisar a ponta mestre de que o
  terminal acabou (EIO), e a leitura termina antes de o shell nascer. Já aconteceu.
- **Sequências CSI privadas**: o XTerm.NET 1.0.16 ignora o prefixo delas, e as do Claude Code
  deixavam o texto sublinhado (`ESC[>4;2m`) e desenhado por cima do alto da tela (`ESC[?u`).
  O `FiltroDeSequencias` do vendor as tira; no Windows o ConPTY já as consome. É cópia do
  GTerm: corrigiu num, corrija no outro.
- **Saída do terminal**: passa pela `FilaDeSaida`: a leitura junta, e a tela escoa na
  prioridade de fundo, 64 KB por vez. Não mande cada leitura direto para a tela: num despejo
  grande a janela para até o fim.
- **Terminal e shell**: `GitBash` continua sendo a porta de entrada; no Linux ele delega
  ao `TerminalLinux` (o configurado em `GitBashPath` é o emulador da janela separada; o
  shell embutido é sempre o `$SHELL`).
- **Textos de tela** que citam o sistema ("Git Bash", "Explorer", "guardado no Windows")
  saem de `Plataforma`; no XAML, com `{x:Static svc:Plataforma.Algo}`.
- **Mensagens do git**: o `GitService` roda o git com `LANGUAGE=en`. `MensagensGit` e os
  testes casam o texto em inglês, e num Linux em português o git responde traduzido.
- **Testes** que só fazem sentido num sistema usam `[FatoWindows]`, `[TeoriaWindows]` ou
  `[FatoLinux]` (`tests/SoNoSistema.cs`): no outro aparecem como ignorados. Caminho com
  letra de unidade (`C:\...`) não é caminho no Linux — `Path.GetFileName` não o parte.
- **Release**: o nome do arquivo do Linux termina em `-linux-x64-standalone`; é por esse
  fim que `Atualizador.SufixoStandalone` acha o que baixar. Mudou um, mude o outro.
- **Moldura da janela**: no Linux toda janela fica sem a moldura do sistema e ganha a do
  app, como a do GTerm — `JanelaDoLinux`, um template de `Window` que o `App` liga por
  estilo fora do Windows: barra com o título e os botões do GNOME (`BotoesDoGnome`, cópia
  do GTerm: corrigiu num, corrija no outro), cantos de 15, fio em volta e 5 de beirada que
  redimensiona **por cima do conteúdo** (clique em x < 5 é da beirada, não do controle).
  Diálogo modal só tem o fechar; a janela com a classe `semBarra` (a paleta) fica sem barra.
  Os testes rodam com o estilo no Linux também: conteúdo fica 35 abaixo do topo da janela.
- **Ícones**: a Segoe só existe no Windows. A fonte de ícone é sempre
  `{DynamicResource IconFont}`, nunca a lista escrita direto: ela termina na `GRepos Glifos`
  (`Assets/Fontes`), os desenhos da Fluent UI System Icons (MIT) nos mesmos códigos.
  Glifo novo da Segoe ganha uma linha em `ferramentas/glifos/gerar.py`, e a fonte é gerada
  de novo; `GlifosDoLinuxCobremOsDoWindows` procura os códigos no código-fonte e avisa
  quando falta algum.

## Regras

- Nada de reimplementar Git: o CLI já traz credenciais, SSH e hooks.
- Lógica não trivial nova vai para `Services` (testável sem UI), não para o code-behind.
- **Bindings**: este projeto usa bindings reflexivos (`AvaloniaUseCompiledBindingsByDefault`
  é `false`). Cast com prefixo de namespace dentro de binding — `((vm:Tipo)DataContext)` —
  compila mas **explode em runtime**. Use `$parent[ListBox].DataContext.Comando`.
- Toda tela nova ganha um teste em `UiSmokeTests` com as listas **populadas**: erro de
  binding só aparece quando o `ItemTemplate` é realmente construído.
- Comentário XML/XAML não pode conter `--` (quebra o build do Avalonia).
- `Grid` do Avalonia 11.2 não tem `ColumnSpacing`/`RowSpacing`; use `Margin`.
- Ao mexer no parsing do `git status --porcelain=v2`, confira a contagem de campos: são 7
  antes do caminho na linha `1`, 8 na `2` (renomeado) e 9 na `u` (conflito). Já errei isso.
- **Um `git status` por recarga.** `StatusAndChangesAsync` devolve status e lista juntos;
  chamar `StatusAsync` e `ChangesAsync` em sequência dobra o custo. O contador de stash sai
  do reflog em disco (`.git/logs/refs/stash`), não de `git stash list`.
- `/dev/null` não existe no Windows: diff de arquivo novo é montado por `NewFileDiff`, no
  formato que o `git apply` aceita (é o que faz o botão "Preparar bloco" funcionar neles).
- A tela se atualiza sozinha pelo `RepoWatcher` (FileSystemWatcher com debounce). Ao mexer
  em recarga, lembre que ela dispara a cada salvamento: recarga tem que ser barata e não
  pode roubar seleção nem posição de rolagem do usuário.
- Antes de otimizar, **meça**: o relato de lentidão em um repositório de 3,6 mil arquivos
  era falta de atualização automática, não custo do git (que respondia em ~60 ms).
- **Atualização do app**: o Windows não deixa **sobrescrever** um .exe em execução, mas
  deixa **renomear**. Por isso a troca é `atual → .old`, `novo → atual`, reabre — e o
  `.old` some na abertura seguinte. Nada de `.bat` esperando o app fechar. Só vale para o
  build de arquivo único: no `dist` (com as DLLs ao lado) trocar só o .exe desencontra a
  pasta, e aí o certo é abrir a página da release. Para saber em qual dos dois se está,
  use `Assembly.GetEntryAssembly()?.Location` — **vazio** significa arquivo único. Não
  deduza pelo nome do arquivo: o usuário renomeia o .exe, e procurar um ".dll de mesmo
  nome" dava falso positivo em qualquer executável renomeado dentro do `dist`.
- O usuário das preferências só serve ao git se chegar em `GitService.CredentialUser`
  (feito no `InitAsync` e no `SetGithubUser`). Sem isso o git procura credencial sem
  conta, não acha o token e abre a janela de login a cada envio.
- Operação destrutiva (descartar, dropar stash, remover repositório) sempre confirma antes.
- Textos de interface em pt-br com acentuação correta.
