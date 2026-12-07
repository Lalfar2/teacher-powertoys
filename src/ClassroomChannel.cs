using System;
using System.IO;
using System.Security.Cryptography;

namespace TeacherPowerToys
{
    internal sealed class ClassroomChannel
    {
        public const int MaxPacket = 64 * 1024 * 1024;
        private readonly byte[] transcript;
        private readonly byte[] requestKey;
        private readonly byte[] responseKey;
        private readonly byte[] encryptionKey;

        public ClassroomChannel(byte[] transcript, byte[] secret)
        {
            this.transcript = transcript;
            using (var hmac = new HMACSHA256(secret))
            {
                requestKey = hmac.ComputeHash(new byte[] { 1 });
                responseKey = hmac.ComputeHash(new byte[] { 2 });
                encryptionKey = hmac.ComputeHash(new byte[] { 3 });
            }
        }

        public byte[] SignRequest(byte[] revision)
        {
            return Sign(requestKey, transcript, revision, 0, revision.Length);
        }

        public void WriteResponse(BinaryWriter writer, byte[] payload)
        {
            var iv = Random(16);
            byte[] encrypted;
            using (var cipher = Aes.Create())
            using (var transform = cipher.CreateEncryptor(encryptionKey, iv))
                encrypted = transform.TransformFinalBlock(payload, 0, payload.Length);

            var frame = new byte[iv.Length + encrypted.Length];
            iv.CopyTo(frame, 0);
            encrypted.CopyTo(frame, iv.Length);
            writer.Write(frame.Length);
            writer.Write(frame);
            writer.Write(Sign(responseKey, transcript, frame, 0, frame.Length));
            writer.Flush();
        }

        public byte[] ReadResponse(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length < 32 || length > MaxPacket || length % 16 != 0)
                throw new InvalidDataException();
            var frame = Read(reader, length);
            if (!Equal(Read(reader, 32), Sign(responseKey, transcript, frame, 0, frame.Length)))
                throw new CryptographicException();
            var iv = new byte[16];
            Array.Copy(frame, iv, iv.Length);
            using (var cipher = Aes.Create())
            using (var decrypt = cipher.CreateDecryptor(encryptionKey, iv))
                return decrypt.TransformFinalBlock(frame, iv.Length, frame.Length - iv.Length);
        }

        private static byte[] Sign(byte[] key, byte[] nonce, byte[] content, int offset, int length)
        {
            using (var hmac = new HMACSHA256(key))
            {
                hmac.TransformBlock(nonce, 0, nonce.Length, null, 0);
                hmac.TransformBlock(content, offset, length, null, 0);
                hmac.TransformFinalBlock(new byte[0], 0, 0);
                return hmac.Hash;
            }
        }

        public static byte[] Read(BinaryReader reader, int count)
        {
            var data = reader.ReadBytes(count);
            if (data.Length != count) throw new EndOfStreamException();
            return data;
        }

        public static bool Equal(byte[] first, byte[] second)
        {
            if (first.Length != second.Length) return false;
            int differences = 0;
            for (int i = 0; i < first.Length; i++)
                differences |= first[i] ^ second[i];
            return differences == 0;
        }

        public static byte[] Random(int count)
        {
            var bytes = new byte[count];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(bytes);
            return bytes;
        }
    }
}
