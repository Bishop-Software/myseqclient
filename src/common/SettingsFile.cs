using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Structures
{
    /// <summary>
    /// Reads and writes the settings files. Each field of a settings class is saved under its own name, so
    /// fields can be added or removed. Renaming one, or changing its type, loses the value users have saved.
    /// </summary>
    internal static class SettingsFile
    {
        private const int MaxAttempts = 20;

        private const int RetryDelayMs = 100;

        private static readonly JsonSerializer Serializer = JsonSerializer.Create(
            new JsonSerializerSettings { Converters = { new StringEnumConverter() } });

        public static void Save(string filename, object settings)
        {
            var json = new JObject();
            foreach (FieldInfo field in Fields(settings))
            {
                object value = field.GetValue(settings);
                json[field.Name] = value == null ? JValue.CreateNull() : JToken.FromObject(value, Serializer);
            }
            Write(filename, Encoding.UTF8.GetBytes(json.ToString()));
        }

        /// <summary>
        /// Reads the settings, or takes them from the file of an older version if they were not saved in the
        /// new format yet. The old file is not changed. Settings that are missing or not valid keep their value.
        /// </summary>
        /// <returns>False if there was nothing to read.</returns>
        public static bool Load(string filename, string oldFilename, object settings)
        {
            if (File.Exists(filename))
            {
                try
                {
                    LoadJson(filename, settings);
                    return true;
                }
                catch (JsonException ex)
                {
                    LogLib.WriteLine("The settings file is damaged: " + filename, ex);
                }
                catch (Exception ex)
                {
                    LogLib.WriteLine("The settings file could not be read: " + filename, ex);
                    return false;
                }
            }

            if (!File.Exists(oldFilename))
                return false;

            try
            {
                return LoadSoap(oldFilename, settings);
            }
            catch (Exception ex)
            {
                LogLib.WriteLine("The old settings file could not be read: " + oldFilename, ex);
                return false;
            }
        }

        // All running copies share these files, so wait briefly if another one has the file open.
        public static void Write(string filename, byte[] contents)
        {
            WaitForFile(() => { File.WriteAllBytes(filename, contents); return true; });
        }

        private static T WaitForFile<T>(Func<T> action)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return action();
                }
                catch (IOException) when (attempt < MaxAttempts)
                {
                    System.Threading.Thread.Sleep(RetryDelayMs);
                }
            }
        }

        private static IEnumerable<FieldInfo> Fields(object settings) =>
            settings.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private static void SetField(object settings, FieldInfo field, Func<object> read)
        {
            try
            {
                field.SetValue(settings, read());
            }
            catch (Exception ex)
            {
                LogLib.WriteLine("Ignored a setting that is not valid: " + field.Name, ex);
            }
        }

        private static void LoadJson(string filename, object settings)
        {
            string text = WaitForFile(() => File.ReadAllText(filename));

            JObject json;
            // Text that looks like a date must stay as it is.
            using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                json = JObject.Load(reader);

            foreach (FieldInfo field in Fields(settings))
            {
                JToken value = json[field.Name];
                if (value != null && value.Type != JTokenType.Null)
                    SetField(settings, field, () => value.ToObject(field.FieldType, Serializer));
            }
        }

        #region Files from versions that used SoapFormatter

        // Newer .NET has no SoapFormatter, so these files are read as plain XML.
        private static bool LoadSoap(string filename, object settings)
        {
            Dictionary<string, FieldInfo> fields = Fields(settings).ToDictionary(f => f.Name);
            // Text that is used more than once is only written the first time, with an id.
            var texts = new Dictionary<string, string>();
            bool found = false;

            byte[] contents = WaitForFile(() => File.ReadAllBytes(filename));
            using (XmlReader reader = XmlReader.Create(new MemoryStream(contents), new XmlReaderSettings { CheckCharacters = false }))
            {
                try
                {
                    // The settings are in Envelope/Body/<class name>.
                    while (reader.Read() && !(reader.NodeType == XmlNodeType.Element && reader.Depth == 3))
                    {
                    }

                    while (!reader.EOF && reader.Depth == 3)
                    {
                        if (reader.NodeType != XmlNodeType.Element)
                        {
                            reader.Read();
                            continue;
                        }

                        var element = (XElement)XNode.ReadFrom(reader);
                        foreach (XElement e in element.DescendantsAndSelf())
                            if (e.Attribute("id") is XAttribute id)
                                texts[id.Value] = e.Value;

                        if (fields.TryGetValue(element.Name.LocalName, out FieldInfo field) && !IsNull(element))
                        {
                            SetField(settings, field, () => SoapValue(element, field.FieldType, texts));
                            found = true;
                        }
                    }
                }
                catch (XmlException ex)
                {
                    LogLib.WriteLine("The old settings file is damaged. The settings before the damage were kept: " + filename, ex);
                }
            }

            return found;
        }

        private static bool IsNull(XElement element) => element.Attributes().Any(a => a.Name.LocalName == "null");

        private static object SoapValue(XElement element, Type type, Dictionary<string, string> texts)
        {
            if (type == typeof(string))
                return SoapText(element, texts);
            if (type == typeof(Size))
                return new Size(SoapInt(element, "width"), SoapInt(element, "height"));
            if (type == typeof(Point))
                return new Point(SoapInt(element, "x"), SoapInt(element, "y"));
            if (type == typeof(Color))
                return SoapColor(element, texts);
            if (type.IsEnum)
                return Enum.Parse(type, element.Value);
            return Convert.ChangeType(element.Value, type, CultureInfo.InvariantCulture);
        }

        private static string SoapText(XElement element, Dictionary<string, string> texts)
        {
            XAttribute reference = element.Attribute("href");
            return reference == null ? element.Value : texts[reference.Value.TrimStart('#')];
        }

        private static int SoapInt(XElement parent, string name) =>
            int.Parse(Part(parent, name).Value, CultureInfo.InvariantCulture);

        // The private fields of Color: state says which of the others is used.
        private static Color SoapColor(XElement element, Dictionary<string, string> texts)
        {
            const int known = 1, argb = 2, named = 8;

            int state = SoapInt(element, "state");
            if ((state & known) != 0)
                return Color.FromKnownColor((KnownColor)SoapInt(element, "knownColor"));
            if ((state & argb) != 0)
                return Color.FromArgb(unchecked((int)long.Parse(Part(element, "value").Value, CultureInfo.InvariantCulture)));
            if ((state & named) != 0)
                return Color.FromName(SoapText(Part(element, "name"), texts));
            return Color.Empty;
        }

        private static XElement Part(XElement parent, string name) =>
            parent.Element(name) ?? throw new FormatException("There is no " + name + " in " + parent.Name.LocalName);

        #endregion
    }
}
