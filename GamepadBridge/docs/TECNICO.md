# Gamepad Bridge

Diagnóstico e mapeamento para o controle USB DragonRise/Microntek (VID `0079`, PID `0006`) no Windows x64. O aplicativo lê o joystick pelo SDL3 usando a pilha de entrada do Windows e preserva o driver HID nativo.

## Uso

- Abra o atalho **Gamepad Bridge**. A janela mostra eixos, botões pressionados, POV e valores mapeados em tempo real. Os índices começam em zero. O POV usa bits hexadecimais 1 (cima), 2 (direita), 4 (baixo) e 8 (esquerda).
- Em **Mapeamento**, clique no comando do modelo escolhido e pressione o botão físico desejado. A associação é salva imediatamente. Se já estiver em uso, os dois comandos trocam de botão. Esc cancela a captura.
- Com os analógicos em repouso, clique em **Calibrar eixos**. Gire os dois analógicos até os limites e conclua. Os índices, a inversão e a zona morta também podem ser editados.
- O perfil ativo e os logs ficam em `%LOCALAPPDATA%\Gamepad Bridge`. Importe e exporte perfis JSON pela janela. Fechar a janela envia o programa para a bandeja. Use **Sair** no menu do ícone para encerrar. A inicialização na bandeja é opcional.
- Quando o controle desconecta, os valores voltam ao neutro e o app passa a procurar o dispositivo novamente. Com vários controles do mesmo VID/PID, o app abre o primeiro que o SDL listar.

## Compilar e instalar

