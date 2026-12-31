using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Reflection;
using System.Globalization;

[assembly: AssemblyTitle("Мой день")]
[assembly: AssemblyProduct("Мой день")]
[assembly: AssemblyDescription("Планер на каждый день")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace MyDay
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            // Два открытых окна не должны записывать разные списки в один файл.
            bool first;
            using (var guard = new Mutex(true, @"Local\MyDayPlanner-97D2B3CE", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Планер уже открыт. Выберите его на панели задач.", "Мой день");
                    return;
                }
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Мои дела.xml");
                try
                {
                    var app = new Application();
                    var planner = new Planner(path, DateTime.Today);
                    var window = planner.View;
                    window.Height = Math.Min(window.Height, SystemParameters.WorkArea.Height);
                    window.Width = Math.Min(window.Width, SystemParameters.WorkArea.Width);
                    app.Run(window);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось открыть планер. Проверьте доступ к папке и файлу «Мои дела.xml».\n\n" +
                        ex.GetBaseException().Message, "Мой день", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }
    }
}