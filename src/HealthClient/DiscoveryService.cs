using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HealthClient
{
    public static class DiscoveryService
    {
        private const int UDP_PORT = 8888;
        private const string DISCOVERY_REQUEST = "DISCOVER_HEALTH_SERVER";
        private const string DISCOVERY_RESPONSE = "HEALTH_SERVER_RESPONSE";

        public static async Task<string?> DiscoverServerIpAsync(int timeoutMs = 3000)
        {
            using UdpClient udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;
            byte[] requestBytes = Encoding.UTF8.GetBytes(DISCOVERY_REQUEST);

            var targets = new List<IPAddress>();
            targets.AddRange(LayCacDiaChiBroadcastCucBo());
            targets.Add(IPAddress.Broadcast);
            targets.Add(IPAddress.Loopback);

            foreach (IPAddress addr in targets)
            {
                try
                {
                    await udpClient.SendAsync(requestBytes, requestBytes.Length, new IPEndPoint(addr, UDP_PORT));
                }
                catch
                {
                    // Bo qua card mang ao / giao dien khong gui duoc broadcast
                }
            }

            using var cts = new CancellationTokenSource(Math.Max(200, timeoutMs));
            try
            {
                while (!cts.IsCancellationRequested)
                {
                    UdpReceiveResult result = await udpClient.ReceiveAsync(cts.Token);
                    string responseStr = Encoding.UTF8.GetString(result.Buffer);
                    if (responseStr == DISCOVERY_RESPONSE)
                    {
                        IPAddress ip = result.RemoteEndPoint.Address;
                        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }

            return null;
        }

        private static IEnumerable<IPAddress> LayCacDiaChiBroadcastCucBo()
        {
            var kq = new HashSet<IPAddress>();
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    IPInterfaceProperties props = nic.GetIPProperties();
                    foreach (UnicastIPAddressInformation uni in props.UnicastAddresses)
                    {
                        if (uni.Address.AddressFamily != AddressFamily.InterNetwork || uni.IPv4Mask is null)
                            continue;

                        byte[] ipBytes = uni.Address.GetAddressBytes();
                        byte[] maskBytes = uni.IPv4Mask.GetAddressBytes();
                        if (ipBytes.Length != 4 || maskBytes.Length != 4) continue;

                        byte[] bcastBytes = new byte[4];
                        for (int i = 0; i < 4; i++)
                            bcastBytes[i] = (byte)(ipBytes[i] | ~maskBytes[i]);

                        kq.Add(new IPAddress(bcastBytes));
                    }
                }
            }
            catch
            {
            }
            return kq;
        }
    }
}
