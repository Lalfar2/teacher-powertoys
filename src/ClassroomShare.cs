using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace TeacherPowerToys
{
    [DataContract]
    internal sealed class ClassroomSnapshot
    {
        [DataMember] public long Revision { get; set; }
        [DataMember] public GroupProfile Group { get; set; }
        [DataMember] public Student[] Students { get; set; }
        [DataMember] public LessonTask[] Tasks { get; set; }

        public static ClassroomSnapshot Capture(ClassroomStore store, long revision)
        {
            var group = store.Group;
            return new ClassroomSnapshot
            {
                Revision = revision,
                Group = new GroupProfile
                {
                    Name = group.Name, Topic = group.Topic, Style = group.Style, CustomTopic = group.CustomTopic,
                    CustomStyle = group.CustomStyle, Background = group.Background, Banner = group.Banner,
                    RatingTitle = group.RatingTitle, TasksTitle = group.TasksTitle, StyleBanner = group.StyleBanner
                },
                Students = store.Data.Students.Select(s => new Student
                {
                    Name = s.Name, Points = s.Points, Avatar = s.Avatar, Theme = s.Theme
                }).ToArray(),
                Tasks = store.OrderedTasks(true).Select(t => new LessonTask
                {
                    Title = t.Title, Description = t.Description, Points = t.Points, Picture = t.Picture
                }).ToArray()
            };
        }

        public byte[] Encode()
        {
            using (var output = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(ClassroomSnapshot)).WriteObject(output, this);
                return output.ToArray();
            }
        }

        public static ClassroomSnapshot Decode(byte[] bytes)
        {
            using (var input = new MemoryStream(bytes, false))
                return (ClassroomSnapshot)new DataContractJsonSerializer(typeof(ClassroomSnapshot)).ReadObject(input);
        }
    }

    internal sealed class ClassroomShare : IDisposable
    {
        private static readonly byte[] Unchanged = new byte[0];
        private readonly ClassroomStore store;
        private readonly TcpListener listener;
        private readonly ClassroomDiscovery discovery;
        private volatile ClassroomPairing pairing = new ClassroomPairing();
        private readonly HashSet<TcpClient> clients = new HashSet<TcpClient>();
        private readonly Dictionary<IPAddress, FailedAttempts> failures = new Dictionary<IPAddress, FailedAttempts>();
        private bool stopped;
        private volatile SnapshotFrame frame;

        private sealed class FailedAttempts
        {
            public DateTime Until;
            public int Count;
        }

        private sealed class SnapshotFrame
        {
            public readonly long Revision;
            public readonly Lazy<byte[]> Data;

            public SnapshotFrame(ClassroomSnapshot snapshot)
            {
                Revision = snapshot.Revision;
                Data = new Lazy<byte[]>(snapshot.Encode);
            }
        }

        public ClassroomShare(ClassroomStore store)
        {
            this.store = store;
            listener = new TcpListener(IPAddress.Any, 0);
            Capture();
            listener.Start(64);
            try { discovery = new ClassroomDiscovery(((IPEndPoint)listener.LocalEndpoint).Port); }
            catch { listener.Stop(); throw; }
            store.Saved += Capture;
            Task.Run((Func<Task>)AcceptAsync);
        }

        public string Code { get { return pairing.Code; } }
        public string RotateCode()
        {
            var next = new ClassroomPairing(Code);
            lock (clients)
            {
                pairing = next;
                failures.Clear();
                foreach (var client in clients) client.Close();
            }
            return next.Code;
        }

        private void Capture()
        {
            long revision = frame == null ? 1 : frame.Revision + 1;
            frame = new SnapshotFrame(ClassroomSnapshot.Capture(store, revision));
        }

        private async Task AcceptAsync()
        {
            while (true)
            {
                TcpClient client;
                try { client = await listener.AcceptTcpClientAsync().ConfigureAwait(false); }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }
                catch (SocketException) { return; }
                var source = ((IPEndPoint)client.Client.RemoteEndPoint).Address;
                client.ReceiveTimeout = 8000;
                client.SendTimeout = 8000;
                lock (clients)
                {
                    if (stopped || clients.Count >= 64)
                    {
                        client.Close();
                        continue;
                    }
                    clients.Add(client);
                }
                ThreadPool.QueueUserWorkItem(delegate { Serve(client, source); });
            }
        }

        private void Serve(TcpClient client, IPAddress source)
        {
            try
            {
                if (Blocked(source)) return;
                var currentPairing = pairing;
                using (var network = client.GetStream())
                {
                    var reader = new BinaryReader(network);
                    var writer = new BinaryWriter(network);
                    var channel = currentPairing.ServerHandshake(reader, writer);
                    var revision = ClassroomChannel.Read(reader, 8);
                    if (!ClassroomChannel.Equal(ClassroomChannel.Read(reader, 32), channel.SignRequest(revision)))
                    {
                        RegisterFailure(source, currentPairing);
                        return;
                    }
                    var current = frame;
                    var payload = BitConverter.ToInt64(revision, 0) == current.Revision ? Unchanged : current.Data.Value;
                    if (payload.Length <= ClassroomChannel.MaxPacket - 32 && currentPairing == pairing)
                        channel.WriteResponse(writer, payload);
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            catch (CryptographicException) { }
            catch (SerializationException) { }
            finally
            {
                lock (clients) clients.Remove(client);
                client.Close();
            }
        }

        private bool Blocked(IPAddress address)
        {
            lock (clients)
            {
                FailedAttempts entry;
                return failures.TryGetValue(address, out entry) && entry.Until > DateTime.UtcNow && entry.Count >= 8;
            }
        }

        private void RegisterFailure(IPAddress address, ClassroomPairing attempt)
        {
            lock (clients)
            {
                if (attempt != pairing) return;
                var now = DateTime.UtcNow;
                FailedAttempts entry;
                if (!failures.TryGetValue(address, out entry) || entry.Until <= now)
                {
                    foreach (var expired in failures.Where(x => x.Value.Until <= now).Select(x => x.Key).ToArray())
                        failures.Remove(expired);
                    failures[address] = entry = new FailedAttempts { Until = now.AddMinutes(1) };
                }
                entry.Count++;
            }
        }

        public void Dispose()
        {
            store.Saved -= Capture;
            lock (clients)
            {
                if (stopped) return;
                stopped = true;
                discovery.Dispose();
                listener.Stop();
                foreach (var client in clients) client.Close();
            }
        }

        public sealed class JoinedGroup
        {
            public IPEndPoint Address;
            public ClassroomSnapshot Snapshot;
        }

        public static async Task<JoinedGroup> JoinAsync(string code)
        {
            var candidates = ClassroomDiscovery.Find().Select(address => TryJoinAsync(address, code)).ToList();
            while (candidates.Count > 0)
            {
                var next = await Task.WhenAny(candidates).ConfigureAwait(false);
                candidates.Remove(next);
                var joined = await next.ConfigureAwait(false);
                if (joined != null) return joined;
            }
            throw new IOException();
        }

        private static async Task<JoinedGroup> TryJoinAsync(IPEndPoint address, string code)
        {
            try
            {
                var snapshot = await FetchAsync(address, code, 0).ConfigureAwait(false);
                return snapshot == null ? null : new JoinedGroup { Address = address, Snapshot = snapshot };
            }
            catch (Exception error)
            {
                if (!IsConnectionError(error)) throw;
                return null;
            }
        }

        public static bool IsConnectionError(Exception error)
        {
            return error is IOException || error is InvalidDataException || error is SocketException ||
                error is CryptographicException || error is SerializationException;
        }

        public static async Task<ClassroomSnapshot> FetchAsync(IPEndPoint address, string code, long previous)
        {
            using (var client = new TcpClient())
            {
                var connect = client.ConnectAsync(address.Address, address.Port);
                if (await Task.WhenAny(connect, Task.Delay(TimeSpan.FromSeconds(4))).ConfigureAwait(false) != connect)
                    throw new IOException();
                await connect.ConfigureAwait(false);
                client.ReceiveTimeout = 10000;
                client.SendTimeout = 10000;
                using (var network = client.GetStream())
                {
                    var reader = new BinaryReader(network);
                    var writer = new BinaryWriter(network);
                    var channel = ClassroomPairing.ClientHandshake(reader, writer, code);
                    var revision = BitConverter.GetBytes(previous);
                    writer.Write(revision);
                    writer.Write(channel.SignRequest(revision));
                    writer.Flush();
                    var payload = channel.ReadResponse(reader);
                    return payload.Length == 0 ? null : ClassroomSnapshot.Decode(payload);
                }
            }
        }
    }
}
