using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Feeds replies to EQCommunications in pieces, as a socket would.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class PacketReassemblyTests
    {
        private EQData eq;
        private MapCon mapCon;
        private ListViewPanel groundItemList;
        private EQCommunications comm;

        [SetUp]
        public void SetUp()
        {
            eq = new EQData(Settings.Instance);
            mapCon = new MapCon();
            mapCon.UseSettings(Settings.Instance);

            // The real constructor loads the user's settings, so build the form without running it.
            var main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            GC.SuppressFinalize(main);
            Set(main, "settings", Settings.Instance);
            Set(main, "eq", eq);
            Set(main, "characterMenu", new CharacterMenu(null));
            Set(main, "mapCon", mapCon);
            Set(main, "GroundItemList", groundItemList = new ListViewPanel(2, Settings.Instance));
            Set(main, "filters", new Filters(Settings.Instance));
            Set(main, "SearchPanel", new MobSearchPanel(eq, Settings.Instance));

            comm = new EQCommunications(eq, main, new WindowThread(main));
        }

        [TearDown]
        public void TearDown()
        {
            groundItemList.Dispose();
            mapCon.Dispose();
        }

        private static void Set(frmMain main, string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(main, value);

        private static byte[] GroundItems(int count, int first = 1) => RecordBuilder.Reply(Enumerable.Range(first, count)
            .Select(i => new RecordBuilder(SPAWNINFO.PacketType.GroundItem).Name("IT" + i + "_ACTORDEF").Position(i, i * 10, i * 100).Build())
            .ToArray());

        private void Receive(byte[] reply, params int[] sizes)
        {
            int position = 0;
            foreach (int size in sizes)
            {
                // The client reads into a buffer far bigger than one read.
                var buffer = new byte[100000];
                Array.Copy(reply, position, buffer, 0, size);
                comm.ProcessPacket(buffer, size);
                position += size;
            }
            Assert.That(position, Is.EqualTo(reply.Length), "the test must send the whole reply");
        }

        private static int[] Chunks(int total, int size)
        {
            var sizes = new List<int>();
            for (; total > 0; total -= size)
                sizes.Add(Math.Min(size, total));
            return sizes.ToArray();
        }

        private void AssertItems(int count)
        {
            var found = eq.GetItemsReadonly().Cast<GroundItem>().Select(g => $"{g.Name} {g.X} {g.Y} {g.Z}");
            var expected = Enumerable.Range(1, count).Select(i => $"IT{i}_ACTORDEF {i} {i * 10} {i * 100}");
            Assert.That(found, Is.EqualTo(expected));
        }

        [Test]
        public void One_read()
        {
            byte[] reply = GroundItems(5);
            Receive(reply, reply.Length);
            AssertItems(5);
        }

        [Test]
        public void Every_even_split_from_4_bytes_up()
        {
            byte[] reply = GroundItems(5);
            for (int size = 4; size < reply.Length; size++)
            {
                SetUp();
                Receive(reply, Chunks(reply.Length, size));
                AssertItems(5);
                Assert.That(comm.RequestPending, Is.False);
                TearDown();
            }
        }

        [TestCase(144, 30, 330)]
        [TestCase(114, 10, 10, 10, 360)]
        [TestCase(4, 1, 499)]
        [TestCase(204, 300)]
        public void Uneven_splits(params int[] sizes)
        {
            Receive(GroundItems(5), sizes);
            AssertItems(5);
        }

        [Test]
        public void A_reply_after_a_split_reply_is_read_correctly()
        {
            Receive(GroundItems(2), 144, 30, 30);
            Receive(GroundItems(3), 304);
            AssertItems(3);
        }

        [Test]
        public void A_reply_after_a_dropped_connection_is_read_correctly()
        {
            comm.ProcessPacket(GroundItems(2), 144);
            comm.StopListening();
            Receive(GroundItems(3), 204, 100);
            AssertItems(3);
        }

        [Test]
        public void The_request_is_finished_only_after_the_last_record()
        {
            comm.RequestPending = true;
            byte[] reply = GroundItems(2);

            comm.ProcessPacket(reply, 104);
            Assert.That(comm.RequestPending, Is.True);

            comm.ProcessPacket(reply.Skip(104).ToArray(), 100);
            Assert.That(comm.RequestPending, Is.False);
        }
    }
}
