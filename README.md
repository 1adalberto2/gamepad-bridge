# Gamepad Bridge

Diagnóstico e mapeamento para o controle USB DragonRise/Microntek (VID `0079`, PID `0006`) no Windows x64. O aplicativo lê o joystick pelo SDL3 usando a pilha de entrada do Windows e preserva o driver HID nativo.

## Uso

- Abra o atalho **Gamepad Bridge**. A janela mostra eixos, botões pressionados, POV e valores mapeados em tempo real. Os índices começam em zero. O POV usa bits hexadecimais 1 (cima), 2 (direita), 4 (baixo) e 8 (esquerda).
- Para mapear um botão, selecione a linha, clique em **Capturar botão**, pressione o botão físico e salve o perfil. Use `-1` para deixar um botão sem associação. LT e RT são digitais neste controle. Confira o perfil inicial porque a ordem varia entre modelos.
- Com os analógicos em repouso, clique em **Calibrar eixos**. Gire os dois analógicos até os limites e conclua. Os índices, a inversão e a zona morta também podem ser editados.
- O perfil ativo e os logs ficam em `%LOCALAPPDATA%\Gamepad Bridge`. Importe e exporte perfis JSON pela janela. Fechar a janela envia o programa para a bandeja. Use **Sair** no menu do ícone para encerrar. A inicialização na bandeja é opcional.
- Quando o controle desconecta, os valores voltam ao neutro e o app passa a procurar o dispositivo novamente. Com vários controles do mesmo VID/PID, o app abre o primeiro que o SDL listar.

## Compilar e instalar

Use Windows x64, PowerShell e o SDK .NET 10. Execute `.\build.ps1 -Publish` para compilar, rodar os testes e publicar a pasta autossuficiente `publish\`. Execute `.\install.ps1` para publicar, copiar a pasta para `%LOCALAPPDATA%\Programs\Gamepad Bridge` e criar o atalho. O script baixa SDL 3.4.22 e HIDMaestro 2.4.2 das páginas oficiais e verifica os SHA-256 fixados no build.

## Saída Xbox 360 experimental

O adaptador usa o perfil `xbox-360-wired` do HIDMaestro 2.4.2 com USB/IP explícito. A opção fica desligada por padrão e exige um transporte USB/IP já disponível, além das permissões necessárias para criar o dispositivo. O app evita o backend UMDF2 com certificado autoassinado. ViGEmBus foi avaliado e está em fim de vida. A leitura nativa funciona em conta padrão com o SDL3. HidSharp não foi necessário.

Marque **Saída Xbox 360 (USB/IP)** para ativá-la na sessão atual. O app neutraliza e remove o controle virtual ao desligar a saída ou perder a entrada USB. Ao reconectar com a opção ativa, solicita um novo controle virtual. O filtro VID/PID evita realimentar a saída como entrada do bridge.

Para evitar comandos duplicados em jogos que aceitam HID/DirectInput e XInput, selecione apenas o Xbox virtual no jogo e desative outras camadas de conversão daquele jogo. O HID físico permanece visível. Se o jogo aceita o DragonRise diretamente, use-o com a saída virtual desligada.

## Validação

- Os testes xUnit usam dados simulados para escala, zona morta, inversão, botão/gatilho/POV, neutralização e perfil JSON.
- No Windows x64, o executável abriu o controle físico `0079:0006` e leu 4 eixos, 12 botões e 1 POV em repouso. O Windows informa revisão USB `0107`; o SDL nesta máquina devolveu zero para a versão.
- Para repetir a leitura física, rode `Start-Process .\publish\GamepadBridge.exe -ArgumentList '--probe probe.json' -Wait -PassThru`. A sondagem grava cerca de dois segundos de amostras, o último estado e a quantidade de estados distintos.
- Os testes físicos de movimento e reconexão continuam pendentes, assim como a confirmação da saída XInput em um jogo. O ambiente de desenvolvimento não tinha o transporte USB/IP do HIDMaestro.

## Dependências

- [SDL3](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22), licença zlib.
- [HIDMaestro](https://github.com/hifihedgehog/HIDMaestro/releases/tag/v2.4.2), licença MIT. A publicação inclui a licença e o aviso oficial dos componentes de terceiros, incluindo usbip-win2.
- [.NET](https://github.com/dotnet/runtime), [WinForms](https://github.com/dotnet/winforms) e [xUnit](https://github.com/xunit/xunit).
- [Assinatura e transporte do HIDMaestro](https://hidmaestro.org/docs/reference/driver-install-and-signing/) e [fim de vida do ViGEmBus](https://docs.nefarius.at/projects/ViGEm/End-of-Life/).
