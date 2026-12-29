## 1.0.0.44 — 29/12/2026
- **F5 no terminal embutido** vai para o programa que está aberto nele, como o `mc` e o `htop`. No resto da janela ele continua obtendo do remoto e recarregando o repositório.
- **Trazer para a máquina** funciona em pull request de fork que já foi apagado. Antes, se o repositório tivesse uma branch com o mesmo nome, era ela que vinha no lugar.
- **Releases**: se o envio de um arquivo falhar, salvar de novo continua na mesma release e manda só o que faltou. Antes ficava um rascunho perdido no GitHub, e a nova tentativa criava outro.
- **Variáveis do GitHub Actions**: a janela mostra todas. Antes ela parava nas 30 primeiras, e gravar uma das outras dava erro.
- **Publicar no GitHub** com um nome que já existe na conta avisa que o nome está em uso, em vez de falar de um pull request aberto.
- **Contas**: salvar o token enquanto o app consultava a mesma conta podia dizer que ele não foi guardado, mesmo tendo sido.

## 1.0.0.43 — 25/12/2026
- **Editar grupo nas Configurações**: a janela abre por cima, já com o foco no nome, e uma só de cada vez. Antes ela ficava escondida atrás das Configurações, e cada clique abria mais uma. O mesmo foi corrigido em **Subgrupo**, no **Remover da lista** do repositório, no **Procurar** ao adicionar um repositório e nas confirmações da **Esteira** e dos **Pull requests**.
- **Stash**: a lixeira pergunta antes de excluir, mostrando qual stash é. Antes ele era apagado na hora.

