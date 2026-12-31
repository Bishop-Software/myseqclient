using System.Collections.Generic;
using System.Drawing;

namespace myseq
{
    /// <summary>The places where NPCs have been. Each place is kept once, and the oldest ones are dropped above a limit.</summary>
    public class MobTrails
    {
        /// <summary>All of them are drawn in every frame, so more would slow the map down.</summary>
        public const int MostPoints = 20000;

        private readonly HashSet<Point> known = new HashSet<Point>();
        private readonly Queue<Point> points = new Queue<Point>(); // the oldest one first

        public IReadOnlyCollection<Point> Points => points;

        public void Add(Point point)
        {
            if (!known.Add(point))
                return;

            points.Enqueue(point);
            if (points.Count > MostPoints)
                known.Remove(points.Dequeue());
        }

        public void Clear()
        {
            known.Clear();
            points.Clear();
        }
    }
}
