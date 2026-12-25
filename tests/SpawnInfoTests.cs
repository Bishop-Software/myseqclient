using System;
using System.Text;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class SpawnInfoTests
    {
        private static byte[] FullRecord() => new RecordBuilder(SPAWNINFO.PacketType.Spawn)
            .Name("a_gnoll_pup00")
            .Position(12.5f, -340.25f, 7f)
            .Put(42, BitConverter.GetBytes(128.5f))
            .Put(46, BitConverter.GetBytes(0.7f))
            .Put(50, BitConverter.GetBytes(4000000000u))
            .Put(54, BitConverter.GetBytes(77u))
            .Put(58, 1)
            .Put(59, 9)
            .Put(60, BitConverter.GetBytes(39))
            .Put(64, 121)
            .Put(65, 2)
            .Put(66, BitConverter.GetBytes(1001))
            .Put(70, BitConverter.GetBytes(1002))
            .Put(74, Encoding.ASCII.GetBytes("Guard"))
            .Build();

        private static void AssertFullRecord(SPAWNINFO spawn)
        {
            Assert.That(spawn.Name, Is.EqualTo("a_gnoll_pup00"));
            Assert.That(spawn.X, Is.EqualTo(12.5f));
            Assert.That(spawn.Y, Is.EqualTo(-340.25f));
            Assert.That(spawn.Z, Is.EqualTo(7f));
            Assert.That(spawn.Heading, Is.EqualTo(128.5f));
            Assert.That(spawn.SpeedRun, Is.EqualTo(0.7f));
            Assert.That(spawn.SpawnID, Is.EqualTo(4000000000u));
            Assert.That(spawn.OwnerID, Is.EqualTo(77u));
            Assert.That(spawn.Type, Is.EqualTo(1));
            Assert.That(spawn.Class, Is.EqualTo(9));
            Assert.That(spawn.Race, Is.EqualTo(39));
            Assert.That(spawn.Level, Is.EqualTo(121));
            Assert.That(spawn.Hide, Is.EqualTo(2));
            Assert.That(spawn.Primary, Is.EqualTo(1001));
            Assert.That(spawn.Offhand, Is.EqualTo(1002));
            Assert.That(spawn.Lastname, Is.EqualTo("Guard"));
            Assert.That(spawn.flags, Is.EqualTo(SPAWNINFO.PacketType.Spawn));
        }

        [Test]
        public void Decodes_every_field()
        {
            var spawn = new SPAWNINFO();
            spawn.frombytes(FullRecord(), 0);
            AssertFullRecord(spawn);
        }

        [Test]
        public void Decodes_at_an_offset()
        {
            var buffer = new byte[250];
            FullRecord().CopyTo(buffer, 104);

            var spawn = new SPAWNINFO();
            spawn.frombytes(buffer, 104);
            AssertFullRecord(spawn);
        }

        [Test]
        public void Name_that_fills_its_field_stops_at_the_field_end()
        {
            var spawn = new SPAWNINFO();
            spawn.frombytes(new RecordBuilder(SPAWNINFO.PacketType.Spawn).Name(new string('x', 30)).Position(1, 1, 1).Build(), 0);
            Assert.That(spawn.Name, Is.EqualTo(new string('x', 30)));
        }

        [TestCase(SPAWNINFO.PacketType.Player, true)]
        [TestCase(SPAWNINFO.PacketType.Spawn, false)]
        [TestCase(SPAWNINFO.PacketType.Target, false)]
        public void Only_player_records_are_marked_as_the_player(SPAWNINFO.PacketType type, bool expected)
        {
            var spawn = new SPAWNINFO();
            spawn.frombytes(new RecordBuilder(type).Build(), 0);
            Assert.That(spawn.IsPlayer(), Is.EqualTo(expected));
        }
    }
}
