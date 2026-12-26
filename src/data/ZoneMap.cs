using System;
using System.Collections;
using System.Drawing;
using System.Globalization;
using System.IO;
using Structures;

namespace myseq
{
    /// <summary>The current zone's map: its name, lines, labels and bounds, and the code that loads them.</summary>
    public class ZoneMap
    {
        private readonly Settings settings;

        public ZoneMap(Settings settings)
        {
            this.settings = settings;
        }

        public string longname = "";
        public string shortname = "";

        private readonly ArrayList lines = new ArrayList(); // MapLine
        private readonly ArrayList texts = new ArrayList(); // MapText

        // Color names used by .map files
        public readonly ColorConverter ColorChart = new ColorConverter();

        // Max + Min map coordinates - define the bounds of the zone
        public float minx = -1000;
        public float maxx = 1000;
        public float miny = -1000;
        public float maxy = 1000;
        public float minz = -1000;
        public float maxz = 1000;

        // TODO: make sure it is not changed...
        public ArrayList GetLinesReadonly()
        {
            return lines;
        }

        // TODO: make sure it is not changed...
        public ArrayList GetTextsReadonly()
        {
            return texts;
        }

        public void AddMapText(MapText work)
        {
            texts.Add(work);
        }

        public void DeleteMapText(MapText work)
        {
            texts.Remove(work);
        }

        public void ClearMapStructures()
        {
            LogLib.WriteLine("Entering ClearMapStructures", LogLevel.Trace);

            lines.Clear();
            texts.Clear();
            calcExtents();

            LogLib.WriteLine("Exiting ClearMapStructures", LogLevel.Trace);
        }

        public void calcExtents()
        {
            if (this.longname != "" && lines.Count > 0)
            {
                maxx = minx = ((MapLine)(lines[0])).Point(0).x;
                maxy = miny = ((MapLine)(lines[0])).Point(0).y;
                maxz = minz = ((MapLine)(lines[0])).Point(0).z;

                foreach (MapLine l in lines)
                {
                    foreach (MapPoint p in l.aPoints)
                    {
                        if (p.x > maxx)
                            maxx = p.x;
                        else if (p.x < minx)
                            minx = p.x;

                        if (p.y > maxy)
                            maxy = p.y;
                        else if (p.y < miny)
                            miny = p.y;

                        if (p.z > maxz)
                            maxz = p.z;
                        else if (p.z < minz)
                            minz = p.z;
                    }
                }
            }
            else
            {
                minx = -1000;
                maxx = 1000;
                miny = -1000;
                maxy = 1000;
                minz = -1000;
                maxz = 1000;
            }
        }

