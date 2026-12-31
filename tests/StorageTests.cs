using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using MyDay;

internal static class StorageTests
{
    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Storage check failed");
    }

    private static void ExpectFailure<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    private static void Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "MyDay-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Мои дела.xml");
        string broken = Path.Combine(folder, "broken.xml");
        try
        {
            Check(Storage.Load(path).Count == 0 && !File.Exists(path));
            var first = new Entry
            {
                Id = "1", Title = "Печенье <орехи> & \"чай\" ☕", Day = new DateTime(2028, 2, 29),
                Time = "07:03", Important = true
            };
            var items = new List<Entry>
            {
                first, new Entry { Id = "2", Title = "Спорт", Day = first.Day.AddDays(1), Done = true }
            };
            Storage.Save(path, items);
            var saved = Storage.Load(path);
            Check(saved.Count == 2 && saved[0].Id == first.Id && saved[0].Title == first.Title
                && saved[0].Day == first.Day && saved[0].Time == first.Time
                && saved[0].Important && !saved[0].Done && saved[1].Done
                && saved[1].Time == "" && !saved[1].Important);

            first.Done = true;
            Storage.Save(path, items);
            Check(Storage.Load(path)[0].Done);

            string original = File.ReadAllText(path);
            first.Time = "24:01";
            ExpectFailure<InvalidDataException>(() => Storage.Save(path, items));
            first.Time = "23:59";
            items.Add(first);
            ExpectFailure<InvalidDataException>(() => Storage.Save(path, items));
            items.RemoveAt(2);
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                ExpectFailure<IOException>(() => Storage.Load(path));
                ExpectFailure<IOException>(() => Storage.Save(path, items));
            }
            Check(File.ReadAllText(path) == original && Directory.GetFiles(folder).Length == 1);

            File.WriteAllText(broken, "<planner");
            ExpectFailure<XmlException>(() => Storage.Load(broken));
            ExpectFailure<XmlException>(() => Storage.Save(broken, items));
            Check(File.ReadAllText(broken) == "<planner" && Directory.GetFiles(folder).Length == 2);

            Storage.Save(path, new List<Entry>());
            Check(Storage.Load(path).Count == 0);
            Console.WriteLine("Storage tests passed.");
        }
        finally
        {
            File.Delete(path);
            File.Delete(broken);
            Directory.Delete(folder);
        }
    }
}

