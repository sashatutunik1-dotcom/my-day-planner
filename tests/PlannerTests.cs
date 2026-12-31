using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MyDay
{
    internal static class PlannerTests
    {
        static Window win;
        static T Get<T>(string name) where T:FrameworkElement { return (T)win.FindName(name); }
        static void Assert(bool ok,string label) { if(!ok) throw new Exception(label); }
        static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b)); Pump(); }
        static void Press(string name) { Click(Get<Button>(name)); }
        static void Type(string name,string text) { Get<TextBox>(name).Text=text; }
        static void Pump()
        {
            win.UpdateLayout();
            win.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
        }
        static void Add(string task,string time)
        {
            Type("Draft",task);
            Type("At",time);
            Press("Add");
        }

        static UIElementCollection Rows { get {return Get<StackPanel>("Rows").Children;} }
        static Entry Row(int i) { return (Entry)((Border)Rows[i]).Tag; }
        static void RowAction(int index, int button)
        {
            var dock=(DockPanel)((Border)Rows[index]).Child;
            Click(dock.Children.OfType<Button>().ElementAt(button));
        }
        static void Capture(string name, FrameworkElement element = null)
        {
            string folder=Environment.GetEnvironmentVariable("MYDAY_PREVIEW");
            if (String.IsNullOrEmpty(folder)) return;
            Pump();
            var view = element ?? (Grid)win.Content;
            var bitmap = new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(view);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream=File.Open(Path.Combine(folder,name+".png"), FileMode.CreateNew)) encoder.Save(stream);
        }
        static void Prepare(Planner planner)
        {
            win=planner.View;
            win.WindowStartupLocation=WindowStartupLocation.Manual;
            win.Left=-24000;
            win.Top=-24000;
            win.ShowInTaskbar=false;
            win.ShowActivated=false;
            win.Show();
            Pump();
        }
        [STAThread]
        static int Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            var application=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var day=new DateTime(2026,12,31);
                var p=new Planner(file,day);
                Prepare(p);
                Assert(Rows.Count==0 && !File.Exists(file),"No demo data");
                Capture("empty");
                Add("  ","");
                Assert(Rows.Count==0 && Get<Border>("Notice").IsVisible,"Blank title");
                Add("Неверное время","25:33");
                Assert(Rows.Count==0 && !File.Exists(file),"Invalid time");
                Press("Dismiss");
                Add("Проверка","9");
                Assert(Rows.Count==1 && Row(0).Time=="09:00","Hour only");
                RowAction(0,1);
                Add("Проверка","930");
                Assert(Rows.Count==1 && Row(0).Time=="09:30","Three digits");
                RowAction(0,1);
                Add("Купить мандарины","1730");
                Assert(Rows.Count==1 && Row(0).Time=="17:30","Time shortcut");
                Press("Pin");
                Add("Позвонить родителям","10:00");
                Add("Составить планы на январь","");
                Add("Забрать заказ","9:30");
                Assert(Rows.Count==4 && Row(0).Important && Row(1).Time=="09:30" && !Row(2).Important,"Order");
                RowAction(1,0);
                Assert(Row(3).Done && Row(3).Time=="09:30","Completed task");
                System.Windows.Input.Keyboard.ClearFocus();
                Capture("planner");
                Press("Completed");
                Assert(Rows.Count==1 && Row(0).Done,"Completed filter");
                Press("Active");
                Assert(Rows.Count==3,"Active filter");
                Press("All");
                RowAction(0,3);
                Assert(!Row(0).Important,"Star off");
                RowAction(0,3);
                RowAction(1,1);
                Assert(Rows.Count==3 && Storage.Load(file).Count==3,"Delete");
                Press("Undo");
                Assert(Rows.Count==4 && Row(1).Title=="Купить мандарины","Undo");
                RowAction(1,2);
                Capture("edit");
                Type("EditTitle","Отменить");
                Press("Cancel");
                Assert(Row(1).Title=="Купить мандарины","Cancel edit");
                RowAction(1,2);
                Type("EditTitle","  Поездка  ");
                Type("EditTime","27:44");
                Press("Confirm");
                Assert(Get<Grid>("Overlay").IsVisible && Row(1).Title=="Купить мандарины","Invalid edited time");
                Type("EditTime","08:20");
                Get<DatePicker>("EditDay").SelectedDate=day.AddDays(1);
                Press("Confirm");
                Assert(Rows.Count==1 && Row(0).Title=="Поездка" && Row(0).Time=="08:20" && Row(0).Day.Year==2027,"Edit and reschedule");
                Press("Next");
                Assert(Rows.Count==0,"Next week");
                Press("Previous");
                Assert(Rows.Count==1,"Previous week");
                Press("Today");
                Assert(Rows.Count==3,"Today");
                Click((Button)Get<UniformGrid>("Week").Children[4]);
                Assert(Row(0).Day==day.AddDays(1),"Select Friday");
                Press("Today");
                Press("Month");
                var jump=Get<DatePicker>("Jump");
                Assert(jump.IsDropDownOpen,"Calendar opens");
                var calendar = PresentationSource.CurrentSources.OfType<PresentationSource>()
                    .Select(x=>x.RootVisual as FrameworkElement).FirstOrDefault(x=>x!=null && x!=win && x.ActualWidth>0);
                if (calendar!=null)
                {
                    Assert(calendar.IsHitTestVisible && calendar.IsEnabled,"Calendar clickable");
                    Capture("month",calendar);
                }
                jump.SelectedDate=day.AddDays(1);
                jump.IsDropDownOpen=false;
                Pump();
                Assert(Rows.Count==1,"Calendar date");
                Press("Today");
                p.NewDay(new DateTime(2029,9,30));
                Capture("long");
                p.NewDay(day);
                win.Width=690; win.Height=555;
                Pump();
                Capture("small");
                Add(new string('Я',240),"23:59");
                Assert(Rows.Count==4 && Row(1).Title.Length==240,"Long text");
                RowAction(1,1);
                Assert(Rows.Count==3,"Remove long text");
                Press("Dismiss");
                p.NewDay(day.AddDays(1));
                Assert(Row(0).Title=="Поездка","Midnight");
                win.Close();
                Prepare(new Planner(file,day));
                Assert(Rows.Count==3 && Row(2).Done && Row(0).Important,"Reopen");
                using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None))
                {
                    Add("Не записано","");
                    Assert(Rows.Count==3 && Get<TextBox>("Draft").Text=="Не записано" && Get<Border>("Notice").IsVisible,"Failed save retains edits");
                }
                Assert(Storage.Load(file).Count==4,"Intact file");
                Console.WriteLine("Planner UI tests passed.");
                return 0;
            }
            catch(Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
            finally
            {
                if(win!=null && win.IsLoaded) win.Close();
                application.Shutdown();
                if (File.Exists(file)) File.Delete(file);
            }
        }
    }
}