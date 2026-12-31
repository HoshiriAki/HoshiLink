// SPDX-License-Identifier: Apache-2.0
using System.Text.Json;
using System.Text.RegularExpressions;
static class AndroidRead {
    // No caller-provided shell fragments. One bounded request per explicit read.
    static readonly (string Name,string Query)[] fields=[
        ("android","getprop ro.build.version.release"),("sdk","getprop ro.build.version.sdk"),
        ("patch","getprop ro.build.version.security_patch"),("abi","getprop ro.product.cpu.abi"),
        ("usb","getprop sys.usb.state"),("boot","getprop sys.boot_completed"),
        ("adb","settings get global adb_enabled"),("wifiAdb","settings get global adb_wifi_enabled"),
        ("lockUsb","settings get secure block_usb_lock"),("powerSave","settings get global low_power"),
        ("screen","wm size | tail -1"),("density","wm density | tail -1"),
        ("battery","dumpsys battery | grep -E '^[ ]*(level|temperature|voltage|status|health):'"),
        ("memory","grep -E '^(MemTotal|MemAvailable):' /proc/meminfo"),
        ("uptime","cut -d' ' -f1 /proc/uptime"),
        ("load","cut -d' ' -f1-3 /proc/loadavg"),
        ("secureAdb","getprop ro.adb.secure"),("dev","settings get global development_settings_enabled"),
        ("storageKB","df -k /data | tail -1 | tr -s ' ' | cut -d' ' -f2-4"),
        ("peakHz","settings get system peak_refresh_rate"),("minHz","settings get system min_refresh_rate"),
        ("lowLatency","pm has-feature android.hardware.audio.low_latency"),
        ("proAudio","pm has-feature android.hardware.audio.pro"),
        ("usbSpeed","cat /sys/class/udc/*/current_speed | head -1"),
        ("rotation","settings get system user_rotation"),("autoRotate","settings get system accelerometer_rotation")
    ];
    public static async Task<string> Snapshot(string serial){
        string script=string.Join("; ",fields.Select(x=>$"echo @HL@; ({x.Query}) 2>/dev/null"))+"; echo @HL@";
        var parts=(await Devices.Adb("-s",serial,"shell",script)).Split("@HL@");
        if(parts.Length!=fields.Length+2)throw new IOException();
        var results=new Dictionary<string,string?>();
        for(int i=0;i<fields.Length;i++){
            string value=Regex.Replace(parts[i+1].Trim(),@"\s+"," ");
            results[fields[i].Name]=value is "" or "null"||value.Length>192||!Regex.IsMatch(value,@"^[a-zA-Z0-9 .,:_+/()-]+$")?null:value;
        }
        return JsonSerializer.Serialize(new{schema="HoshiLink.android.v1",utc=DateTime.UtcNow,fields=results});
    }
}