## 1.0.0.42 — 20/12/2026
- Esta versão traz tudo o que saiu no GRepos original (GFBmsoft/GRepos) até 15/12, no Windows e no Linux. As novidades estão abaixo.
- **Preferências viraram Configurações**, no visual do GNotas e do GTerm: cada seção com o seu ícone, a escolhida num cartão e, embaixo de cada campo, uma explicação do que ele faz. Tema, densidade, estilo da árvore e a aba que abre primeiro viraram botões lado a lado. O botão fica no rodapé da lista de repositórios, com o nome escrito.
- **Sobre**: nova seção com a versão em uso e um botão que procura atualização. Achando uma versão nova, ele fica verde e o mesmo botão atualiza. A versão saiu da barra de status; o convite verde de versão nova continua lá, e o ícone de atualização já procura e pergunta se você quer atualizar, num clique só.
- **Notas da versão**: a seção mostra todas as versões, uma embaixo da outra, da mais nova para a mais antiga.
- **Buscar no GitHub** (Ctrl+Shift+F, ou na paleta): procura **código**, **commits**, **issues** e **pull requests** em todos os repositórios da lista de uma vez, como o `gh search`. Os filtros do GitHub (`repo:`, `path:`, `language:`, `author:`) também valem. Dois cliques abrem o resultado no GitHub, e **Ir para o repositório** abre aqui mesmo. A busca de código vê só a branch padrão e aceita até 10 buscas por minuto.
- **Ctrl+P mostra tudo**: aberta sem nada digitado, a paleta lista todos os repositórios, painéis e ações. Antes ela parava nos 50 primeiros.
- **Obter em todos**: o botão no alto da lista de repositórios faz o **Obter** (fetch) em todos de uma vez. Cada repositório se atualiza na lista assim que o dele termina, e no fim o aviso diz onde há commits para puxar e onde deu erro. Ele não puxa nada: os seus arquivos ficam como estão.
- **Obter por grupo**: com o botão direito num grupo, no painel do grupo ou na paleta (**Obter em …**), só nos repositórios daquele grupo e dos subgrupos dele.
- **F5** obtém do remoto e recarrega o repositório aberto, de qualquer lugar da janela, e diz no fim o que há para puxar e para enviar.
- **Releases**: botão novo na barra para criar, editar, publicar rascunho, excluir e anexar arquivos. Ele sugere a próxima tag e pode gerar as notas pelo GitHub.
- **Esteira**: clique num passo para ver o log dele logo abaixo, com os erros em destaque; os artefatos da execução se baixam pela própria janela. Enquanto a esteira roda, o status muda sozinho para "ok" ou "quebrou", e depois do **Enviar** o app fica de olho na execução nova.
- **Segredos e variáveis** do GitHub Actions, na janela da esteira e na paleta. O segredo é cifrado antes de sair da máquina.
- **Pull requests**: **Trazer para a máquina** busca o PR e muda para a branch dele; **Ajustar** escolhe responsáveis, revisores e marco (também nas issues). Depois de criar um PR, uma faixa verde mostra o número dele. Ao mesclar um PR sem revisão aprovada, a confirmação avisa antes, e o merge mostra o sucesso.
- **Publicar no GitHub** e **Fazer fork**, pela paleta. Publicar cria o repositório, liga como origin e envia a branch atual.
- **Esperando por você**: cartão no painel geral com os PRs que pedem a sua revisão, o que está atribuído a você e os seus PRs abertos.
- **Quadros no cartão de perfil**: resumo do ano, linguagens (pelas linhas dos seus commits nesta máquina; use **contar** uma vez), ritmo semanal e sequências. Pelo botão direito no cartão, escolha a cor de destaque, que vale também para o quadriculado, e o estilo dos quadros, que pode virar um display de LEDs retrô.
- **Branches**: um clique na linha troca de branch e volta para o repositório. A branch local se exclui pela lixeira da linha ou pelo botão direito; a confirmação avisa quando ela tem commits que não estão em nenhum outro lugar, e a branch remota nunca é apagada.
- **Enviar e Puxar contam arquivos**: o número nos botões passa a ser o de arquivos que vão ou vêm do remoto, e a dica diz os dois, como "Enviar 1 commit com 3 arquivos". Na árvore e nos cartões, o ↑ e o ↓ continuam contando commits.
- **Enviar só quando há o que enviar**: com a branch em dia ou sem remoto, ele fica desligado, e a dica explica o motivo. Branch apagada no remoto (ao mesclar o PR apagando a branch, por exemplo) volta a ser criada lá pelo **Enviar**; antes ele ficava desligado dizendo que estava em dia. Depois do envio, o app passa sozinho para o **Histórico**.
- **Histórico**: se atualiza sozinho com o que é feito por fora (commit, troca de branch, tag, fetch), sem perder a rolagem. O grafo não invade mais a mensagem em repositórios com muitas branches. A busca pelo código do commit acha todos os que começam com o que foi digitado, e aceita o código com **#** na frente.
- **Alterações**: a linha entre "Preparado para commit" e "Alterações locais" se arrasta, e o diff aberto se atualiza ao salvar o arquivo de novo. O campo de mensagem rola por dentro em vez de empurrar as listas.
- **Mensagem de commit do GConv**: no computador em que o GConv converteu um módulo de DBISAM para MySQL, a aba **Alterações** já abre com a mensagem da conversão no campo: o resumo, os pedidos e os commits da Origem.
- **Ícones e cores por ação em todas as janelas**: a mesma ação tem o mesmo ícone e a mesma cor em qualquer lugar (criar em verde, editar e salvar em azul, mesclar em roxo, excluir em vermelho, fechar em cinza), e botão que não pode ser usado fica cinza. Sem espaço, a barra de ferramentas fica só com os ícones, e os menus do botão direito também ganharam os ícones.
- **Lista de repositórios**: o Painel fica no alto, com o filtro e os botões numa linha só logo abaixo. Grupos e repositórios aparecem em ordem alfabética, e o painel geral se agrupa por pasta e subpasta, como a árvore.
- **Avisos** de sucesso e de informação aparecem na barra de ferramentas, ao lado do **Desfazer**, e somem em 3 segundos. Erro continua no cartão de baixo até ser fechado.
- **Terminal com as cores certas**: o texto invertido sem cor própria (a barra do `less` e do `nano`) troca texto e fundo, cores RGB como o azul puro não viram mais outra cor da paleta, e o texto sai em tons de cinza, sem franjas coloridas.
- **Abertura mais rápida** com muitos repositórios, e a branch de cada um já aparece na árvore junto com o nome. O executável ficou um pouco maior, porque agora vem compilado para abrir mais rápido.
- Com várias leituras ao mesmo tempo (a varredura, a recarga da aba, o Obter), um repositório não volta mais a mostrar o status antigo. O token que não veio na abertura é pedido de novo depois de um minuto, em vez de o cartão **Esperando por você** ficar com "GitHub respondeu 422".
- No Linux, os ícones novos vêm na fonte do próprio GRepos, como os de antes; **Configurações → Terminal** fala do emulador da janela separada, e **Diff externo**, das ferramentas achadas no PATH. Nenhuma janela encolhe a ponto de os campos ficarem um por cima do outro.

