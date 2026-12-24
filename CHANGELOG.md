# Changelog

Cada versão ganha uma seção `## X.Y.Z`; o texto dela vira o corpo do Release no GitHub (veja `tools/release-notes.ps1`).

## 1.7.4

**Português**

- **Correção: o widget fica por cima de um jogo em tela cheia sem borda depois de uma atualização do Windows.** Por um tempo depois de se atualizar, o Windows responde "período de silêncio" em vez de "ocupado", mesmo com um jogo cobrindo a tela, e o widget entendia que não havia nada em tela cheia. Agora, nesse período, ele também verifica se a janela da frente cobre o monitor inteiro e, se cobrir, se esconde.

**English**

- **Fix: the widget stays on top of a borderless full-screen game after a Windows update.** For a while after updating itself, Windows answers "quiet time" instead of "busy", even with a game covering the screen, and the widget took that for nothing being full-screen. During that time it now also checks whether the window in front covers the whole display and, if so, hides.

## 1.7.3

**Português**

- **Correção: apps cuja sessão de áudio é compartilhada por mais de um processo eram ignorados.** Nesse caso o Windows responde com um código de sucesso diferente de zero (AUDCLNT_S_NO_SINGLE_PROCESS) e o widget o tomava por falha e descartava a sessão: o app aparecia como aberto, mas sem a linha de volume na dica e sem resposta à rolagem. Agora a sessão conta.
- **Diagnóstico mais completo ("Copiar diagnóstico").** Passa a trazer, por slot, o app, se o arquivo e os processos existem e quantas sessões de áudio foram achadas para ele (sem sessão, a dica de volume e a rolagem não têm o que ajustar); cada dispositivo de reprodução e de gravação, com o tempo que levou para responder, o erro que o derrubou (se houve) e as sessões que tem (programa, ativa ou parada, volume e o motivo de alguma ficar de fora); e os erros de áudio que o widget tratou como "dispositivo ausente", com a contagem. Só entram nomes de programas e de dispositivos de áudio, nada que identifique a pessoa.

**English**

- **Fix: apps whose audio session is shared by more than one process were ignored.** Windows then answers with a non-zero success code (AUDCLNT_S_NO_SINGLE_PROCESS) and the widget took it for a failure and dropped the session: the app showed as open, but with no volume line in the tooltip and no response to scrolling. The session now counts.
- **A fuller diagnostic ("Copy diagnostics").** It now carries, for each slot, the app, whether its file and its processes exist and how many audio sessions were found for it (with no session, the volume tip and the scroll have nothing to adjust); every playback and recording device, with the time it took to answer, the error that stopped it (if any) and the sessions on it (program, active or idle, volume and the reason one is left out); and the audio errors the widget treated as "device not there", counted. Only names of programs and of audio devices go in, nothing that identifies the person.

## 1.7.2

**Português**

- **Clique duplo do meio = mudo do microfone do slot.** Muta o microfone que o app daquele slot usa: o que está fixado nele ou aquele por onde ele está gravando agora (no slot do Windows, sempre o padrão). O Windows não deixa mutar o microfone de um app só: o mudo vale para o dispositivo, e todo app que o usa fica mudo junto (para mutar só um, dê a ele um microfone só dele). Um app que segue o Windows e não está gravando ainda não tem microfone para mutar. O microfone mudo aparece em vermelho no canto de cima, à direita (o lado oposto ao do mudo do app): bolinha vermelha se o app está gravando por ele, círculo vermelho vazio se está mudo mas sem uso; a dica também avisa. **Atalho "Mudo do microfone"** em todos os slots (botão direito › Atalhos), não só no do Windows. O clique simples do meio continua ligando e desligando o mudo do app, mas agora espera um instante (no máximo 0,35 s) para saber se vem um segundo clique.
- **Correção: o widget não aparece ao iniciar com o Windows.** Se o microfone de um slot (um headset ainda desligado, por exemplo) não estava pronto quando o Windows entrou, o erro de áudio interrompia a abertura: o programa ficava rodando, mas sem widget na barra e sem atalhos. Agora um dispositivo que não está lá é só tratado como ausente, e uma falha na primeira leitura não impede o resto da inicialização.
- **Correção: o widget some com o "Não incomodar" ligado.** O Windows responde "ocupado" tanto para um app em tela cheia quanto para o modo Não incomodar (o sino com um "z" na bandeja), e o widget tomava os dois por tela cheia e se escondia, sem nenhum aviso: abrir o programa de novo não mostrava nada. Agora "ocupado" só esconde o widget quando a janela da frente realmente cobre o monitor inteiro.
- **Correção: o Chrome aparece como fechado (apagado) com ele aberto.** Quando o Chrome se atualiza, o chrome.exe que ainda está rodando é renomeado para old_chrome.exe e levado para uma pasta Temp; o slot guardava esse caminho e passava a procurar um programa chamado "old_chrome", que nunca existe: o ícone ficava apagado, sem dica de volume, sem rolagem e sem atalhos. Agora o slot só troca o caminho quando o nome do arquivo é o mesmo (uma pasta nova, como a do Discord, continua valendo) e, se encontrar um caminho já gravado assim, corrige sozinho assim que o app estiver aberto, mantendo os atalhos do slot.

