using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>
    /// Measures how long the map takes to draw. It only runs when asked, in a Release build, with a folder of maps:
    /// $env:MYSEQ_MAPS = "C:\MySEQ\maps"; dotnet test tests/bin/Release/MySEQ.Tests.dll --filter "FullyQualifiedName~MapSpeedTests" --logger "console;verbosity=detailed"
    /// </summary>
    [TestFixture, Explicit("Takes a while and shows a window"), Apartment(ApartmentState.STA)]
    public class MapSpeedTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int SpawnCount = 600, TimerCount = 300;

        private TempFolder folder;
        private SettingsSnapshot settings;
        private float dpiScale;
        private frmMain main;
        private EQData eq;
        private MapCon map;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            dpiScale = Dpi.Scale;
        }

        [TearDown]
        public void TearDown()
        {
            main?.Dispose();
            main = null;
            Dpi.Scale = dpiScale;
            settings.Dispose();
            folder.Dispose();
        }

        private void Start(string zone, float scale)
        {
            string maps = Environment.GetEnvironmentVariable("MYSEQ_MAPS");
            Assume.That(maps, Is.Not.Null.And.Not.Empty, "Set MYSEQ_MAPS to a folder with maps.");

            Settings s = Settings.Instance;
            s.MapDir = maps;
            s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = s.DepthFilter = s.CollectMobTrails = false;
            s.ShowLayer1 = s.ShowLayer2 = s.ShowLayer3 = true;
            s.IPAddress1 = "";
            // The fonts of the map follow the real scaling of the screen, so change their size for another one.
            s.MapLabelFontSize *= scale / Dpi.Scale;
            Dpi.Scale = scale;

            main = new frmMain(folder.Path);
            eq = (EQData)typeof(frmMain).GetField("eq", Any).GetValue(main);
            map = main.mapPane.mapCon;
            main.Show();
            main.WindowState = FormWindowState.Maximized;
            Application.DoEvents();

            main.ProcessMap(new SPAWNINFO { Name = zone });
            eq.SetConLevel(50);
            eq.playerinfo.Level = 50;
            eq.fillConColors();
            AddSpawns();
            Application.DoEvents();
        }

        private void AddSpawns()
        {
            var random = new Random(1);
            var filters = new Filters(Settings.Instance);
            var regex = new RegexHelper();
            float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
            for (uint id = 1; id <= SpawnCount; id++)
            {
                var si = new SPAWNINFO
                {
                    SpawnID = id, Name = "a_test_spawn" + id, Type = (byte)(id % 10 == 0 ? 2 : 1), Level = (byte)(id % 80 + 1), Class = 1, Race = 1,
                    X = Between(eq.zoneMap.minx, eq.zoneMap.maxx), Y = Between(eq.zoneMap.miny, eq.zoneMap.maxy)
                };
                eq.spawnProcessor.ProcessSpawns(si, main.SpawnList, filters, regex, false);
                if (id <= TimerCount)
                    eq.mobsTimers.mobsTimer2["test" + id] = new SPAWNTIMER(si, DateTime.Now) { zone = eq.zoneMap.shortname };
            }
            eq.ProcessSpawnList(main.SpawnList);
        }

        private void AddTrails(int count)
        {
            var random = new Random(2);
            eq.mobTrails.Clear();
            for (int i = 0; i < count; i++)
                eq.mobTrails.Add(new Point(random.Next((int)eq.zoneMap.minx, (int)eq.zoneMap.maxx), random.Next((int)eq.zoneMap.miny, (int)eq.zoneMap.maxy)));
        }

        /// <summary>The middle one of the times to draw a frame, in milliseconds.</summary>
        private double Frame(DrawOptions options)
        {
            main.DrawOpts = options;
            for (int i = 0; i < 2; i++)
                map.Refresh();

            var times = new List<double>();
            var total = Stopwatch.StartNew();
            while (times.Count < 5 || (times.Count < 25 && total.ElapsedMilliseconds < 700))
            {
                long start = Stopwatch.GetTimestamp();
                map.Refresh();
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            return times.OrderBy(t => t).ElementAt(times.Count / 2);
        }

        private static void Report(string what, double time) => TestContext.Out.WriteLine($"RESULT {what,-50}{time,8:0.0} ms");

        [TestCase("ethernere", 1f)]
        [TestCase("ethernere", 1.5f)]
        [TestCase("poknowledge", 1f)]
        [TestCase("poknowledge", 1.5f)]
        public void Time_for_each_part(string zone, float scale)
        {
            Start(zone, scale);
            Settings s = Settings.Instance;
            TestContext.Out.WriteLine($"RESULT == {zone} at {scale:P0}, map {map.Width}x{map.Height}, {eq.zoneMap.GetLinesReadonly().Count} joined lines, " +
                $"{eq.zoneMap.GetTextsReadonly().Count} labels, {eq.GetMobsReadonly().Count} spawns, {eq.mobsTimers.GetRespawned().Count} timers");

            const DrawOptions all = DrawOptions.DrawMap | DrawOptions.Player | DrawOptions.Spawns | DrawOptions.GridLines |
                DrawOptions.ZoneText | DrawOptions.SpawnTimers | DrawOptions.GroundItems;
            double empty = Frame(DrawOptions.DrawNone);
            Report("nothing (clear and copy to the screen)", empty);
            foreach (DrawOptions part in new[] { DrawOptions.DrawMap, DrawOptions.GridLines, DrawOptions.ZoneText, DrawOptions.SpawnTimers, DrawOptions.Spawns })
                Report("+ only " + part, Frame(part) - empty);

            s.ShowNPCNames = s.ShowNPCLevels = false;
            Report("everything, without names or trails", Frame(all));
            s.ShowNPCNames = true;
            Report("everything, with names", Frame(all));
            s.DepthFilter = true;
            Report("everything, with names and depth filter", Frame(all));
            s.DepthFilter = false;

            foreach (int zoom in new[] { 400, 1000 })
            {
                main.mapPane.scale.Value = zoom;
                Report($"everything, with names, zoomed to {zoom}%", Frame(all));
            }
            main.mapPane.scale.Value = 100;

            foreach (int count in new[] { 1000, 10000, 1000000 })
            {
                AddTrails(count);
                Report($"+ only trails, {count} collected, {eq.mobTrails.Points.Count} kept", Frame(DrawOptions.SpawnTrails) - empty);
            }
            main.mapPane.scale.Value = 400;
            empty = Frame(DrawOptions.DrawNone);
            Report("+ only trails, with the most points, zoomed to 400%", Frame(DrawOptions.SpawnTrails) - empty);
            main.mapPane.scale.Value = 100;

            long start = Stopwatch.GetTimestamp();
            typeof(MapCon).GetMethod("CollectMobTrails", Any).Invoke(map, null);
            Report("collect trails once, with the most points", Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}
