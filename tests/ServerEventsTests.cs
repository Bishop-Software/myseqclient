using System;
using System.Collections.Generic;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Checks what EQCommunications reports, without a window.</summary>
    [TestFixture]
    public class ServerEventsTests
    {
        private sealed class Events : IServerEvents
        {
            public readonly List<string> Calls = new List<string>();

            public void ReplyStarted() => Calls.Add("started");
            public void RecordReceived(SPAWNINFO record, bool updateHidden) => Calls.Add("record " + record.SpawnID + (updateHidden ? " hidden" : ""));
            public void ReadFinished() => Calls.Add("read");
            public void ReplyFinished() => Calls.Add("finished");
            public void ConnectionLost(string message) => Calls.Add("lost: " + message);
        }

        private sealed class Thread : IWindowThread
        {
            public readonly Queue<Action> Posted = new Queue<Action>();

            public void Run(Action action) => action();
            public void Post(Action action) => Posted.Enqueue(action);
        }

        private Events events;
        private Thread thread;
        private EQCommunications comm;

        [SetUp]
        public void SetUp()
        {
            events = new Events();
            thread = new Thread();
            comm = new EQCommunications(new EQData(Settings.Instance), events, thread);
        }

        private static byte[] Reply(SPAWNINFO.PacketType type, params uint[] ids) => RecordBuilder.Reply(
            ids.Select(id => new RecordBuilder(type).Put(50, BitConverter.GetBytes(id)).Build()).ToArray());

        [Test]
        public void A_reply_in_two_reads()
        {
            byte[] reply = Reply(SPAWNINFO.PacketType.Spawn, 1, 2);
            comm.ProcessPacket(reply, 150);
            Assert.That(events.Calls, Is.EqualTo(new[] { "started", "record 1", "read" }));

            events.Calls.Clear();
            comm.ProcessPacket(reply.Skip(150).ToArray(), reply.Length - 150);
            Assert.That(events.Calls, Is.EqualTo(new[] { "record 2", "read", "finished" }));
        }

        [Test]
        public void Hidden_spawns_are_updated_for_one_reply()
        {
            byte[] reply = Reply(SPAWNINFO.PacketType.Spawn, 1);
            comm.UpdateHidden();
            comm.ProcessPacket(reply, reply.Length);
            comm.ProcessPacket(reply, reply.Length);
            Assert.That(events.Calls.Where(c => c.StartsWith("record")), Is.EqualTo(new[] { "record 1 hidden", "record 1" }));
        }

        [TestCase(0u, "older")]
        [TestCase(EQCommunications.ProtocolVersion + 1, "newer")]
        public void Another_version_is_reported_after_the_reply(uint version, string expected)
        {
            byte[] reply = Reply(SPAWNINFO.PacketType.Version, version);
            comm.ProcessPacket(reply, reply.Length);
            Assert.That(events.Calls, Is.EqualTo(new[] { "started", "read", "finished" }));

            thread.Posted.Dequeue()();
            Assert.That(events.Calls.Last(), Does.StartWith("lost: This server is " + expected));
        }

        [Test]
        public void The_same_version_is_not_reported()
        {
            byte[] reply = Reply(SPAWNINFO.PacketType.Version, EQCommunications.ProtocolVersion);
            comm.ProcessPacket(reply, reply.Length);
            Assert.That(thread.Posted, Is.Empty);
        }

        [Test]
        public void A_closed_connection_has_no_message()
        {
            comm.CloseHandler(null);
            Assert.That(events.Calls, Is.EqualTo(new[] { "lost: " }));
        }
    }
}
