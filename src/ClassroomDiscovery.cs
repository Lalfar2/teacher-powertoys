using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace TeacherPowerToys
{
    internal sealed class ClassroomDiscovery : IDisposable
    {
        private const int DiscoveryPort = 49632;
        private static readonly byte[] Marker = { 0x54, 0x50, 0x54, 0x32 };
        private const int QueryLength = 20;
        private readonly UdpClient listener;
        private readonly int port;

        public ClassroomDiscovery(int port)
        {
            this.port = port;
            listener = new UdpClient(AddressFamily.InterNetwork);
            try
            {
                listener.ExclusiveAddressUse = true;
                listener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
            }
            catch
            {
                listener.Close();
                throw;
            }
            Task.Run((Func<Task>)ReplyAsync);
        }

        private async Task ReplyAsync()
        {
            try
            {
                while (true)
                {
                    var request = await listener.ReceiveAsync().ConfigureAwait(false);
                    if (request.Buffer.Length != QueryLength || !request.Buffer.Take(Marker.Length).SequenceEqual(Marker))
                        continue;
                    var reply = new byte[QueryLength + 2];
                    request.Buffer.CopyTo(reply, 0);
                    reply[QueryLength] = (byte)(port >> 8);
                    reply[QueryLength + 1] = (byte)port;
                    try { await listener.SendAsync(reply, reply.Length, request.RemoteEndPoint).ConfigureAwait(false); }
                    catch (SocketException) { }
                }
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        }

        public static List<IPEndPoint> Find()
        {
            var found = new List<IPEndPoint>();
            var query = new byte[QueryLength];
            Marker.CopyTo(query, 0);
            ClassroomChannel.Random(QueryLength - Marker.Length).CopyTo(query, Marker.Length);
            using (var client = new UdpClient(AddressFamily.InterNetwork))
            {
                client.EnableBroadcast = true;
                foreach (var target in BroadcastAddresses())
                {
                    try { client.Send(query, query.Length, new IPEndPoint(target, DiscoveryPort)); }
                    catch (SocketException) { }
                }
                var elapsed = Stopwatch.StartNew();
                while (elapsed.ElapsedMilliseconds < 800 && found.Count < 12)
                {
                    client.Client.ReceiveTimeout = Math.Max(1, 800 - (int)elapsed.ElapsedMilliseconds);
                    var source = new IPEndPoint(IPAddress.Any, 0);
                    byte[] reply;
                    try { reply = client.Receive(ref source); }
                    catch (SocketException error)
                    {
                        if (error.SocketErrorCode == SocketError.ConnectionReset) continue;
                        if (error.SocketErrorCode != SocketError.TimedOut)
                            throw;
                        break;
                    }
                    if (reply.Length != QueryLength + 2 || !reply.Take(QueryLength).SequenceEqual(query))
                        continue;
                    int port = (reply[QueryLength] << 8) | reply[QueryLength + 1];
                    if (port == 0) continue;
                    var endpoint = new IPEndPoint(source.Address, port);
                    if (!found.Contains(endpoint)) found.Add(endpoint);
                }
            }
            return found;
        }

        private static IEnumerable<IPAddress> BroadcastAddresses()
        {
            var targets = new HashSet<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up))
                {
                    foreach (var ip in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip.Address) ||
                            ip.IPv4Mask == null || IPAddress.Any.Equals(ip.IPv4Mask))
                            continue;
                        byte[] broadcast = ip.Address.GetAddressBytes();
                        byte[] mask = ip.IPv4Mask.GetAddressBytes();
                        for (int i = 0; i < broadcast.Length; i++)
                            broadcast[i] = (byte)(broadcast[i] | ~mask[i]);
                        targets.Add(new IPAddress(broadcast));
                    }
                }
            }
            catch (NetworkInformationException) { }
            return targets;
        }

        public void Dispose()
        {
            listener.Close();
        }
    }
}
