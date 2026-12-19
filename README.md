# Gamepad Bridge

**[Baixar o instalador para Windows x64](https://github.com/1adalberto2/gamepad-bridge/releases/latest/download/GamepadBridge-Setup.exe)** · [Versões e SHA-256](https://github.com/1adalberto2/gamepad-bridge/releases/latest)

Transforme um joystick USB DragonRise/Microntek em um controle virtual para jogos que aceitam Xbox ou PlayStation. O aplicativo lê o controle físico pelo driver HID do Windows e permite mapear os botões, calibrar os analógicos e acompanhar os comandos em tempo real.

![Visão geral do Gamepad Bridge](GamepadBridge/docs/interface.png)

## Instalação

1. Baixe [**GamepadBridge-Setup.exe**](https://github.com/1adalberto2/gamepad-bridge/releases/latest/download/GamepadBridge-Setup.exe). O download é público e dispensa conta no GitHub.
2. Execute o instalador, leia a licença e escolha o diretório, os atalhos e as preferências. O pacote inclui o aplicativo, o .NET Desktop Runtime, SDL3 e HIDMaestro.
3. Para usar controle virtual, mantenha marcada a preparação do transporte USB/IP. Se o componente já estiver disponível, a instalação prossegue diretamente. Caso contrário, o Windows solicita autorização para instalar o transporte do HIDMaestro. Uma falha permite repetir a etapa ou usar o diagnóstico físico.
4. Abra o Gamepad Bridge. A leitura física funciona em conta padrão. Para ativar a saída virtual, abra o aplicativo como administrador.

**Requisitos:** Windows 11 x64 versão 24H2 (build 26100) ou posterior, controle físico USB identificado por VID 0079 e PID 0006. A instalação por usuário usa, por padrão, a pasta Studio em %LOCALAPPDATA%\Programs\Gamepad Bridge. O instalador funciona offline. Não é necessário instalar SDK, Visual Studio ou Git.

## Uso

- Em **Visão geral**, escolha Xbox 360, DualShock 3, DualShock 4 ou DualSense. Em **Dispositivos**, ative a saída USB/IP.
- Em **Mapeamento**, clique no comando desejado e aperte o botão físico correspondente. O layout visual DualShock 2 pode ser usado com qualquer uma das quatro saídas.
- Em **Calibração**, ajuste os limites, a inversão e a zona morta dos analógicos. Importe ou exporte o perfil em **Configurações**.
- Para sair completamente, abra o menu do ícone da bandeja e selecione **Sair**.

![Layouts disponíveis para monitoramento e captura](GamepadBridge/docs/controles.png)

## Atualização e remoção

Execute o instalador da versão nova. O identificador de instalação e o diretório padrão são estáveis. Perfil, calibração, logs e preferências ficam separados em %LOCALAPPDATA%\Gamepad Bridge. Se uma instância elevada estiver aberta e não puder ser encerrada pelo instalador, use **Sair** na bandeja e tente novamente.

Para remover, use **Configurações → Aplicativos → Aplicativos instalados → Gamepad Bridge**. A remoção interativa oferece excluir os dados locais. A remoção silenciosa preserva esses dados. O transporte USB/IP é compartilhado e permanece instalado.

## Solução de problemas

- **Controle físico ausente.** Confira o USB e o painel joy.cpl. O filtro desta versão aceita o DragonRise 0079:0006.
- **Saída virtual indisponível.** Execute novamente o instalador com a opção USB/IP marcada e abra o aplicativo como administrador. Consulte o log em Diagnóstico.
- **Dois comandos por pressão ou símbolos inesperados.** Selecione apenas o controle virtual no jogo. Confira o suporte nativo do jogo e se o Steam Input está convertendo a entrada para Xbox.
- **Limitações físicas.** Os gatilhos do controle de origem são digitais. Toque, movimento, áudio, háptica, vibração e gatilhos adaptativos não são enviados. O layout PS2 serve para mapeamento. A identidade virtual apresentada ao jogo é a saída selecionada.
- **Origem do executável.** O instalador desta versão não tem assinatura Authenticode do projeto. Confira o arquivo SHA256SUMS.txt na release e compare com Get-FileHash antes de executar.

## Desenvolvimento

Use Windows x64, PowerShell 7 e SDK .NET 10. Abra **GamepadBridge/GamepadBridge.slnx** ou execute na raiz:

~~~powershell
./GamepadBridge/scripts/build.ps1
./GamepadBridge/scripts/build-release.ps1
~~~

O primeiro script restaura as dependências, compila e executa os testes. O segundo também publica a aplicação autossuficiente, prepara o compilador Inno Setup 6.4.3 e grava o instalador, o hash e as notas em dist/. Os downloads do SDL3, HIDMaestro e Inno Setup têm versões e SHA-256 fixados nos scripts. O conteúdo do cache e os binários de distribuição ficam fora do histórico Git.

A versão é definida em GamepadBridge/Directory.Build.props. Para uma nova release, ajuste a versão e o changelog, faça o commit e publique a tag vX.Y.Z correspondente. O workflow Windows compila, testa e publica os arquivos no GitHub Releases.

[Documentação técnica e resultados dos testes](GamepadBridge/docs/TECNICO.md) · [Changelog](CHANGELOG.md) · [Licença de uso](LICENSE)