## 1.0.0.41 — 29/11/2026
- A barra de status mostra só a versão em uso, como "versão 1.0.0.41". A data ao lado, que parecia indicar um build de desenvolvimento, fica apenas no build compilado na própria máquina.

## 1.0.0.40 — 29/11/2026
- **GRepos no Linux**: o aplicativo agora roda também no Linux, com as mesmas telas e funções. A release traz dois arquivos a mais, `GRepos-<versão>-linux-x64` e `GRepos-<versão>-linux-x64-standalone`.
- No Linux, o terminal embutido abre o seu shell; **Em janela** abre o emulador de terminal instalado, que dá para fixar em Preferências → Terminal.
- No Linux, o botão **Local** abre o gerenciador de arquivos, e o diff externo acha `meld`, `kdiff3`, `bcompare` ou o VS Code sozinho — ou usa o comando que você informar.
- No Linux, Preferências → Autenticação oferece o melhor gerenciador de credenciais instalado e avisa quando a única opção guarda o token em texto puro.
- A atualização automática baixa o arquivo do sistema em uso e passa a procurar as versões novas em `GFiamoncini/GRepos`.
- As mensagens do git são lidas corretamente mesmo quando o sistema está em português.
- No Linux, as janelas ganharam barra própria, com o título e os botões no lado e na ordem do GNOME, cantos arredondados e bordas que redimensionam. Os ícones, que apareciam trocados, agora vêm com o aplicativo, e a janela aberta se agrupa no ícone fixado na dock.
- **Adicionar repositório**: quando o git recusa a pasta por ser de outro dono (no Linux, todo disco NTFS montado), o diálogo explica o motivo e oferece **Confiar neste repositório**. Uma pasta digitada, sem usar o Procurar, também é conferida: antes o **Adicionar** não fazia nada.
- Terminal embutido: muita saída é processada bem mais rápido, e a janela não trava mais enquanto ela chega. Acentos não viram mais "�" quando chegam divididos.
- Terminal embutido no Linux: o cursor acompanha o texto ao digitar, e o Claude Code não deixa mais o texto sublinhado nem escrito por cima do alto da tela.
- Contas: o token só é dado como salvo quando o git realmente o guardou. Sem um gerenciador de credenciais configurado, a tela avisa, em vez de dizer "Token salvo" e o envio falhar depois.
- Preferências: o **Salvar** do rodapé também guarda o token colado. Antes só o botão **Salvar conta e token** fazia isso, e o token sumia sem aviso.

## 1.0.0.39 — 07/10/2026
- Histórico: botão **Markdown** mostra a mensagem do commit renderizada (título, lista, link clicável). A escolha é lembrada.
- **Copiar texto** leva a mensagem como foi escrita; **Copiar formatado** leva a renderizada, que cola com título, lista e link no Word, no Outlook e no Teams — e como texto limpo onde a formatação não chega.
- No Markdown renderizado a seleção atravessa os parágrafos: dá para arrastar pela mensagem inteira, usar Ctrl+A e Ctrl+C, ou o clique direito. Vale também para o Leia-me, as Novidades e as descrições de PR e de issue.
- Clicar numa linha com link não abre mais o navegador: só o clique em cima do próprio link, que agora aparece sublinhado.
- As ações do commit viraram botões em pílula, separados da mensagem.

