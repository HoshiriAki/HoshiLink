#!/bin/bash
# Run after tools/build.sh on Linux. The dependencies remain in the ignored native tree.
set -eu
cd "$(dirname "$0")/../native"
make -s -C ffmpeg-9.1 -j4 libswresample/libswresample.a libavutil/libavutil.a >&2
s=scrcpy-5.2/app/src
gcc -O2 -I. -I"$s" -Iffmpeg-9.1 -ISDL-release-3.4.22/include -DSC_LOG_H \
 '-DLOG_OOM()=abort()' '-DLOGE(...)=abort()' '-DLOGW(...)=abort()' '-DLOGV(...)=((void)0)' '-DLOGD(...)=((void)0)' \
 ../tests/clock.c "$s/audio_regulator.c" "$s"/util/{audiobuf,average,memory}.c \
 ffmpeg-9.1/libswresample/libswresample.a ffmpeg-9.1/libavutil/libavutil.a -lm -pthread -o obj/clock
echo target_ms,jitter_ms,queue_p50_ms,queue_p95_ms,fill_frames,skip_frames
for ms in 12 $(python -c 'import json;print(*json.load(open("../contracts/session.json"))["buffers"])'); do
 for j in 0 4 12; do obj/clock "$ms" "$j"; done
done
