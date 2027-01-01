# HoshiLink · W12

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · **Português (Brasil)** · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Use seu microfone Android, câmera e alto-falante no Windows via USB ou Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Guia rápido](../../docs/guides/pt-BR.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Feche a versão antiga e desinstale o MSI por usuário. Instale o MSI para todos ou extraia o ZIP inteiro e execute HoshiLink.exe. Os drivers de áudio virtual são separados.

**MSI** · Câmera → Registrar câmera virtual / Remover câmera virtual · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Somente para testes em ambiente isolado. O MSI e o ZIP não incluem o driver sem assinatura. No dia a dia, use Steam ou VB-CABLE.

## Dispositivos e visão geral · USB / Wi-Fi

Desbloqueie o Android e confira a impressão digital da chave de depuração USB. Solicite a autorização de novo se necessário. No Android 11 ou superior, leia o QR na mesma rede local confiável. Ao reativar a depuração sem fio, o mDNS pode localizar o novo IP e a porta.

**Adicionar dispositivo sem fio → Parear por QR Code → Mostrar QR Code** · Tentar autorização USB de novo

A busca é pausada ao selecionar um dispositivo. O último dispositivo tem prioridade na reconexão.

## Microfone + Câmera + Alto-falante

1. **Microfone** · Confira o nível, pare a captura e escolha Steam ou VB-CABLE. Selecione a entrada correspondente no jogo.
2. **Câmera** · Câmera → Registrar câmera virtual (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **Alto-falante** · Abaixe o volume. A saída somente remota silencia o PC temporariamente. Para usar os três canais juntos, desligue o monitoramento local e use um microfone virtual.

## Cancelamento de eco · WebRTC AEC3

Para músicas do PC, use a mesma conexão nos dois sentidos. Teste a prioridade de voz com som original e confira a sincronização do AEC3. Músicas tocadas diretamente no Android não fornecem sinal de referência.

- **AAudio / AudioRecord** → Automático / PC · WebRTC AEC3 / PC · ♫ Prioridade de voz (AEC3) + Som original
- **AudioRecord** → Android
- **WAV** · A gravação em bruto ignora o cancelamento do eco.

## Configurações · WinUI 3

- Aparência → Idioma da interface · Encerre o aplicativo e abra-o novamente para alterar o idioma.
- Tema · Fundo da janela · Ícone da bandeja · SVG / DPI · Transições da página
- Iniciar e fechar → Ao fechar a janela → Sempre perguntar / Minimizar na bandeja / Sair
- Configurações avançadas → Mostrar guias de disposição · Novo tempo de vida do código QR
- Dispositivos e monitorização → Intervalo de atualização da visão geral

Restaure a janela pela bandeja. Após uma desconexão, o último dispositivo tem prioridade. Reinicie as sessões interrompidas.

## Diagnóstico e ferramentas

Monitor em tempo real → Mic.Aec / Clock / Power · Diagnósticos Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [W12](../../packaging/W12.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Perfil de voz

| Perfil de voz | RNNoise | Volume adaptativo | dB |
| --- | :---: | :---: | ---: |
| Som original | — | — | 0 |
| Chat de voz | ✓ | ✓ | 0 |
| Transmissão tranquila | ✓ | — | +9 |
| RNNoise · Redução de ruído | ✓ | — | 0 |

Teste diferentes predefinições repetindo a mesma frase. Reduza o ganho se o limitador ativar com frequência.


## Alto-falante

Abaixe o volume antes de selecionar o dispositivo de reprodução do Windows. A saída exclusiva pelo Android silencia o PC temporariamente.

## Resolução de Problemas

- **48 kHz** · Verifique se ambas as extremidades do cabo de áudio virtual usam som estéreo na mesma taxa de amostragem.
- **AAudio · Android 12+ ARM64** · Para interrupções quando a tela estiver desligada, tente o método de gravação experimental.
- **33 ms** · O alvo do buffer não mede a latência total.
- Remover identificadores do dispositivo, caminhos locais, gravações e vídeo antes de compartilhar diagnósticos.

## Ferramentas opcionais e downloads

O arquivo principal inclui código fonte e avisos de licença.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Créditos e licença

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Apoie o projeto

As doações são opcionais. Todos os recursos são gratuitos.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Abrir no navegador ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
