// Some code borrowed and refactored from giuliocomi @ github: https://github.com/giuliocomi/arp-scanner

using ArpLookup;
using DotNETworkTool.Common.Config;
using DotNETworkTool.Common.NetworkModels;
using DotNETworkTool.Common.Util;
using System.Net;
using System.Text.RegularExpressions;

namespace DotNETworkTool.Common.Netscan
{
    public class ArpScan
    {
        private readonly IConsoleOutput _output;

        public ArpScan(IConsoleOutput output)
        {
            _output = output;
        }

        /// <summary>
        /// Returns a populated Host if the address answers ARP, or an empty Host (MAC == null) otherwise.
        /// </summary>
        public async Task<Host> ScanAsync(IPAddress ipAddress)
        {
            try
            {
                var mac = await Arp.LookupAsync(ipAddress);

                if (mac is not null && mac.ToString() is not "000000000000")
                {
                    var paddedMAC = PadMACString(mac.ToString());

                    return new Host()
                    {
                        IP = ipAddress.ToString(),
                        MAC = paddedMAC,
                        Vendor = GetDeviceInfoFromMac(paddedMAC)
                    };
                }
            }
            catch (Exception ex)
            {
                _output.Warning($"ARP lookup failed for {ipAddress}: {ex.Message}");
                _output.Debug(ex.ToString());
            }

            return new Host();
        }

        private static string PadMACString(string mac)
        {
            var formattedMAC = Regex.Replace(mac, ".{2}", "$0-");
            return formattedMAC.Substring(0, formattedMAC.Length - 1);
        }

        private static string GetDeviceInfoFromMac(string mac)
        {
            return ToolConfig.MAC_VENDORS.TryGetValue(mac.Substring(0, 8), out var vendor) ? vendor : "Unknown";
        }
    }
}
