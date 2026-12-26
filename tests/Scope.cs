var count=0;
foreach (var direction in new[]{"forward","reverse"})
foreach (var module in new[]{"camera","speaker","display"})
foreach (var generation in new[]{41,42,43})
foreach (var key in new[]{"a","b"})
foreach (var target in new[]{"x","y"})
foreach (var device in new[]{"one","two"}){
    var lease=new Lease("one",42,module,direction,"a","x");
    var match=Devices.Owns(lease,generation,$"external c d\n{device} {key} {target}\n");
    // Reverse listings are scoped by -s, first column is the transport label.
    if(match!=(generation==42 && key=="a" && target=="x" && (device=="one"||direction=="reverse")))
        throw new Exception("scope mismatch");
    count++;
}
Console.WriteLine($"PASS {count} exact-match ownership checks");
