using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;

namespace MyDay
{
    internal sealed class Entry
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public DateTime Day { get; set; }
        public string Time { get; set; }
        public bool Done { get; set; }
        public bool Important { get; set; }

        public Entry()
        {
            Time = "";
        }
    }

    internal static class Storage
    {
        private const string DateFormat = "yyyy-MM-dd";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static List<Entry> Load(string path)
        {
            try { return Read(path); }
            catch (FileNotFoundException) { return new List<Entry>(); }
        }

        private static List<Entry> Read(string path)
        {
            var document = new XmlDocument { XmlResolver = null };
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
            using (var stream = File.OpenRead(path))
            using (var reader = XmlReader.Create(stream, settings))
                document.Load(reader);

            var root = document.DocumentElement;
            if (root == null || root.Name != "planner" || root.Attributes.Count != 1
                || root.GetAttribute("version") != "1")
                throw new InvalidDataException("Неизвестный формат файла планера.");

            var entries = new List<Entry>();
            var ids = new HashSet<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                var task = node as XmlElement;
                if (task == null || task.Name != "task" || task.HasChildNodes
                    || task.Attributes.Count != 6 || !task.HasAttribute("time"))
                    throw new InvalidDataException("Неверная структура записи.");

                string id = task.GetAttribute("id");
                string title = task.GetAttribute("title");
                string time = task.GetAttribute("time");
                DateTime day, clock;
                if (String.IsNullOrWhiteSpace(id) || !ids.Add(id) || String.IsNullOrWhiteSpace(title)
                    || !DateTime.TryParseExact(task.GetAttribute("day"), DateFormat, Invariant,
                                               DateTimeStyles.None, out day)
                    || (time != "" && !DateTime.TryParseExact(time, "HH:mm", Invariant,
                                                               DateTimeStyles.None, out clock)))
                    throw new InvalidDataException("Проверьте номер, название, дату и время дела.");

                entries.Add(new Entry
                {
                    Id = id, Title = title, Day = day, Time = time,
                    Done = XmlConvert.ToBoolean(task.GetAttribute("done")),
                    Important = XmlConvert.ToBoolean(task.GetAttribute("important"))
                });
            }
            return entries;
        }

        public static void Save(string path, List<Entry> items)
        {
            path = Path.GetFullPath(path);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool created = false;
            try
            {
                // Проверяем новую копию на том же диске до замены основного файла.
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Indent = true }))
                    {
                        writer.WriteStartElement("planner");
                        writer.WriteAttributeString("version", "1");
                        foreach (var item in items)
                        {
                            writer.WriteStartElement("task");
                            writer.WriteAttributeString("id", item.Id);
                            writer.WriteAttributeString("title", item.Title);
                            writer.WriteAttributeString("day", item.Day.ToString(DateFormat, Invariant));
                            writer.WriteAttributeString("time", item.Time);
                            writer.WriteAttributeString("done", XmlConvert.ToString(item.Done));
                            writer.WriteAttributeString("important", XmlConvert.ToString(item.Important));
                            writer.WriteEndElement();
                        }
                        writer.WriteEndElement();
                    }
                    stream.Flush(true);
                }
                Read(temp);

                // Отказываемся затирать файл, если он повреждён или недоступен.
                bool exists = true;
                try { Read(path); }
                catch (FileNotFoundException) { exists = false; }

                if (exists) File.Replace(temp, path, null);
                else File.Move(temp, path);
                created = false;
            }
            finally
            {
                if (created) File.Delete(temp);
            }
        }
    }
}

