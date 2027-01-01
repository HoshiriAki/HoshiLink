# HoshiLink · W12

Windows 11 x64

Use seu microfone Android, câmera e alto-falante no Windows via USB ou Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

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

### Método de conexão

- Android 11+ · Na depuração sem fio, escolha o pareamento por QR Code. Leia o código somente com seu próprio dispositivo.
- Indique o endereço e o código mostrados na janela de pareamento.
- Use o IP e a porta da tela principal de depuração sem fio. A porta de pareamento serve apenas para parear.
- Confira o suporte a mDNS na rede ou use o código de seis dígitos.

### Microfone

| Microfone | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Configurações avançadas

Intervalos curtos aumentam o uso da CPU e o consumo de energia. Intervalos longos atrasam a exibição e o volume. Ativar recupera os valores salvos. Desative ou reinicie para voltar aos padrões.

Desligar o ecrã / Restaurar a tela · Apagar a tela não a bloqueia. O toque continua ativo. Fique perto do aparelho.

### Sobre → Apoie o projeto

WeChat Pay · Alipay · Ko-fi → Abrir no navegador ↗
