using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace TeacherPowerToys
{
    // SRP-6a key agreement, using the RFC 5054 Appendix A 2048-bit group and SHA-256.
    // A fresh exchange proves knowledge of the code without sending it or a guessable code hash.
    internal sealed class ClassroomPairing
    {
        public const int CodeLength = 8;
        private const int Width = 256;
        private const int SaltLength = 16;
        private static readonly BigInteger N = BigInteger.Parse(
            "0AC6BDB41324A9A9BF166DE5E1389582FAF72B6651987EE07FC3192943DB56050" +
            "A37329CBB4A099ED8193E0757767A13DD52312AB4B03310DCD7F48A9DA04FD50" +
            "E8083969EDB767B0CF6095179A163AB3661A05FBD5FAAAE82918A9962F0B93B8" +
            "55F97993EC975EEAA80D740ADBf4FF747359D041D5C33EA71D281E446B14773B" +
            "CA97B43A23FB801676BD207A436C6481F1D2B9078717461A5B9D32E688F87748" +
            "544523B524B0D57D5EA77A2775D2ECFA032CFBDBF52FB3786160279004E57AE6" +
            "AF874E7303CE53299CCC041C7BC308D82A5698F3A8D0C38271AE35F8E9DBFBB6" +
            "94B5C803D89F7AE435DE236D525F54759B65E372FCD68EF20FA7111F9E4AFF73",
            NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        private static readonly BigInteger G = new BigInteger(2);
        private static readonly BigInteger Multiplier = Number(Hash(Pad(N), Pad(G)));
        private readonly byte[] salt = ClassroomChannel.Random(SaltLength);
        private readonly BigInteger verifier;
        public readonly string Code;

        public ClassroomPairing(string previousCode = null)
        {
            const uint space = 100000000;
            const uint limit = uint.MaxValue / space * space;
            uint value;
            string code;
            do
            {
                do { value = BitConverter.ToUInt32(ClassroomChannel.Random(4), 0); }
                while (value >= limit);
                code = (value % space).ToString("D8", CultureInfo.InvariantCulture);
            } while (code == previousCode);
            Code = code;
            verifier = BigInteger.ModPow(G, PasswordNumber(salt, Code), N);
        }

        public static bool ValidCode(string code)
        {
            if (code == null || code.Length != CodeLength) return false;
            foreach (char digit in code)
                if (digit < '0' || digit > '9') return false;
            return true;
        }

        public ClassroomChannel ServerHandshake(BinaryReader reader, BinaryWriter writer)
        {
            var secret = PrivateNumber();
            var serverPublic = Pad(Mod(Multiplier * verifier + BigInteger.ModPow(G, secret, N)));
            writer.Write(salt);
            writer.Write(serverPublic);
            writer.Flush();
            var clientPublic = ClassroomChannel.Read(reader, Width);
            var a = ReadPublic(clientPublic);
            var mix = Number(Hash(clientPublic, serverPublic));
            var key = BigInteger.ModPow(Mod(a * BigInteger.ModPow(verifier, mix, N)), secret, N);
            return Session(key, salt, clientPublic, serverPublic);
        }

        public static ClassroomChannel ClientHandshake(BinaryReader reader, BinaryWriter writer, string code)
        {
            var salt = ClassroomChannel.Read(reader, SaltLength);
            var serverPublic = ClassroomChannel.Read(reader, Width);
            var b = ReadPublic(serverPublic);
            var secret = PrivateNumber();
            var clientPublic = Pad(BigInteger.ModPow(G, secret, N));
            var mix = Number(Hash(clientPublic, serverPublic));
            var x = PasswordNumber(salt, code);
            var key = BigInteger.ModPow(Mod(b - Multiplier * BigInteger.ModPow(G, x, N)), secret + mix * x, N);
            writer.Write(clientPublic);
            return Session(key, salt, clientPublic, serverPublic);
        }

        private static ClassroomChannel Session(BigInteger key, byte[] salt, byte[] clientPublic, byte[] serverPublic)
        {
            if (key.IsZero) throw new CryptographicException();
            return new ClassroomChannel(Hash(salt, clientPublic, serverPublic), Hash(Pad(key)));
        }

        private static BigInteger PasswordNumber(byte[] salt, string code)
        {
            return Number(Hash(salt, Hash(Encoding.ASCII.GetBytes("TeacherPowerToys:" + code))));
        }

        private static BigInteger PrivateNumber() { return Number(ClassroomChannel.Random(32)) + BigInteger.One; }
        private static BigInteger Mod(BigInteger value) { return (value % N + N) % N; }

        private static BigInteger ReadPublic(byte[] bytes)
        {
            var value = Number(bytes);
            if (value.IsZero || value >= N) throw new CryptographicException();
            return value;
        }

        private static BigInteger Number(byte[] bytes)
        {
            var little = new byte[bytes.Length + 1];
            for (int i = 0; i < bytes.Length; i++) little[i] = bytes[bytes.Length - 1 - i];
            return new BigInteger(little);
        }

        private static byte[] Pad(BigInteger value)
        {
            var little = value.ToByteArray();
            var padded = new byte[Width];
            for (int i = 0; i < Math.Min(Width, little.Length); i++) padded[Width - 1 - i] = little[i];
            return padded;
        }

        private static byte[] Hash(params byte[][] values)
        {
            using (var sha = SHA256.Create())
            {
                foreach (var value in values) sha.TransformBlock(value, 0, value.Length, null, 0);
                sha.TransformFinalBlock(new byte[0], 0, 0);
                return sha.Hash;
            }
        }
    }
}
