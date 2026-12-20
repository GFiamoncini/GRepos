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
# precisa do .NET 8 Desktop Runtime instalado (~47 MB)
dotnet publish app -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist-unico

# não precisa de nada instalado (~115 MB)
dotnet publish app -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist-standalone
```

`IncludeNativeLibrariesForSelfExtract` vale para os **dois**: o Avalonia carrega Skia e
HarfBuzz nativos e, sem ele, essas DLLs ficam soltas ao lado do .exe — que era o que o
arquivo único deveria evitar. O workflow `.github/workflows/build.yml` gera os dois a cada
push na main (artefato de 30 dias) e, num push de tag `1.0.0.N`, publica a Release.

Todo publish de Release com `-r` sai em **ReadyToRun** (no `GRepos.csproj`): a janela abre em
~1,1 s em vez de ~2,2 s. Tem de ser **não composto** (`PublishReadyToRunComposite=false`): o
composto embute o .NET e, reaproveitado do `obj` pelo publish seguinte, derrubava o .exe que
depende do runtime antes do `Main` (exatamente a ordem do workflow).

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
velha. O Sobre das Configurações mostra a data do executável em uso (`DataDoBuild`), ao lado da
versão, justamente para conferir — no build local; o da Release mostra só a versão carimbada (a
data seria a do download).

**Notas da versão.** Antes de criar a tag `1.0.0.N`, acrescente a versão no topo de
`app/Assets/notas-da-versao.md` (`## 1.0.0.N — dd/mm/aaaa` e os itens), escrita para quem
usa o app, não como assunto de commit. É o que aparece em Configurações → Notas da versão;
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
  O mínimo de cada janela ganha esses 35 (`SomarBarraAoMinimo`): ele foi medido no Windows,
  onde a barra é do sistema e fica fora. Teste que lê o mínimo aplica o template antes.
- **Ícones**: a Segoe só existe no Windows. A fonte de ícone é sempre
  `{DynamicResource IconFont}`, nunca a lista escrita direto: ela termina na `GRepos Glifos`
  (`Assets/Fontes`), os desenhos da Fluent UI System Icons (MIT) nos mesmos códigos.
  Glifo novo da Segoe ganha uma linha em `ferramentas/glifos/gerar.py`, e a fonte é gerada
  de novo; `GlifosDoLinuxCobremOsDoWindows` procura os códigos no código-fonte e avisa
  quando falta algum.

## Correções do GFBmsoft

Este repositório é o port para Linux do `GFBmsoft/GRepos` e traz o que sai lá por `git merge`:

```bash
git fetch --no-tags https://github.com/GFBmsoft/GRepos.git +main:refs/remotes/upstream/main
git merge upstream/main
```

**`--no-tags` sempre**: as tags de lá repetem os números daqui com outro conteúdo, e um
`git push --tags` as mandaria para cá, ocupando os números das próximas versões. No merge:

- `notas-da-versao.md` fica a daqui, que tem numeração própria: o que veio entra nas notas da
  próxima versão daqui.
- Texto que cita o sistema ("Explorer", "Git Bash") vira `Plataforma.Algo`; fonte escrita
  direto vira `{DynamicResource IconFont}`.
- Glifo novo (`Controls/Glifos.cs`) ganha uma linha em `ferramentas/glifos/gerar.py`, e a fonte é
  gerada de novo: sem isso o `GlifosDoLinuxCobremOsDoWindows` falha.
- Teste de lá com caminho `C:\...` ou coordenada fixa na janela precisa da versão daqui.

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
- **`# branch.upstream` sem `# branch.ab` não é "em dia"**: é par configurado que não existe no
  remoto (apagado lá e podado pelo Obter, ou clone de remoto vazio). O status marca
  `RepoStatus.ParAusente`. Para decidir o que depende de haver branch no remoto, use `TemPar`,
  não `Upstream` preenchido: foi assim que o Enviar ficou desligado dizendo "em dia" (1.0.0.66).
  No lote essa branch é pulada, não recriada.
- **Um `git status` por recarga.** `StatusAndChangesAsync` devolve status e lista juntos;
  chamar `StatusAsync` e `ChangesAsync` em sequência dobra o custo. O contador de stash sai
  do reflog em disco (`.git/logs/refs/stash`), não de `git stash list`.
- **Status mais novo vence** (1.0.0.71). Varredura, recarga da aba e Obter leem em paralelo, e a
  leitura que começou antes podia voltar por último e gravar o disco de antes (era o
  `Varredura_atualiza_o_painel...` falhando às vezes na esteira). `RepoStatus.Leitura` é a ordem,
  tirada antes de o git rodar, e `GuardarStatus` (no `MainViewModel`) recusa a mais velha. Status
  montado à mão tem 0 e sempre entra. Todo status novo passa por `ApplyStatus`/`GuardarStatus`.
