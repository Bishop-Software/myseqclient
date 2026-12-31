using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MobTrailTests
    {
        [Test]
        public void Each_place_is_kept_once()
        {
            var trails = new MobTrails();
            foreach (int x in new[] { 1, 2, 1, 2, 3 })
                trails.Add(new Point(x, 5));
            Assert.That(trails.Points, Is.EqualTo(new[] { new Point(1, 5), new Point(2, 5), new Point(3, 5) }));
        }

        [Test]
        public void The_oldest_places_are_dropped_above_the_limit_and_can_come_back()
        {
            var trails = new MobTrails();
            for (int x = 0; x < MobTrails.MostPoints + 2; x++)
                trails.Add(new Point(x, 0));
            Assert.That(trails.Points, Has.Count.EqualTo(MobTrails.MostPoints));
            Assert.That(trails.Points.First(), Is.EqualTo(new Point(2, 0)));

            trails.Add(new Point(0, 0));
            Assert.That(trails.Points, Has.Count.EqualTo(MobTrails.MostPoints));
            Assert.That(trails.Points.Last(), Is.EqualTo(new Point(0, 0)));
        }

        [Test]
        public void Clearing_forgets_every_place()
        {
            var trails = new MobTrails();
            trails.Add(new Point(1, 1));
            trails.Clear();
            Assert.That(trails.Points, Is.Empty);
            trails.Add(new Point(1, 1));
            Assert.That(trails.Points, Has.Count.EqualTo(1));
        }

        [Test]
        public void Only_npcs_that_move_leave_a_trail()
        {
            var eq = new EQData(Settings.Instance);
            var npc = new SPAWNINFO { SpawnID = 1, Type = 1, X = 10.4f, Y = 20 };
            eq.GetMobsReadonly().Add(1u, npc);
            eq.GetMobsReadonly().Add(2u, new SPAWNINFO { SpawnID = 2, Type = 0, X = 30, Y = 40 });
            // Its constructor needs a window, and collecting only uses the spawns.
            var map = (MapCon)RuntimeHelpers.GetUninitializedObject(typeof(MapCon));
            System.GC.SuppressFinalize(map);
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            typeof(MapCon).GetField("eq", any).SetValue(map, eq);
            MethodInfo collect = typeof(MapCon).GetMethod("CollectMobTrails", any);

            collect.Invoke(map, null);
            collect.Invoke(map, null);
            Assert.That(eq.mobTrails.Points, Is.EqualTo(new[] { new Point(10, 20) }));

            npc.X = 11;
            collect.Invoke(map, null);
            Assert.That(eq.mobTrails.Points, Is.EqualTo(new[] { new Point(10, 20), new Point(11, 20) }));

            eq.Clear();
            Assert.That(eq.mobTrails.Points, Is.Empty);
        }
    }
}
