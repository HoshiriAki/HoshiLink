# Third-party inventory · P04

HoshiLink's original sources use Apache-2.0. The repository does not ship the third-party runtime files. The 0.3.0 portable preview includes Notices and the application source. The library source ZIP on the same release contains the upstream archives including scrcpy app/deps build scripts. The Android receiver includes the original scrcpy server DEX as classes2.dex for shell compatibility.

- [scrcpy 5.2](https://github.com/Genymobile/scrcpy/releases/tag/v5.2), Genymobile and contributors, Apache-2.0. Original Android server, patched Windows client. The edits to options.h, cli.c, scrcpy.c, adb/adb_tunnel.c, server.c, audio_player.c, audio_regulator.c and audio_regulator.h are specified in native/patch.py. The bridge, camera, frame header, pattern, probe, config and registration helpers derive from the MF52 RC02 experiment. We changed session control, frame ownership, shutdown and tests. The original Windows registration identity is retained.
- [VCamSample](https://github.com/smourier/VCamSample), Simon Mourier, MIT, camera implementation reference. Retain its license in the evaluation archive. IMFAttributes forwarding declarations are generated locally from Zig's bundled MinGW headers. Generated headers are excluded from Git.
- DLLs from scrcpy's Windows x64 archive include [FFmpeg 9.1](https://ffmpeg.org/releases/ffmpeg-9.1.tar.xz) (LGPL-2.1-or-later, avcodec, avformat, avutil, swresample), [dav1d 1.5.5](https://code.videolan.org/videolan/dav1d/-/tree/1.5.5) (BSD) and [SDL 3.4.22](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) (zlib). No local changes to those binaries. See [upstream builds](https://github.com/Genymobile/scrcpy/tree/v5.2/app/deps). DLLs can be replaced alongside scrcpy-mf.exe with ABI-compatible builds. The integrity check will flag changes. No libusb in the kit.
- ADB and its two companion DLLs come from the same scrcpy archive. See PlatformTools.txt. .NET runtime 10.0.16 and Windows App SDK runtime 1.8.260921001 carry their own license and notices. Build tools include Zig 0.14.1 with MinGW and the .NET 10 SDK.
- The release checks ADB and its two DLLs byte-for-byte against the pinned platform-tools 37.0.4 and includes the original NOTICE. No entire Android SDK, Steam or VB-CABLE driver is redistributed in this preview. Review applicable runtime and codec terms before further redistribution. See [P01](docs/P01.md).

## Optional independent driver archive

[VB-CABLE](https://vb-audio.com/Cable/) by Vincent Burel (www.vb-cable.com) is third-party donationware. Contributions are welcome. The hardware kit may carry the **unaltered** VBCABLE_Driver_Pack46.zip separately under Drivers. Its readme.txt governs use and permits redistribution as is. The installer is not integrated or automatically invoked. No VB-CABLE binary is part of the Apache-licensed source. Check the vendor's licensing terms for professional or multi-PC use.

[Original archive](https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip) SHA-256 `bc44e8974191a5a2427d6c979e2dab08dbb09925f3f435dfa2f0ba3e45b6eb90`.

## Audio interoperability research (0.2.3)

[Apollo microphone fork](https://github.com/logabell/apollo-microphone/tree/997940627f8942f8091610280ceffead55bbf0ce) was studied as an interoperability reference (GPLv3 license text). No Apollo source, libraries, binaries or Valve drivers are shipped. Steam Streaming Microphone is an optional, separately installed endpoint. See the [audit](docs/AudioBackends.md).

## RNNoise

Microphone processing optionally uses [Xiph RNNoise v0.1](https://github.com/xiph/rnnoise/tree/cdf196b1e9de2f8ff1003328ebf9a4316477429d) under the BSD 3-Clause license. The build compiles upstream C sources including embedded model weights into scrcpy-mf, checking inputs against contracts/rnnoise.json. See RNNoise.txt for upstream copyright and terms and rnnoise-0.1.tar.gz in the matching library source download. Stream adaptation and controls are separate HoshiLink code.

## A04 voice processor

Both the Windows microphone worker and the standalone Mic Lab engine compile the same pinned RNNoise 0.1 sources. No new model or driver is included. The application ships Notices/RNNoise.txt and Notices/RNNoise-Files.txt. Mic Lab ships the same pair under Licenses. The latter enumerates every hashed input, including the compiled-in rnn_data.c weights, and preserves original per-file copyright, redistribution terms and disclaimers including the Octasic, CSIRO and KISS FFT notices. See tools/voice_notices.py and contracts/rnnoise.json. The corresponding RNNoise upstream archive is included in the library-sources ZIP on this release.

## W11

- QRCoder 1.6.0 generates wireless pairing codes offline. [MIT notice](packaging/notices/QRCoder.txt).
- WebRTC AEC3 and the stereo bridge build from [bundled sources](native/aec3.zip). [Attribution and license](packaging/notices/WebRTC-AEC3.txt).
- WiX is a build tool. The MSI does not install WiX or virtual audio drivers.

## W13 · Optional USB microphone

- [usbip-win2 v.0.9.8.1](https://github.com/vadimgrn/usbip-win2/releases/tag/v.0.9.8.1), BSD-2-Clause. The private Windows kit carries the original x64 installer with its own installation, notices and uninstall lifecycle. See Notices/usbip-win2.txt and Docs/W13.md. The HoshiLink program communicates via the installed CLI and USB/IP.
- [Foundation Sunshine](https://github.com/AlkaidLab/foundation-sunshine/tree/9a0d031057af9fb08e48ed6a71e7f3c5f4b7d83e) was studied for interoperability and scheduling. No Sunshine sources, identifiers or binaries are packaged.