- **Token que falhou vale um minuto** (`GitHubService.TokenAindaVale`; o ↻ do painel tenta na hora).
  Guardada até fechar o app, a falha fazia a busca com `@me` sair anônima e voltar 422.
  `SemToken` explica a falta, inclusive a sessão do Windows sem o cofre de credenciais.
- **Busca entre repositórios** (o `gh search`, Ctrl+Shift+F): vai presa aos **donos** dos repositórios da
  lista (`user:` de cada um), não a cada `repo:` — a consulta do GitHub para em 256 caracteres, e 60
  repositórios não cabem. Texto que já traz `repo:`, `user:` ou `org:` vai como está. A de código só vê a
  branch padrão e tem cota de 10 por minuto (as outras, 30): busca só no Enter, nunca a cada tecla.
- **Os selos do Enviar e do Puxar contam arquivos, não commits** (1.0.0.64 e 1.0.0.65: com os
  commits, um commit de três arquivos mostrava "1" e parecia contagem errada). Cada contagem
  (`GitService.EnvioPendenteAsync` e `RecebimentoPendenteAsync`) é um git a mais, com o custo de
  um status; por isso ficam fora dele e só rodam para o repositório aberto, quando HEAD, branch
  ou à frente/atrás mudam (`AtualizarSelosDoRemoto`, no `MainViewModel`). Branch sem par conta
  contra `--remotes=origin`, e só com o remoto confirmado: sem remoto, o log andaria pelo
  histórico inteiro. O `↑` e o `↓` da árvore e dos cartões continuam em commits.
- **Quadros do cartão de perfil** (1.0.0.67, no desenho do github-cool-readme): resumo, ritmo e
  sequências saem do calendário do GitHub (a mesma consulta GraphQL do quadriculado); a lógica
  fica em `EstatisticasDoPerfil`. As **linguagens saem das linhas locais** (o "contar", por
  extensão), não do GitHub: o token do Git Credential Manager não tem `read:org`, e o GitHub
  devolvia os commits da organização só como `restrictedContributionsCount` — a barra saía C# e
  Go, sem o Pascal. A cor de destaque (`CoresDeDestaque`) é recurso do tema, não hex.
  O **estilo retrô** (matriz de pontos, flutuante, OLED) refaz os displays da referência:
  `DisplayDeLeds` e `DisplaysDoPerfil` são lógica pura (o que está aceso no tempo t, em 150 × 73
  pontos); `PainelDeLeds` só desenha, e só redesenha quando `Estado(t)` muda. A `FonteDePontos`
  é nossa, com acento: ele ocupa as duas linhas acima da letra, e o layout tem de deixar esse
  espaço (`Quadro_cabe_no_display_em_qualquer_instante` pega o que vaza).
- `/dev/null` não existe no Windows: diff de arquivo novo é montado por `NewFileDiff`, no
  formato que o `git apply` aceita (é o que faz o botão "Preparar bloco" funcionar neles).
- A tela se atualiza sozinha pelo `RepoWatcher` (FileSystemWatcher com debounce). Ao mexer
  em recarga, lembre que ela dispara a cada salvamento: recarga tem que ser barata e não
  pode roubar seleção nem posição de rolagem do usuário.
- Antes de otimizar, **meça**: o relato de lentidão em um repositório de 3,6 mil arquivos
  era falta de atualização automática, não custo do git (que respondia em ~60 ms).
  `GREPOS_TEMPOS=<arquivo>` grava as marcas da abertura (janela, tela livre, varredura, token,
  esteiras), contadas do início do processo; com `GREPOS_HOME` numa cópia do workspace, mede
  sem tocar no real. Na abertura com 61 repositórios o que pesava era a tela presa montando os
  cartões, o credential manager chamado oito vezes e a esteira esperando a varredura inteira.
- **Atualização do app**: o Windows não deixa **sobrescrever** um .exe em execução, mas
  deixa **renomear**. Por isso a troca é `atual → .old`, `novo → atual`, reabre — e o
  `.old` some na abertura seguinte. Nada de `.bat` esperando o app fechar. Só vale para o
  build de arquivo único: no `dist` (com as DLLs ao lado) trocar só o .exe desencontra a
  pasta, e aí o certo é abrir a página da release. Para saber em qual dos dois se está,
  use `Assembly.GetEntryAssembly()?.Location` — **vazio** significa arquivo único. Não
  deduza pelo nome do arquivo: o usuário renomeia o .exe, e procurar um ".dll de mesmo
  nome" dava falso positivo em qualquer executável renomeado dentro do `dist`.