Os comandos de desenvolvimento e empacotamento estão no [README](../../README.md#desenvolvimento). A solução agrupa os projetos em src/ e tests/. Os perfis virtuais oficiais fazem parte do SDK HIDMaestro. Os perfis JSON do usuário são gravados fora da instalação.

## Modelos de saída

Na **Visão geral**, escolha o modelo. Em **Dispositivos**, ative a saída virtual. A criação exige o transporte USB/IP instalado e execução como administrador. A preferência fica em `output-model.txt`, separada do JSON de mapeamento. Os quatro comandos de face mantêm as posições sul, leste, oeste e norte. O mesmo botão físico associado a A no Xbox passa a representar cruz no PlayStation.

| Modelo | Perfil HIDMaestro 2.4.2 | VID:PID |
|---|---|---|
| Xbox 360 | `xbox-360-wired` | 045E:028E |
| DualShock 3 | `dualshock-3` | 054C:0268 |
| DualShock 4 v2 | `dualshock-4-v2` | 054C:09CC |
| DualSense | `dualsense` | 054C:0CE6 |

A troca envia o estado neutro, libera o dispositivo anterior e cria a saída selecionada. A reconexão reutiliza o modelo escolhido e a entrada SDL continua filtrada pelo VID/PID físico. O bridge envia botões, POV, sticks e gatilhos. LT/RT físicos são digitais. Sensores de movimento, toque, áudio, háptica, gatilhos adaptativos e retorno de vibração não são funcionalidades oferecidas pelo bridge.

Os símbolos dependem do suporte nativo e das configurações de cada jogo. Para testar PlayStation nativo, selecione só a saída Sony no jogo e confira se o Steam Input está fazendo outra conversão para Xbox. O Xbox 360 atende jogos exclusivos de XInput.

**Layout físico DualShock 2.** Na Visão geral, ative o layout PS2 e escolha separadamente a saída que o Windows deve receber. A tabela de mapeamento indica o destino de cada comando quando os nomes diferem. O layout visual fica salvo em `visual-layout.txt`. O catálogo 2.4.2 oferece um HID genérico (`joypad-generic-hid`) e permite descritores personalizados, mas nenhum perfil identificado como DualShock 2. Um adaptador USB genérico expõe sua própria identidade. A versão atual oferece o layout PS2 com encaminhamento para uma das quatro saídas reais.

**Ilustrações.** Os quatro arquivos em `GamepadBridge/src/GamepadBridge/Controllers` são renders gerados para este projeto com fundo transparente, orientados pelas referências visuais do usuário. As fotografias anexadas não foram copiadas para esses arquivos. Marcas e nomes identificam os respectivos modelos. A imagem Xbox preexistente veio do usuário e sua licença para redistribuição comercial não foi comprovada. Os analógicos, botões, gatilhos e direcional recebem camadas de feedback em coordenadas proporcionais. LEDs impressos na ilustração não indicam estado de bateria ou jogador.

**Limites.** O PS2 usa o layout visual, o PS3 usa o perfil USB SIXAXIS de 49 bytes e depende de suporte do jogo a esse dispositivo. No DS4 e no DualSense o touchpad é apenas visível; microfone, movimento, pressão variável dos botões PS2/PS3 e gatilhos adaptativos não são produzidos pela entrada física atual. Xbox Series permanece uma possibilidade futura.

## Validação

- Os testes xUnit usam dados simulados para escala, zona morta, inversão, botão/gatilho/POV, neutralização e perfil JSON.
- No Windows x64, o executável abriu o controle físico `0079:0006` e leu 4 eixos, 12 botões e 1 POV em repouso. O Windows informa revisão USB `0107`; o SDL nesta máquina devolveu zero para a versão.
- Para repetir a leitura física, rode `Start-Process .\publish\GamepadBridge.exe -ArgumentList '--probe probe.json' -Wait -PassThru`. A sondagem grava cerca de dois segundos de amostras, o último estado e a quantidade de estados distintos.
- Em teste real via USB/IP, a sequência Xbox 360 → DualShock 4 → DualSense → Xbox 360 criou e removeu cada dispositivo. O Windows informou os respectivos VID/PID com status OK e o log da Steam registrou Xbox 360 Controller, PS4 Controller e DualSense Wireless Controller. Os testes xUnit verificam a codificação de estados mapeados e neutros nos quatro perfis oficiais. Testes exaustivos de desconexão física e recursos específicos de cada jogo continuam pendentes.

- Red Dead Redemption 2 foi iniciado com a saída DualShock 4 e a entrada USB física. O usuário confirmou cruz e círculo no menu de pausa. O DualSense foi reconhecido pelo Windows e pela Steam, e aguarda validação de símbolos em jogo.

- Na revisão visual, 144 verificações simuladas exercitaram os 12 botões dos quatro layouts PlayStation em três tamanhos. O teste automatizado da cruz compara quadros em repouso, acionados e liberados com imagens a 96, 120, 144 e 192 DPI. Os valores são escalas de teste, sem mudança de resolução física do monitor.
- Para o PS3, foram confirmados o perfil oficial, a seleção USB/IP e a codificação em testes automatizados. O reconhecimento em jogo depende de validação individual.

## Dependências

- [SDL3](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22), licença zlib.
- [HIDMaestro](https://github.com/hifihedgehog/HIDMaestro/releases/tag/v2.4.2), licença MIT. A publicação inclui a licença e o aviso oficial dos componentes de terceiros, incluindo usbip-win2.
- [.NET](https://github.com/dotnet/runtime), [WinForms](https://github.com/dotnet/winforms) e [xUnit](https://github.com/xunit/xunit).
- [Assinatura e transporte do HIDMaestro](https://hidmaestro.org/docs/reference/driver-install-and-signing/) e [fim de vida do ViGEmBus](https://docs.nefarius.at/projects/ViGEm/End-of-Life/).

## Validação do instalador 1.0.0

O build Release passou em 17 testes e gerou o instalador com Inno Setup. Neste Windows, o pacote foi instalado duas vezes em um diretório de teste, reconheceu o USB/IP existente e foi desinstalado silenciosamente. Depois atualizou a instalação de uso diário, criou atalhos e registrou o desinstalador em Aplicativos instalados. Os hashes do JSON de mapeamento, do modelo de saída e do layout visual permaneceram iguais. O executável instalado leu 4 eixos, 12 botões e 1 POV do Microntek USB Joystick. A janela e os recursos gráficos foram renderizados após a reorganização.

O teste usou um Windows que já tinha o transporte. A instalação inicial do driver em um Windows limpo, reinicialização pendente e recuperação após interrupção do sistema não foram exercitadas nesta rodada. Os resultados de virtualização anteriores estão na seção Validação.
Em teste elevado com as bibliotecas da instalação 1.0.0, o Windows enumerou Xbox 360, DualShock 3, DualShock 4 e DualSense. Cada controle recebeu um estado neutro e foi removido antes do próximo. Esse teste verifica a enumeração e o ciclo de vida, sem avaliar compatibilidade em jogos.
