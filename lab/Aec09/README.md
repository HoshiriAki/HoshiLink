Run on Linux with .NET 10, GCC/G++ with C++20, Python 3 and unzip from the source root.

```sh
set -e
work=$(mktemp -d)
unzip -q native/aec3.zip -d "$work"
python3 "$work/build.py" linux 4
gcc -shared -O2 -fPIC -I native lab/Aec09/sim.c -L"$work/linux" -lHoshiAEC -o "$work/sim.so"
LD_LIBRARY_PATH="$work:$work/linux" dotnet run --project lab/Aec09 -c Release
```

Exercises the shared ring and AEC3 with synthetic data, including delay, silence, discontinuity and stale feedback. Mixed signal power includes residual echo. No Android hardware or Windows scheduler is involved. To build only HoshiAEC.dll from the extracted archive use python build.py win 4 and set ZIG to the absolute path of Zig 0.14.1.