- **Configurações no padrão do GNotas e do GTerm** (a EV19 do GNotas): seções com glifo à esquerda
  (`ListBox.secoes`) e a escolhida num cartão (`ComposeEmSecoes` com nome, glifo e a função que monta
  a página na primeira visita); dentro, `Pagina`, `Campo` (nome, controle e `Ajuda` apagada) e
  `Opcoes` (escolhas curtas lado a lado, no lugar de ComboBox). O Salvar lê os controles, então eles
  nascem no construtor, não dentro da página. **Atualização é um clique só**, como no GTerm:
  `AtualizacaoCommand` (convite da barra, paleta) procura, confere e pergunta; o botão do Sobre
  procura (`ProcurarAtualizacaoCommand`) e, achando, vira o verde "Atualizar para X". Versão e procurar
  atualização ficam só no Sobre (pedido de 09/12): na barra de status, só o convite de versão nova. Nos testes,
  `VersaoDoApp`, `ProcurarRelease`, `PodeTrocar` e `AbrirPagina` trocam a rede e o navegador.
- O usuário das preferências só serve ao git se chegar em `GitService.CredentialUser`
  (feito no `InitAsync` e no `SetGithubUser`). Sem isso o git procura credencial sem
  conta, não acha o token e abre a janela de login a cada envio.
- **Botão é pílula, como no GRemote, no GConv e no GTest**: glifo e texto na cor cheia, fundo
  `#24` e contorno `#66` da cor. A cor é uma classe (`azul`, `verde`, `roxo`, `laranja`, `amarelo`,
  `vermelho`, `cinza`), uma por tipo de ação (a tabela está no `Theme.axaml`); tamanho é `pilula`
  ou `pequena`, e só ícone é `redonda`. Glifo sai de `Glifos`, nunca escrito direto. Menu: todo
  item com o glifo na cor da ação (`ItemDeMenu.Novo`, ou `MenuItem.Icon` no XAML), e
  `Todo_item_de_menu_tem_o_glifo_na_cor_da_acao` confere.
- **Linhas que se encontram** (pedido de 09/12): o rodapé da lista (Configurações) e a barra de status
  dividem a altura pelo `SharedSizeGroup="Rodape"`; o Painel, no alto da lista, tem a altura da barra
  de ferramentas (38), com o filtro embaixo. Não use grupo compartilhado no alto: sem repositório aberto
  a barra some, e o grupo deixava uma faixa vazia em cima do Painel. O Painel fica **fora da árvore**
  (`NoDoPainel`, acima do filtro) e recebe o soltar pelo `ArrasteNaArvore`, que liga os dois.
  `Linhas_da_lista_encontram_as_barras_ao_lado` confere.
- **Estilo do conteúdo de botão com `>`**, nunca com descendente: o menu do botão é descendente
  lógico dele, e os itens saíam lado a lado (EV03 do GRemote). `Menus_dos_botoes_ficam_em_coluna`.
- Operação destrutiva (descartar, dropar stash, remover repositório, excluir branch) sempre confirma antes.
- Textos de interface em pt-br com acentuação correta.
- **Mensagem de commit do GConv** (1.0.0.61, pedido do usuário em 09/11: "integrar com o GRepos para a
  mensagem já ir para o campo de mensagem do commit"). O GConv (`D:\Projetos\Private\GConv`, a conversão
  DBISAM → MySQL) grava em `%LOCALAPPDATA%\GConv\commit\<pasta>-<hash>.json` um arquivo por repositório
  (`MensagemParaOGRepos` do GConv: `Repositorio`, `Branch`, `Head` completo, `Mensagem`, `Descricao`) ao fim da
  conversão e de cada correção. `MensagemDoGConv.Achar` casa o caminho (sem maiúsculas nem barra no fim), o HEAD
  e a branch; a recarga da aba Alterações (`SugerirDoGConvAsync`) põe a mensagem com o campo vazio, sem "Emendar"
  e com alteração pendente. Apagada não volta (`Dispensadas`, pela gravação); HEAD que andou com ela intacta
  tira do campo. O GRepos só lê: não apaga nem muda o arquivo do GConv. Nos testes a pasta é desviada
  (`MensagemDoGConv.PastaDeTeste`, no `IsolamentoDoWorkspace`). Mudou o formato no GConv? Mude aqui também.