## 1.0.0.38 — 07/10/2026
- **Avisos repaginados**: o cartão ganhou cor por resultado (verde deu certo, vermelho falhou, amarelo ainda está rodando, azul é informação), ícone, título e detalhe. Sucesso e informação somem sozinhos; erro fica até ser fechado.
- Obter, Puxar e Enviar dizem em português o que aconteceu: quantos commits chegaram, quantos foram enviados, ou que já estava em dia. Os erros mais comuns do git vêm explicados, com o que fazer.
- O histórico abre já no commit mais recente, com o detalhe carregado, e mantém o commit escolhido ao recarregar.
- A janela reabre como ficou da última vez: maximizada, ou no mesmo tamanho e centralizada no monitor.

## 1.0.0.37 — 07/10/2026
- **Arrastar e soltar na árvore**: arraste um repositório para cima de outro grupo para mudá-lo de grupo, ou um grupo para cima de outro para virar subgrupo dele. Soltar um grupo na linha **Painel** o leva ao nível principal. O grupo que vai receber fica destacado enquanto você arrasta.
- O cartão de perfil do painel aparece na hora, com o que foi mostrado da última vez, e se atualiza por trás. O botão **Atualizar** busca os dados novos.
- Cores: digitar o código muda a cor imediatamente, sem precisar sair do campo.

## 1.0.0.36 — 07/10/2026
- **Grupos dentro de grupos**: pasta, subpasta e repositórios, em quantos níveis quiser. Crie um subgrupo pelo clique direito no grupo, pelo campo **Dentro de** do diálogo de grupo ou pelo botão **Subgrupo** nas Preferências. O mesmo campo serve para mudar um grupo de lugar.
- O contador, o painel e o lote de um grupo passam a incluir os subgrupos. Excluir um grupo sobe os subgrupos e os repositórios dele um nível.
- **Painel de cores**: a amostra ao lado do código da cor abre uma paleta para escolher. Vale para a cor de destaque, que agora aceita qualquer cor, e para a cor de cada grupo.
- Esteira: passo que o workflow pula de propósito aparece como pulado, em vez de sem informação e com "0s".

## 1.0.0.35 — 07/10/2026
- **Issues** dentro do aplicativo: botão na barra, no cartão do painel e na paleta. Lista as abertas e as fechadas, filtra pelas etiquetas e por texto, e permite criar, editar (título, descrição e etiquetas), comentar, fechar e reabrir.
- Pull requests ganharam as abas **Conversa**, **Commits** e **Arquivos**, com os comentários e as revisões em ordem de tempo e o diff de cada arquivo.
- Na conversa do pull request dá para comentar, aprovar, pedir mudanças e editar o título e a descrição. Seus próprios comentários podem ser editados e excluídos, no PR e nas issues.
- O pull request acompanha o GitHub Actions sozinho: avisa quando está aguardando começar, quantas verificações já terminaram, o passo que está rodando e o tempo de cada uma.
- Alterações: a coluna de arquivos tem largura mínima e os botões não saem mais por cima do painel de diferenças.
- Alterações: num repositório sem pendências o painel fica vazio de verdade, sem o nome do último arquivo que tinha aparecido.

## 1.0.0.34 — 07/10/2026
- **Pull requests** dentro do aplicativo: botão **PRs** na barra e no cartão do painel. Lista os abertos com a situação das verificações, cria o da branch atual, mescla (merge, squash ou rebase) e fecha. Tudo que escreve no GitHub confirma antes.
- **Resolver conflito bloco a bloco**: botão **Resolver** no arquivo em conflito mostra o seu lado, o deles e o resultado, que pode ser editado. O arquivo é salvo no mesmo encoding e já marcado como resolvido.
- **Arrastar uma branch sobre outra**, na tela de branches e no grafo do histórico, para mesclar, fazer rebase ou abrir pull request. O clique direito na branch oferece o mesmo contra a branch atual.
- **Paleta de comandos** com Ctrl+P: digite um pedaço do nome para ir a um repositório, trocar de branch ou rodar uma ação.
- **Pastas de trabalho** (worktrees), pela tela de branches: abrir outra branch em outra pasta, sem guardar o que está em andamento.
- **Em lote**, no painel e no par Origem × Destino: obter, puxar, enviar ou trocar de branch em vários repositórios de uma vez. O puxar em lote só avança; onde há commit local ainda não enviado, o repositório fica como está e avisa.
- **Comparar** duas branches, tags ou commits: quantos commits cada lado tem a mais, os arquivos diferentes e o diff de cada um.