**English**

- **Double middle-click = mute the slot's microphone.** It mutes the microphone that slot's app uses: the one pinned to it or the one it is recording from right now (on the Windows slot, always the default). Windows cannot mute one app's microphone alone: the mute applies to the device, and every app using it is muted with it (to mute just one, give it a microphone of its own). An app that follows Windows and is not recording has no microphone to mute yet. A muted microphone shows in red at the top right (opposite the app's own mute mark): a red dot if the app is recording from it, an empty red circle if it is muted but not in use; the tooltip says so too. **A "Microphone mute" shortcut** on every slot (right-click › Shortcuts), not only on the Windows slot. A single middle-click still toggles the app's mute, but it now waits a moment (0.35 s at most) to see whether a second click follows.
- **Fix: the widget does not show up when started with Windows.** If a slot's microphone (a headset that is still off, say) was not ready when Windows signed in, the audio error cut the start-up short: the program kept running, but with no widget on the taskbar and no hotkeys. A device that is not there is now simply treated as absent, and a failure of the first read no longer stops the rest of the start-up.
- **Fix: the widget disappears while Do Not Disturb is on.** Windows answers "busy" both for a full-screen app and for Do Not Disturb (the bell with a "z" in the tray), and the widget took both for full screen and hid itself with no warning: launching the program again showed nothing. "Busy" now hides the widget only when the window in front really covers the whole display.
- **Fix: Chrome shows as closed (dimmed) while it is open.** When Chrome updates itself, the chrome.exe that is still running is renamed old_chrome.exe and moved to a Temp folder; the slot remembered that path and went looking for a program called "old_chrome", which never exists: the icon stayed dimmed, with no volume tip, no scrolling and no shortcuts. The slot now changes its path only when the file name is the same (a new folder, like Discord's, still counts) and, when it finds a path already saved that way, it puts it right by itself as soon as the app is open, keeping the slot's shortcuts.
## 1.7.1

**Português**

- **O sinal verde de som agora é um contorno no ícone de saída do slot** (o pequeno, no canto inferior direito), em vez de uma linha na borda de cima. **Correção:** ele aparecia em todos os apps que dividiam a mesma saída, e não só no que estava tocando (o medidor de sessão do Windows devolve o nível do dispositivo inteiro nesse caso). Agora cada app é medido sozinho, pela captura loopback por processo do Windows: um app calado com sessão ativa (o Discord, por exemplo) não acende.
- **Anel verde ao redor do slot** quando entra som pelo microfone daquele app (alguém falando). O círculo no canto continua dizendo que o app está com o microfone aberto; o anel diz que há som entrando. A sensibilidade é a configuração `InputThreshold` (padrão 0,05).

**English**

- **The green sound signal is now an outline on the slot's output icon** (the small one at the bottom right), instead of a line along the top edge. **Fix:** it showed on every app that shared the same output, not only on the one playing (Windows' session meter returns the whole device's level in that case). Each app is now measured on its own, through Windows' per-process loopback capture: a silent app with an active session (Discord, say) does not light up.
- **Green ring around the slot** when sound comes in through that app's microphone (somebody talking). The corner circle still says the app has the microphone open; the ring says sound is coming in. The sensitivity is the `InputThreshold` setting (default 0.05).
## 1.7.0

**Português**

- **Inglês.** O programa fala português ou inglês conforme o idioma do Windows (e dá para trocar em Ajuda e preferências). Os zips trazem também um `README.txt` em inglês, e o README do projeto passou a ser em inglês, com a versão em português em `README.pt-BR.md`.
- **Vários monitores.** Com mais de um monitor, o menu do headset ganha *Mostrar o widget*: só no principal ou uma cópia em cada barra de tarefas. O aviso na tela e os menus abrem no monitor onde você está, e não mais sempre no principal. *Testado com três monitores (150%, 300% e 125%); veja as limitações no README.*
- **Sem cobrir os ícones da barra.** O widget lê onde ficam os botões dos apps e encolhe (até 70%) para não ficar por cima deles.
- **Ajuda e preferências**, com *Copiar diagnóstico* e *Reportar um problema…* (o texto copiado traz o Windows, os monitores e as barras de tarefas, sem o nome do usuário), idioma e atualizações.
- **Clique do meio** no slot liga e desliga o mudo.
- **Círculo verde** no slot enquanto o app usa o microfone e **linha verde fina** enquanto ele toca som. O verde saiu da paleta de cores dos dispositivos para não haver confusão.
- **Mudo do microfone** no slot do Windows, com atalho e aviso.
- **Perfis automáticos**: um perfil pode se aplicar quando um app abre ou um dispositivo conecta, e voltar ao estado anterior ao terminar.
- **Equilíbrio jogo/chat**: três atalhos movem o volume entre dois apps, como o dial de um headset.
- **Comandos de fora**: `SlotMixer.exe --cycle 2`, `--mute windows`, `--mic-mute`, `--profile "Jogo"` e links `slotmixer://…`, para Stream Deck, AutoHotkey e scripts.
- O botão ↻ do ciclo de saídas aparece sempre, mesmo antes de o slot ter atalho.
- Winget e Scoop: manifestos e roteiro em `docs/distribution.md`; cópias instaladas por eles não oferecem instalar nem se atualizam sozinhas. Testes automáticos (CI) e um roteiro para assinar o exe de graça (`docs/signing.md`).

**English**

- **English.** The program speaks Portuguese or English following the Windows language (switchable in Help and preferences). The zips also carry an English `README.txt`, and the project README is now English, with Portuguese in `README.pt-BR.md`.
- **Multiple displays.** With more than one display, the headset menu gains *Show the widget*: the main taskbar only, or a copy on every taskbar. Messages and menus open on the display you are working on instead of always the main one. *Tested with three displays (150%, 300% and 125%); see the limitations in the README.*
- **Stays off the taskbar icons.** The widget reads where the app buttons are and shrinks (down to 70%) so as not to sit on top of them.
- **Help and preferences**, with *Copy diagnostics* and *Report a problem…* (the copied text has Windows, displays and taskbars, without the user name), language and updates.
- **Middle-click** on a slot toggles mute.
- **Green circle** on a slot while its app uses the microphone, and a **thin green line** while it plays sound. Green left the device color palette so nothing is confused.
- **Microphone mute** on the Windows slot, with shortcut and on-screen message.
- **Automatic profiles**: a profile can apply when an app opens or a device connects, and go back to the previous state when it ends.
- **Game/chat balance**: three shortcuts move the volume between two apps, like a headset dial.
- **Outside commands**: `SlotMixer.exe --cycle 2`, `--mute windows`, `--mic-mute`, `--profile "Game"` and `slotmixer://…` links, for Stream Deck, AutoHotkey and scripts.
- The ↻ switch of the output cycle is always shown, even before the slot has a shortcut.
- winget and Scoop manifests and a guide in `docs/distribution.md`; copies installed by them do not offer to install and do not update themselves. Automated tests (CI) and a guide for signing the exe for free (`docs/signing.md`).

## 1.6.1

- **O botão ↻ de cada saída agora aparece sempre** no menu do clique esquerdo (slots de app e slot do Windows). Antes ele só aparecia depois de definir o atalho "Alternar saída" do slot, e quem ainda não tinha atalho não achava onde escolher quais saídas o atalho percorre. A escolha vale mesmo antes de o atalho existir, e uma nota sob a lista explica o botão e diz onde definir o atalho.

## 1.6.0

- **Atualização automática.** Uma cópia instalada procura versões novas na página de Releases do projeto (a cada 6 horas), baixa o zip do mesmo tipo da cópia (leve ou autônoma), confere o tamanho e a soma SHA-256 e se reinstala quando você não está em jogo, com um aviso antes de reiniciar. Menu do headset: **Verificar atualizações agora** e **Atualizar automaticamente** (liga/desliga). Cópias não instaladas só avisam e abrem a página de download.
- **Tema claro e escuro.** As cores dos dispositivos ganharam uma paleta própria para a barra clara (as pastéis do tema escuro quase sumiam), o texto de erro do gravador de atalhos também, e os tooltips acompanham a troca de tema do Windows sem reiniciar o widget.
- Depois de uma atualização, o widget mostra "SlotMixer atualizado" uma vez.

## 1.5.0

Primeira versão pública.

- Até 8 slots de app: saída de áudio e microfone por app, volume por rolagem, mudo, ícones por tipo de dispositivo.
- **Slot do Windows** (logo azul): padrão do sistema, volume geral e mudo geral.
- Atalhos globais por slot (alternar saída, volume +/−, mudo), com aviso na tela.
- Perfis (apps e padrão do Windows), instalador e atualizador no próprio exe, mover o widget na barra.
- O widget continua visível com os painéis de volume, rede, relógio e Iniciar abertos.
