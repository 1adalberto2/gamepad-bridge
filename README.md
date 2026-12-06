# Gamepad Bridge

Diagnóstico e mapeamento para o controle USB DragonRise/Microntek (VID `0079`, PID `0006`) no Windows x64. O aplicativo lê o joystick pelo SDL3 usando a pilha de entrada do Windows e preserva o driver HID nativo.

## Uso

- Abra o atalho **Gamepad Bridge**. A janela mostra eixos, botões pressionados, POV e valores mapeados em tempo real. Os índices começam em zero. O POV usa bits hexadecimais 1 (cima), 2 (direita), 4 (baixo) e 8 (esquerda).
- Em **Mapeamento**, clique no comando do modelo escolhido e pressione o botão físico desejado. A associação é salva imediatamente. Se já estiver em uso, os dois comandos trocam de botão. Esc cancela a captura.
- Com os analógicos em repouso, clique em **Calibrar eixos**. Gire os dois analógicos até os limites e conclua. Os índices, a inversão e a zona morta também podem ser editados.
- O perfil ativo e os logs ficam em `%LOCALAPPDATA%\Gamepad Bridge`. Importe e exporte perfis JSON pela janela. Fechar a janela envia o programa para a bandeja. Use **Sair** no menu do ícone para encerrar. A inicialização na bandeja é opcional.
- Quando o controle desconecta, os valores voltam ao neutro e o app passa a procurar o dispositivo novamente. Com vários controles do mesmo VID/PID, o app abre o primeiro que o SDL listar.

## Compilar e instalar

Use Windows x64, PowerShell e o SDK .NET 10. Execute `.\build.ps1 -Publish` para compilar, rodar os testes e publicar a pasta autossuficiente `publish\`. Execute `.\install.ps1` para publicar, copiar a pasta para `%LOCALAPPDATA%\Programs\Gamepad Bridge` e criar o atalho. O script baixa SDL 3.4.22 e HIDMaestro 2.4.2 das páginas oficiais e verifica os SHA-256 fixados no build.

## Modelos de saída

Na **Visão geral**, escolha o modelo. Em **Dispositivos**, ative a saída virtual. A criação exige o transporte USB/IP instalado e execução como administrador. A preferência fica em `output-model.txt`, separada do JSON de mapeamento. Os quatro comandos de face mantêm as posições sul, leste, oeste e norte. O mesmo botão físico associado a A no Xbox passa a representar cruz no PlayStation.

| Modelo | Perfil HIDMaestro 2.4.2 | VID:PID |
|---|---|---|
| Xbox 360 | `xbox-360-wired` | 045E:028E |
| DualShock 4 v2 | `dualshock-4-v2` | 054C:09CC |
| DualSense | `dualsense` | 054C:0CE6 |

A troca envia o estado neutro, libera o dispositivo anterior e cria a saída selecionada. A reconexão reutiliza o modelo escolhido e a entrada SDL continua filtrada pelo VID/PID físico. O bridge envia botões, POV, sticks e gatilhos. LT/RT físicos são digitais. Sensores de movimento, toque, áudio, háptica, gatilhos adaptativos e retorno de vibração não são funcionalidades oferecidas pelo bridge.

Os símbolos dependem do suporte nativo e das configurações de cada jogo. Para testar PlayStation nativo, selecione só a saída Sony no jogo e confira se o Steam Input está fazendo outra conversão para Xbox. O Xbox 360 atende jogos exclusivos de XInput.

**Expansão futura.** A ferramenta oficial da versão 2.4.2 resolve `dualshock-3` e `xbox-series-xs` em USB/IP. Ativá-los requer validar a criação, os relatórios de entrada, a identificação em jogos e o layout específico. Esses dois modelos não aparecem no seletor desta versão.

## Validação

- Os testes xUnit usam dados simulados para escala, zona morta, inversão, botão/gatilho/POV, neutralização e perfil JSON.
- No Windows x64, o executável abriu o controle físico `0079:0006` e leu 4 eixos, 12 botões e 1 POV em repouso. O Windows informa revisão USB `0107`; o SDL nesta máquina devolveu zero para a versão.
- Para repetir a leitura física, rode `Start-Process .\publish\GamepadBridge.exe -ArgumentList '--probe probe.json' -Wait -PassThru`. A sondagem grava cerca de dois segundos de amostras, o último estado e a quantidade de estados distintos.
- Em teste real via USB/IP, a sequência Xbox 360 → DualShock 4 → DualSense → Xbox 360 criou e removeu cada dispositivo. O Windows informou os respectivos VID/PID com status OK e o log da Steam registrou Xbox 360 Controller, PS4 Controller e DualSense Wireless Controller. Os testes xUnit verificam a codificação de estados mapeados e neutros nos três perfis oficiais. Testes exaustivos de desconexão física e recursos específicos de cada jogo continuam pendentes.

- Red Dead Redemption 2 foi iniciado com a saída DualShock 4 e a entrada USB física. O usuário confirmou cruz e círculo no menu de pausa. O DualSense foi reconhecido pelo Windows e pela Steam, e aguarda validação de símbolos em jogo.

## Dependências

- [SDL3](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22), licença zlib.
- [HIDMaestro](https://github.com/hifihedgehog/HIDMaestro/releases/tag/v2.4.2), licença MIT. A publicação inclui a licença e o aviso oficial dos componentes de terceiros, incluindo usbip-win2.
- [.NET](https://github.com/dotnet/runtime), [WinForms](https://github.com/dotnet/winforms) e [xUnit](https://github.com/xunit/xunit).
- [Assinatura e transporte do HIDMaestro](https://hidmaestro.org/docs/reference/driver-install-and-signing/) e [fim de vida do ViGEmBus](https://docs.nefarius.at/projects/ViGEm/End-of-Life/).