## 1.0.0.33 — 07/10/2026
- Esteira: filtrar por uma situação sem execuções deixa de mostrar o passo a passo da execução anterior por baixo dos avisos, e o aviso passa a dizer que não há execução naquela situação, em vez de dizer que a branch não tem nenhuma.
- Esteira: ao trocar de execução, os passos da anterior somem enquanto os novos carregam.

## 1.0.0.32 — 07/10/2026
- Terminal embutido: texto fosco aparece apagado, como nos outros terminais. A sugestão que o Claude Code oferece para completar com Tab deixa de se confundir com o que você digitou.

## 1.0.0.31 — 06/10/2026
- Com muitos repositórios o aplicativo abre sem travar: o painel aparece na hora e cada repositório mostra a branch e as pendências assim que responde, em vez de todos esperarem o último.
- **Atualizar** clicado durante a varredura automática deixa de ser ignorado, e o painel passa a acompanhar a varredura automática.
- Barra de status: o clique em procurar atualização e em baixar a versão nova pega de primeira (a dica do botão abria por cima dele).
- Procurar atualização avisa quando a consulta falha, em vez de dizer que você já está na versão mais recente.

## 1.0.0.30 — 06/10/2026
- Preferências: nova seção **Notas da versão**, com o que mudou em cada versão. Ela vem dentro do aplicativo e funciona sem internet.

