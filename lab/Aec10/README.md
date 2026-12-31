Build the Linux library following lab/Aec09/README.md, then run in the same shell with NumPy and SciPy installed.

```sh
HOSHI_NEAR=0 python3 lab/Aec10/check.py "$work/linux/libHoshiAEC.so"
HOSHI_NEAR=1 python3 lab/Aec10/check.py "$work/linux/libHoshiAEC.so"
```

Each case uses a fresh engine. Reference starts 20 ms ahead of capture. The 5–13 s window is aligned by cross correlation, then projected onto the known synthetic near source. Weak blocks are 20 ms windows with source RMS above 200 counts and projection gain below 0.35. Coherent leak measures only the residual component projected on the known echo, not total leakage. Far-only measurements use seconds 2–5 and 14–15. Ignore echo metrics for the no-acoustic-echo case. This isolates DSP and excludes transport and subsequent RNNoise. No real speech, music or hardware. Compare standard.txt and music.txt.