        public bool loadMapInternal(string filename)
        {
            // All Parse Routines MUST be passed this culture info so that they work
            // correctly when used on an operating system configured to use a different culture.
            IFormatProvider NumFormat = new CultureInfo("en-US");
            StreamReader tr;
            string line = "";
            int numtexts = 0;
            int numlines = 0;
            int curLine = 0;
            if (!File.Exists(filename))
            {
                LogLib.WriteLine("File not found loading " + filename + " in loadMap()", LogLevel.Info);
                return false;
            }
            try { tr = new StreamReader(File.OpenRead(filename)); }
            catch (System.IO.FileNotFoundException)
            {
                LogLib.WriteLine("File not found loading " + filename + " in loadMap()", LogLevel.Info);
                return false;
            }

            LogLib.WriteLine("Loading Zone Map (non LoY): " + filename, LogLevel.Info);

            string tok = "";

            // First line is file ID info
            line = tr.ReadLine();
            curLine++;

            if (line == null)
                return false;
            int lineCount = 1;

            if ((longname = getnexttoken(ref line, ',')) == null)
                return false;

            if ((shortname = getnexttoken(ref line, ',')) == null)
                return false;

            // Rest of header is optional.
            try
            {
                // ICK....
                if ((tok = getnexttoken(ref line, ',')) != null)
                {
                    minx = int.Parse(tok, NumFormat);
                    if ((tok = getnexttoken(ref line, ',')) != null)
                    {
                        miny = int.Parse(tok, NumFormat);
                        if ((tok = getnexttoken(ref line, ',')) != null)
                        {
                            minz = int.Parse(tok, NumFormat);
                            if ((tok = getnexttoken(ref line, ',')) != null)
                            {
                                maxx = int.Parse(tok, NumFormat);
                                if ((tok = getnexttoken(ref line, ',')) != null)
                                {
                                    maxy = int.Parse(tok, NumFormat);
                                    if ((tok = getnexttoken(ref line, ',')) != null)
                                        maxz = int.Parse(tok, NumFormat);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { LogLib.WriteLine("Error in loadMap() Reading Map Header: ", ex); }

            // Now the bulk of the file....
            // Note A and Z are not implemented as they don't ever seem to be used...

            while ((line = tr.ReadLine()) != null)
            {
                curLine++;

                LogLib.WriteLine("> " + line, LogLevel.DebugHeavy);
                try
                {
                    if (line != "")
                    {
                        if ((tok = getnexttoken(ref line, ',')) == null)
                        {
                            LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invalid format and will be ignored.", curLine, filename), LogLevel.Warning);
                        }
                        else
                        {
                            if (tok == "Z") { } // Ignore the ZEM one
                            else if (tok == "M")
                            {
                                MapLine work = new MapLine();
                                int numpoints = 0;

                                bool bOK = true;
                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.name = tok;
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.color = new Pen(new SolidBrush(ColorChart.StringToColor(tok)));
                                else
                                    bOK = false;

                                if ((tok = getnexttoken(ref line, ',')) != null)
                                    numpoints = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                while (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                {
                                    MapPoint temp = new MapPoint();
                                    temp.x = (int)float.Parse(tok, NumFormat);
                                    if ((tok = getnexttoken(ref line, ',')) != null)
                                    {
                                        temp.y = (int)float.Parse(tok, NumFormat);
                                        if ((tok = getnexttoken(ref line, ',')) != null)
                                        {
                                            temp.z = (int)float.Parse(tok, NumFormat) / 10;
                                            work.aPoints.Add(temp);
                                        }
                                    }
                                }
                                if (numpoints != work.aPoints.Count)
                                {
                                    LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invalid point count. Expected - {2}, Actual {3}. Continuing anyway...", curLine, filename, numpoints, work.aPoints.Count), LogLevel.Warning);
                                }
                                work.linePoints = ToLinePoints(work.aPoints);
                                if (bOK && work.aPoints.Count >= 2)
                                {
                                    lines.Add(work);
                                    numlines++;
                                }
                            }
                            else if (tok == "L")
                            {
                                MapLine work = new MapLine();
                                int numpoints = 0;
                                bool bOK = true;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.name = tok;
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.color = new Pen(new SolidBrush(ColorChart.StringToColor(tok)));
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    numpoints = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK)
                                {
                                    while ((tok = getnexttoken(ref line, ',')) != null)
                                    {
                                        MapPoint temp = new MapPoint();

                                        temp.x = (int)float.Parse(tok, NumFormat);
                                        if ((tok = getnexttoken(ref line, ',')) != null)
                                        {
                                            temp.y = (int)float.Parse(tok, NumFormat);
                                            work.aPoints.Add(temp);
                                        }
                                    }

                                    if (numpoints != work.aPoints.Count)
                                    {
                                        LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invalid point count. Expected - {2}, Actual {3}. Continuing anyway...", curLine, filename, numpoints, work.aPoints.Count), LogLevel.Warning);
                                    }
                                    work.linePoints = ToLinePoints(work.aPoints);
                                    if (work.aPoints.Count >= 2)
                                    {
                                        lines.Add(work);
                                        numlines++;
                                    }
                                }
                                else
                                {
                                    LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invlaid format and will be ignored.", curLine, filename), LogLevel.Warning);
                                }
                            }
                            else if (tok == "P")
                            {
                                MapText work = new MapText();
                                bool bOK = true;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.text = tok;
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.color = new SolidBrush(ColorChart.StringToColor(tok));
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.x = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if ((tok = getnexttoken(ref line, ',')) != null)
                                    work.y = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK)
                                {
                                    // add a z value if it exists
                                    if ((tok = getnexttoken(ref line, ',')) != null)
                                        work.z = int.Parse(tok, NumFormat);
                                    else
                                        work.z = -99999;
                                    texts.Add(work);
                                    numtexts++;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex) { LogLib.WriteLine(string.Format("Error in loadMap() Line: {0} Reading the rest of Map:", curLine), ex); }
            }

            LogLib.WriteLine(curLine + " lines processed.", LogLevel.Debug);
            LogLib.WriteLine("Loaded " + lines.Count + " lines", LogLevel.Debug);

            tr.Close();

            if (numtexts > 0 || lineCount > 0)
            {
                calcExtents();
                return true;
            }
            else
            {
                longname = "";
                shortname = "";
                return false;
            }
        }

        public bool loadLoYMapInternal(string filename)
        {
            IFormatProvider NumFormat = new CultureInfo("en-US");
            StreamReader tr;
            string line = "";
            string tok = "";

            int numtexts = 0;
            int numlines = 0;
            int curLine = 0;
            if (!File.Exists(filename))
            {
                LogLib.WriteLine("File not found loading " + filename + " in loadLoYMap", LogLevel.Info);
                return false;
            }
            try { tr = new StreamReader(File.OpenRead(filename)); }
            catch (System.IO.FileNotFoundException)
            {
                LogLib.WriteLine("File not found loading " + filename + " in loadLoYMap", LogLevel.Info);
                return false;
            }
            LogLib.WriteLine("Loading Zone Map (LoY): " + filename, LogLevel.Info);

            int lineCount = 0;
            while ((line = tr.ReadLine()) != null)
            {
                curLine++;

                try
                {
                    lineCount++;
                    if (line != "")
                    {
                        if ((tok = getnexttoken(ref line, ' ')) == null)
                        {
                            LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invalid format and will be ignored.", curLine, filename), LogLevel.Warning);
                        }
                        else
                        {
                            if (tok == "L")
                            {
                                MapLine work = new MapLine();
                                MapPoint point1 = new MapPoint();
                                MapPoint point2 = new MapPoint();

                                bool bOK = true;
                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point1.x = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point1.y = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point1.z = (int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point2.x = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point2.y = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    point2.z = (int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                int r = 0, g = 0, b = 0;
                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    r = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    g = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    b = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK)
                                {
                                    work.color = new Pen(new SolidBrush(Color.FromArgb(r, g, b)));
                                    work.aPoints.Add(point1);
                                    work.aPoints.Add(point2);
                                    work.linePoints = new PointF[2];
                                    work.linePoints[0] = new PointF(point1.x, point1.y);
                                    work.linePoints[1] = new PointF(point2.x, point2.y);
                                    lines.Add(work);
                                    numlines++;
                                }
                                else
                                    LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invalid format and will be ignored.", curLine, filename), LogLevel.Warning);
                            }
                            else if (tok == "P")
                            {
                                MapText work = new MapText();

                                bool bOK = true;
                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.x = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.y = -(int)float.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                {
                                    work.z = (int)float.Parse(tok, NumFormat);
                                }
                                else
                                    bOK = false;

                                int r = 0, g = 0, b = 0;
                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    r = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    g = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    b = int.Parse(tok, NumFormat);
                                else
                                    bOK = false;

                                work.color = new SolidBrush(Color.FromArgb(r, g, b));

                                if ((tok = getnexttoken(ref line, ',')) != null)
                                {
                                    // This is text size
                                    // 1 - small
                                    // 2 - medium
                                    // 3 - large
                                    int text_size = 2;
                                    text_size = int.Parse(tok, NumFormat);
                                    if (text_size > 0 && text_size <= 3)
                                        work.size = text_size;
                                }
                                else
                                    bOK = false;

                                if (bOK && (tok = getnexttoken(ref line, ',')) != null)
                                    work.text = tok;
                                else
                                    bOK = false;

                                if (bOK)
                                {
                                    texts.Add(work);
                                    numtexts++;
                                }
                                else
                                    LogLib.WriteLine(string.Format("Warning - Line {0} of map '{1}' has an invlaid format and will be ignored.", curLine, filename), LogLevel.Warning);
                            }
                        }
                    }
                }
                catch (Exception ex) { LogLib.WriteLine("Error in loadLoYMap() Line: " + lineCount + " : ", ex); }
            }

            LogLib.WriteLine(curLine + " lines processed.", LogLevel.Debug);
            LogLib.WriteLine("Loaded " + lines.Count + " lines", LogLevel.Debug);

            tr.Close();

            if (numtexts > 0 || lineCount > 0)
            {
                //longname = filename;
                shortname = Path.GetFileNameWithoutExtension(filename);
                if (shortname.IndexOf("_") > 0)
                    shortname = shortname.Substring(0, shortname.Length - 2);
                longname = shortname;
                calcExtents();
                return true;
            }
            else
                return false;
        }

        private static PointF[] ToLinePoints(ArrayList points)
        {
            PointF[] result = new PointF[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                MapPoint p = (MapPoint)points[i];
                result[i] = new PointF(p.x, p.y);
            }
            return result;
        }

        public static string getnexttoken(ref string s, char seperator)
        {
            int c = 0;
            string token = "";

            if (s.Length == 0)
            {
                //LogLib.WriteLine(" # string empty",LogLevel.DebugHeavy);
                return null;
            }

            while (c < s.Length && s[c] != seperator)
            {
                token += s[c];
                c++;
            }
            c++;

            if (c == s.Length + 1)
                s = "";
            else
                s = s.Substring(c, s.Length - c);

            //LogLib.WriteLine(" # > '"+token,LogLevel.DebugHeavy);

            return token;
        }

        public void OptimizeMap()
        {
            if (lines == null)
                return;
            ArrayList linesToRemove = new ArrayList();
            Pen thisColor = null;
            Pen lastColor = null;
            MapLine thisline = null;
            MapLine lastline = null;
            MapPoint thisprev = null;
            MapPoint thispoint = null;
            MapPoint thisnext = null;
            int thiscount = 0;
            MapPoint lastpoint = null;
            MapPoint lastprev = null;
            MapPoint lastnext = null;
            int lastcount = 0;
            float prod;
            int droppoint = 0;
            int pointsdrop = 0;
            foreach (MapLine line in lines)
            {
                thisline = line;
                if (thisline != null && lastline != null)
                {
                    thiscount = thisline.aPoints.Count;
                    thispoint = (MapPoint)thisline.aPoints[0];
                    thisnext = (MapPoint)thisline.aPoints[1];
                    thisColor = thisline.color;
                    lastcount = lastline.aPoints.Count;
                    lastpoint = (MapPoint)lastline.aPoints[lastcount - 1];
                    lastprev = (MapPoint)lastline.aPoints[lastcount - 2];
                    lastColor = lastline.color;

                    if (lastpoint.x == thispoint.x && lastpoint.y == thispoint.y && lastpoint.z == thispoint.z && thisColor.Color == lastColor.Color)
                    {
                        prod = 0f;
                        droppoint = 0;
                        // Take Dot Product to see if lines have 0 degrees between angle
                        // Basic Dot Product, where varies from -1 at 180 degrees to 1 at 0 degrees
                        if ((thiscount > 1) && (lastcount > 1))
                        {
                            prod = CalcDotProduct(lastprev.x, lastprev.y, lastprev.z, thispoint.x, thispoint.y, thispoint.z, thisnext.x, thisnext.y, thisnext.z);
                            if (prod > 0.9999f)
                            {
                                pointsdrop++;
                                droppoint = 1;
                            }
                        }
                        // Second Line Starts at End of First Line
                        lastline.linePoints = new PointF[thiscount + lastcount - 1 - droppoint];
                        for (int p = 0; p < (lastcount - droppoint); p++)
                        {
                            MapPoint tmp = (MapPoint)lastline.aPoints[p];
                            lastline.linePoints[p] = new PointF(tmp.x, tmp.y);
                        }
                        if (droppoint == 1)
                            lastline.aPoints.RemoveAt(lastcount - 1);
                        for (int p = 1; p < thiscount; p++)
                        {
                            MapPoint tmp = (MapPoint)thisline.aPoints[p];
                            lastline.linePoints[p + lastcount - 1 - droppoint] = new PointF(tmp.x, tmp.y);
                            MapPoint temp = new MapPoint();
                            temp.x = tmp.x;
                            temp.y = tmp.y;
                            temp.z = tmp.z;
                            lastline.aPoints.Add(temp);
                        }
                        linesToRemove.Add(thisline);
                        thisline = lastline;
                    }
                    else
                    {
                        prod = 0.0f;
                        droppoint = 0;
                        thispoint = (MapPoint)thisline.aPoints[thiscount - 1];
                        thisprev = (MapPoint)thisline.aPoints[thiscount - 2];
                        lastpoint = (MapPoint)lastline.aPoints[0];
                        lastnext = (MapPoint)lastline.aPoints[1];
                        if (lastpoint.x == thispoint.x && lastpoint.y == thispoint.y && lastpoint.z == thispoint.z && thisColor.Color == lastColor.Color)
                        {
                            prod = CalcDotProduct(thisprev.x, thisprev.y, thisprev.z, thispoint.x, thispoint.y, thispoint.z, lastnext.x, lastnext.y, lastnext.z);
                            if (prod > 0.9999f)
                            {
                                pointsdrop++;
                                droppoint = 1;
                                // look here
                                //prod = 1.0f;
                            }
                            // Second Line is at beginning of first line
                            lastline.linePoints = new PointF[thiscount + lastcount - 1 - droppoint];
                            if (droppoint == 1)
                                lastline.aPoints.RemoveAt(0);
                            for (int p = 0; p < (thiscount - 1); p++)
                            {
                                MapPoint tmp = (MapPoint)thisline.aPoints[p];
                                MapPoint temp = new MapPoint();
                                temp.x = tmp.x;
                                temp.y = tmp.y;
                                temp.z = tmp.z;
                                lastline.aPoints.Insert(p, temp);
                            }
                            thiscount = lastline.aPoints.Count;
                            for (int p = 0; p < thiscount; p++)
                            {
                                MapPoint tmp = (MapPoint)lastline.aPoints[p];
                                lastline.linePoints[p] = new PointF(tmp.x, tmp.y);
                            }
                            linesToRemove.Add(thisline);
                            thisline = lastline;
                        }
                    }
                }
                lastline = thisline;
            }
            foreach (MapLine lineToRemove in linesToRemove) lines.Remove(lineToRemove);
            foreach (MapLine line in lines)
            {
                line.maxZ = line.minZ = line.Point(0).z;
                for (int j = 1; j < line.aPoints.Count; j++)
                {
                    if (line.minZ > line.Point(j).z)
                        line.minZ = line.Point(j).z;
                    if (line.maxZ < line.Point(j).z)
                        line.maxZ = line.Point(j).z;
                }
            }
            // Put in offsets for use when drawing text on map, for duplicate text at same location
            int index = 0;
            foreach (MapText tex1 in texts)
            {
                int index2 = 0;
                foreach (MapText tex2 in texts)
                {
                    if (index2 > index && tex1.x == tex2.x && tex1.y == tex2.y && tex1.z == tex2.z && tex1.text != tex2.text)
                    {
                        tex2.offset = tex1.offset + (int)(2.0f * settings.MapLabelFontSize);
                    }
                    index2++;
                }
                index++;
            }
        }

        public static float CalcDotProduct(float x1, float y1, float z1, float x2, float y2, float z2, float x3, float y3, float z3)
        {
            double lenV1;
            double lenV2;
            double lenV3;
            //double dotprod;
            if ((x1 == x2 && y1 == y2 && z1 == z2) || (x2 == x3 && y2 == y3 && z2 == z3))
                return 1.0f;
            lenV1 = Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1) + (z2 - z1) * (z2 - z1));
            lenV2 = Math.Sqrt((x3 - x2) * (x3 - x2) + (y3 - y2) * (y3 - y2) + (z3 - z2) * (z3 - z2));
            lenV3 = Math.Sqrt((x3 - x1) * (x3 - x1) + (y3 - y1) * (y3 - y1) + (z3 - z1) * (z3 - z1));
            // dotprod =(((x2 - x1)/lenV1 * (x3-x2)/lenV2) + ((y2 - y1)/lenV1 * (y3-y2)/lenV2) + ((z2 - z1)/lenV1 * (z3-z2)/lenV2));

            return (float)(lenV3 / (lenV1 + lenV2));
        }

        public void CalculateMapLinePens()
        {
            if (lines == null)
                return;
            Pen darkpen = new Pen(Color.Black);
            foreach (MapLine line in lines)
            {
                if (settings.ForceDistinct)
                {
                    line.draw_color = MapColors.GetDistinctColor(darkpen, settings.BackColor);
                    line.fade_color = new Pen(Color.FromArgb((int)(settings.FadedLines * 255 / 100), line.draw_color.Color));
                }
                else
                {
                    line.draw_color = MapColors.GetDistinctColor(new Pen(line.color.Color), settings.BackColor);
                    line.fade_color = new Pen(Color.FromArgb((int)(settings.FadedLines * 255 / 100), line.draw_color.Color));
                }
            }
            SolidBrush distinctbrush = new SolidBrush(Color.Black);
            foreach (MapText t in texts)
            {
                if (settings.ForceDistinctText)
                    t.draw_color = MapColors.GetDistinctColor(distinctbrush, settings.BackColor);
                else
                    t.draw_color = MapColors.GetDistinctColor(t.color, settings.BackColor);
                t.draw_pen = new Pen(t.draw_color.Color);
            }
        }

        /// <summary>Grows the bounds to include a position, ignoring ones that are far outside any zone.</summary>
        public void ExpandTo(float x, float y)
        {
            if ((minx > x) && (x > -20000)) minx = x;
            if ((maxx < x) && (x < 20000)) maxx = x;
            if ((miny > y) && (y > -20000)) miny = y;
            if ((maxy < y) && (y < 20000)) maxy = y;
        }
    }
}