## 1.0.0.29 — 06/10/2026
- Diff no desenho do GitHub: realce de sintaxe (Delphi, C#, XML, SQL, JSON e outras), coluna do `+` e `−` separada do código, número da linha alterada em destaque e faixa em cada bloco.
- Contador `+N −N` com os cinco quadrinhos no cabeçalho do arquivo e botão **Arquivo inteiro**, que mostra o arquivo todo com as alterações marcadas.
- **Diff externo**: informe nas Preferências a pasta de instalação (ou o `.exe`) da sua ferramenta — Beyond Compare, WinMerge, Meld, KDiff3, P4Merge, TortoiseGitMerge e VS Code são reconhecidos — e abra pelo botão do painel de diferenças ou pelo clique direito.
- Preferências separadas por seção, com a lista à esquerda.

## 1.0.0.28 — 06/10/2026
- **Ignorar alterações** só nesta máquina: por arquivo, pelos selecionados ou todos, sem mexer no repositório. **Ver ignorados** traz de volta.
- Arquivo novo pode ir para o `.gitignore` pelo clique direito.
- Windows 10: a barra de título passa a seguir o tema escuro.

## 1.0.0.27 — 02/10/2026
- **Enviar** funciona em branch vinculada a outra de nome diferente (feature criada a partir de `origin/develop`): cria a remota de mesmo nome e refaz o vínculo.

## 1.0.0.26 — 02/10/2026
- Alterações: seleção de vários arquivos com Ctrl/Shift para preparar ou descartar só eles, **Reverter** (voltar ao último commit ou ao remoto), commit com Ctrl+Enter e emendar já com a mensagem anterior.
- Conflitos: **Meu**, **Deles** ou resolvido por arquivo, e faixa de merge/rebase em andamento com Continuar e Abortar.
- Diff: preparar ou remover só as linhas escolhidas.
- Histórico: copiar hash, criar branch ou tag no commit, cherry-pick, reverter commit, reset (soft, mixed, hard), busca por mensagem, autor ou hash e reorganizar commits (rebase interativo sem editor).
- Desfazer a última ação, histórico do arquivo e autoria das linhas (blame).
- Opções de trazer todas as tags e de sincronizar todas as branches em Obter e Puxar.

## 1.0.0.25 — 02/10/2026
- Consultas ao GitHub são refeitas uma vez quando demoram, e a mensagem de erro sai em português.

## 1.0.0.24 — 02/10/2026
- **Clonar** um repositório do GitHub direto pela tela de adicionar.

## 1.0.0.23 — 02/10/2026
- Caminhos com acento aparecem certos e podem ser preparados.
- Link do remoto mais limpo, sem botões ao lado.

## 1.0.0.22 — 02/10/2026
- O diff mostra os acentos de arquivos em ANSI (Windows-1252), como os fontes Delphi.

## 1.0.0.21 — 01/10/2026
- **Terminal** Git Bash embutido no aplicativo, com botão para abri-lo em janela separada.

## 1.0.0.20 — 01/10/2026
- A tela de branches abre com as pastas recolhidas.

## 1.0.0.19 — 01/10/2026
- Cartão de perfil compacto, com o gráfico de contribuições.
- Grupos recolhíveis no painel.

## 1.0.0.18 — 01/10/2026
- Cartões do painel com o contorno inteiro.
- A contagem de linhas considera só os seus commits.

## 1.0.0.17 — 01/10/2026
- Várias contas do GitHub, com a conta escolhida por repositório.
- Foto no cartão de perfil e painel que não pisca ao atualizar.

## 1.0.0.16 — 01/10/2026
- O cartão do painel expande para mostrar a esteira.
- A pílula da branch não some mais ao recolher e abrir o grupo.

## 1.0.0.15 — 01/10/2026
- Pílula com a branch atual em cada repositório da árvore.
- Tela de branches organizada por pasta, com suporte a git-flow.

## 1.0.0.13 — 30/09/2026
- Esteira mostra as últimas execuções, recolhe o resto e filtra por situação.
- Painel separado por grupo, com botão de atualizar discreto.

## 1.0.0.12 — 30/09/2026
- O aplicativo abre no **Painel**, com cartões clicáveis que preenchem a largura da janela.

## 1.0.0.11 — 30/09/2026
- **Novidades**: changelog dentro do aplicativo, lido das releases do GitHub.
- Aba **Leia-me** com o README do repositório renderizado, incluindo tabelas e imagens.
- Cartão de perfil no painel geral e contagem de pull requests abertos em cada cartão.
- Estilo minimalista da árvore, com a opção de voltar às pílulas.
- A esteira passa a mostrar também os builds disparados por tag.

## 1.0.0.10 — 30/09/2026
- **Painel** de repositórios por grupo e para o workspace inteiro: branch, pendências e situação da esteira em cartões.
- A atualização automática deixou de piscar o botão "Atualizar todos".

## 1.0.0.9 — 30/09/2026
- O caminho do modo portátil não some mais da tela quando a troca falha.
- Rodapé alinhado, e o ícone de atualização acende quando há versão nova.

## 1.0.0.8 — 30/09/2026
- Ícone no rodapé, ao lado da versão, para procurar atualização na hora.

## 1.0.0.7 — 30/09/2026
- A esteira se atualiza sozinha enquanto a janela está aberta, sem perder a rolagem nem a seleção.

## 1.0.0.6 — 30/09/2026
- Botões do corpo dos diálogos menores e discretos.
- Barra de rolagem fina.

## 1.0.0.5 — 30/09/2026
- **Modo portátil** opcional: guardar as configurações junto do executável.

## 1.0.0.4 — 30/09/2026
- A atualização automática reconhece o executável de arquivo único mesmo quando ele foi renomeado.
- **Procurar agora** nas Preferências.

## 1.0.0.3 — 30/09/2026
- Rodapé de Configurar Repositório centralizado.

## 1.0.0.2 — 30/09/2026
- Ctrl+F leva ao filtro de repositórios; Esc limpa.
- **Atualização automática**: o aplicativo avisa quando sai versão nova, baixa, troca e reabre.
- A versão aparece na barra de status.

## 1.0.0.1 — 30/09/2026
- Primeira versão publicada: grupos na sidebar, par Origem × Destino, alterações com diff e preparação por bloco, histórico com grafo, branches, stash e esteira do GitHub Actions.
- Dois executáveis por release: o que depende do .NET 8 e o autossuficiente.
