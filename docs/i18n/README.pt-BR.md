# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · **Português (Brasil)** · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Use seu celular ou tablet Android como microfone, câmera ou alto-falante no Windows com um cabo USB.

**[↓ Baixar · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Esta prévia tem interface em chinês simplificado. Não é necessário instalar um APK no Android.

## Primeiros passos

1. Encerre a versão anterior pela bandeja do sistema e extraia o ZIP em uma pasta nova. Ative a depuração USB no Android, conecte um cabo de dados e autorize apenas computadores de confiança.
2. `HoshiLink.exe` → Selecione o dispositivo, o microfone padrão e o buffer de 33 ms. Teste com fones de ouvido, pare o microfone, escolha a saída e ative-o novamente.
3. Escolha o mesmo dispositivo de gravação em seu jogo ou aplicativo de chat de voz.

| HoshiLink · Saída | Entrada no jogo |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

## Perfil de voz

| Perfil de voz | RNNoise | Volume adaptativo | dB |
| --- | :---: | :---: | ---: |
| Som original | — | — | 0 |
| Chat de voz | ✓ | ✓ | 0 |
| Transmissão tranquila | ✓ | — | +9 |
| RNNoise · Redução de ruído | ✓ | — | 0 |

Teste diferentes predefinições repetindo a mesma frase. Reduza o ganho se o limitador ativar com frequência.

## Câmera

Execute o script de registro uma vez como administrador. Nas versões 0.3.3 e 0.3.4, remova primeiro o registro antigo. Mantenha o registro da versão 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Câmera → `Drivers/01-Register.cmd`

Abra o aplicativo como usuário comum, procure as câmeras, escolha a resolução e a taxa de quadros e confira a prévia. Selecione a câmera indicada abaixo.

**OBS / VTube Studio** → `scrcpy MF 5.2`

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
