# AutoTalk LoL

[Read in English](README.md)

Utilitário portátil para Windows 10 e 11. Ele analisa o áudio do microfone localmente e usa a entrada de teclado do Windows para segurar a tecla de **pressionar para falar**. O app não grava nem envia áudio.

## Download oficial para Windows

**O Gumroad é o único canal oficial para baixar o ZIP com o `AutoTalkLoL.exe`.** [Baixe o AutoTalk LoL no Gumroad](https://luizfsm.gumroad.com/l/jvcmye). Digite **$0** para baixar de graça ou escolha um valor se quiser apoiar o projeto.

Este repositório do GitHub hospeda o código-fonte. Executáveis oferecidos em forks ou em outros sites são downloads de terceiros, mesmo quando usam o nome AutoTalk LoL.

## Como usar

1. Extraia o ZIP e abra `AutoTalkLoL.exe`. Selecione o microfone que você usa no LoL ou mantenha **Padrão do Windows**.
2. Mantenha `C` se for o atalho configurado para o chat de voz em equipe no LoL. Se você usa outro, clique na tecla atual no app e pressione a mesma tecla do jogo.
3. Clique em **Testar microfone**, aguarde a calibração e fale. O teste mostra quando a janela recebe o pressionamento e quando recebe a soltura. Se o indicador disparar com ruídos, reduza a sensibilidade. Se demorar para abrir ou ignorar sua fala, aumente a sensibilidade. Ajuste o tempo para soltar se o áudio fechar nas pausas entre as palavras.
4. Clique em **Ativar no LoL**, minimize a janela e volte ao jogo. O app só pressiona a tecla quando o cliente do LoL ou a partida está em primeiro plano. Para pausar ou sair, use o ícone na bandeja do Windows.

O detector usa intensidade nas frequências da fala. Sons fortes, como outra pessoa no ambiente ou áudio nas caixas, podem ativar a tecla. A rapidez com que o jogo começa a transmitir depende do chat do LoL e o início de uma frase pode ser cortado.

A Riot não lista este app como aprovado. Seu cliente do LoL precisa aceitar eventos de teclado gerados pelo Windows. [Política da Riot para aplicativos de terceiros](https://support.riotgames.com/en-us/riot/events/third-party-applications).

**Tempo para soltar a tecla.** O padrão de 400 ms espera 0,4 segundo de silêncio antes de soltar. Voltar a falar nesse intervalo reinicia a espera e mantém a tecla pressionada.

## Atalho para streamers (versão 1.1.0 ou posterior)

Clique em **Escolher tecla**, ao lado de **Atalho global para mutar**, e pressione uma tecla, como **F8**, ou uma combinação, como **Ctrl+R**, **Alt+R** ou **Ctrl+Alt+R**. A tecla continua chegando ao app em foco, então você pode digitar normalmente. Escolha uma tecla principal diferente da tecla de voz do LoL. Durante a configuração, Backspace remove o atalho e Esc cancela a mudança.

Pressione a tecla escolhida para mutar o AutoTalk, mesmo com o app na bandeja. Se ele estiver segurando a tecla de voz do LoL, solta na hora. Seu microfone continua disponível no OBS e nos outros aplicativos. Pressione a mesma tecla para voltar à ativação por voz. Também dá para mutar e desmutar pela janela ou pelo menu da bandeja.

## Teste no LoL

O funcionamento foi confirmado na seleção de campeões e dentro de uma partida em um PC com Windows. O microfone abriu ao falar e fechou depois da pausa.

A Riot recomenda usar o [PBE](https://www.riotgames.com/en/DevRel/vanguard-faq) para testar a compatibilidade com o Vanguard. Em uma seleção de campeões em que o chat de equipe esteja disponível, confirme primeiro que o indicador de voz reage quando você segura a tecla manualmente. Depois ative o AutoTalk LoL, volte ao jogo, fale sem tocar na tecla e veja se o mesmo indicador abre e fecha. Se aparecer um alerta do Vanguard, feche o aplicativo pelo ícone na bandeja e anote o código ou a mensagem.

## Compilar o código-fonte

Em um PowerShell, rode `.\Compilar.ps1` na pasta extraída. O script usa o compilador C# do .NET Framework presente no Windows. O executável fica na mesma pasta.

## Como contribuir

Use a aba **Issues** para relatar problemas ou sugerir melhorias. Para enviar uma mudança, faça um fork, crie uma branch, compile com `./Compilar.ps1` e abra um pull request contando o que mudou e como você testou.

O código-fonte está disponível sob a [licença MIT](LICENSE).
