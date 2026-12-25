using System;
using System.Collections.Generic;
using System.Text;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Builds the 100-byte records the server sends.</summary>
    internal sealed class RecordBuilder
    {
        public const int Size = 100;

        private readonly byte[] bytes = new byte[Size];

        public RecordBuilder(SPAWNINFO.PacketType type) => Put(96, BitConverter.GetBytes((int)type));

        public RecordBuilder Name(string value) => Put(0, Encoding.ASCII.GetBytes(value));

        public RecordBuilder Position(float x, float y, float z)
        {
            Put(30, BitConverter.GetBytes(y));
            Put(34, BitConverter.GetBytes(x));
            return Put(38, BitConverter.GetBytes(z));
        }

        public RecordBuilder Put(int offset, params byte[] value)
        {
            value.CopyTo(bytes, offset);
            return this;
        }

        public byte[] Build() => (byte[])bytes.Clone();

        /// <summary>A whole reply: the record count followed by the records.</summary>
        public static byte[] Reply(params byte[][] records)
        {
            var reply = new List<byte>(BitConverter.GetBytes(records.Length));
            foreach (byte[] record in records)
                reply.AddRange(record);
            return reply.ToArray();
        }
    }
}
