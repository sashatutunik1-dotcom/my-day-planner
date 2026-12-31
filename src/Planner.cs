using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace MyDay
{
    internal sealed partial class Planner
    {
        static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        static readonly DateTime FirstDay = new DateTime(1900,1,1);
        static readonly DateTime LastDay = new DateTime(9998,12,31);
        public readonly Window View;
        readonly string file;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        List<Entry> entries;
        DateTime day, today;
        bool pinned;
        int filter;
        Entry editing, removed;
        int removedIndex;
        T Find<T>(string name) where T : FrameworkElement { return (T)View.FindName(name); }
        Button ButtonOf(string name) { return Find<Button>(name); }
        TextBox Input(string name) { return Find<TextBox>(name); }
        TextBlock Text(string name) { return Find<TextBlock>(name); }
        void Show(string name, bool on) { Find<FrameworkElement>(name).Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
        void When(string name, Action click) { ButtonOf(name).Click += delegate { click(); }; }

        public Planner(string path, DateTime start)
        {
            file = path;
            entries = Storage.Load(file);
            using (var resource = typeof(Planner).Assembly.GetManifestResourceStream("Planner.xaml"))
                View = (Window)XamlReader.Load(resource);
            var logo = Art.Logo();
            View.Icon = logo;
            Find<Image>("MiniLogo").Source = logo;
            Find<Image>("Scene").Source = Art.Landscape();
            Find<Image>("Notes").Source = Art.Notebook();
            day = today = start.Date;
            foreach (var date in new[] { Find<DatePicker>("Jump"), Find<DatePicker>("EditDay") })
            {
                date.DisplayDateStart = FirstDay;
                date.DisplayDateEnd = LastDay;
            }
            var jump = Find<DatePicker>("Jump");
            When("Month", delegate {
                jump.SelectedDate = jump.DisplayDate = day;
                jump.IsDropDownOpen = true;
            });
            jump.CalendarClosed += delegate {
                if (jump.SelectedDate.HasValue) SelectDay(jump.SelectedDate.Value);
            };
            When("Previous", delegate { SelectDay(day.AddDays(-7)); });
            When("Next", delegate { SelectDay(day.AddDays(7)); });
            When("Today", delegate { SelectDay(today); });
            When("All", delegate { Filter(0); });
            When("Active", delegate { Filter(1); });
            When("Completed", delegate { Filter(2); });
            When("Add", Add);
            When("Pin", delegate { SetPinned(!pinned); });
            When("Dismiss", Dismiss);
            When("Undo", Undo);
            When("Cancel", CloseEditor);
            When("Confirm", Confirm);
            Input("Draft").TextChanged += delegate { Show("Hint", Input("Draft").Text.Length == 0); };
            Input("At").TextChanged += delegate { Show("TimeHint", Input("At").Text.Length == 0); };
            foreach (string name in new[] { "Draft", "At" })
                Input(name).KeyDown += delegate(object s, KeyEventArgs e) {
                    if(e.Key == Key.Enter) { e.Handled = true; Add(); }
                };
            View.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (editing != null)
                {
                    if (e.Key == Key.Escape) { e.Handled = true; CloseEditor(); }
                    else if (e.Key == Key.Enter && e.OriginalSource is TextBox) { e.Handled = true; Confirm(); }
                }
                else if (e.Key == Key.Escape) Dismiss();
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
                { e.Handled = true; Input("Draft").Focus(); }
            };
            View.Loaded += delegate { Input("Draft").Focus(); timer.Start(); };
            View.Closed += delegate { timer.Stop(); };
            timer.Tick += delegate { NewDay(DateTime.Today); };
            View.SizeChanged += delegate { Resize(); };
            SetPinned(false);
            Render();
        }

        internal void NewDay(DateTime now)
        {
            if (today == now.Date) return;
            bool follow = day == today && editing == null && Input("Draft").Text == "" && Input("At").Text == "";
            today = now.Date;
            if (follow) SelectDay(today); else Render();
        }

        void SelectDay(DateTime selected)
        {
            if (selected < FirstDay) selected = FirstDay;
            if (selected > LastDay) selected = LastDay;
            day = selected.Date;
            Filter(0);
        }

        void Filter(int mode)
        {
            filter = mode;
            Render();
            Find<ScrollViewer>("Scroller").ScrollToTop();
        }

        static string ReadTime(string text)
        {
            text = text.Trim().Replace('.',':');
            if (text == "") return "";
            if (text.Length == 3 && !text.Contains(":")) text = "0" + text;
            if (text.Length == 4 && !text.Contains(":")) text = text.Insert(2, ":");
            DateTime result;
            if (!DateTime.TryParseExact(text, new[] {"H:mm","HH:mm","%H","HH"},
                    CultureInfo.InvariantCulture,DateTimeStyles.None,out result)) return null;
            return result.ToString("HH:mm",CultureInfo.InvariantCulture);
        }

        bool Validate(string titleName, string timeName, out string title, out string time)
        {
            title = Input(titleName).Text.Trim();
            time = ReadTime(Input(timeName).Text);
            if (title == "")
            {
                Warn("Введите название дела.");
                Input(titleName).Focus();
                return false;
            }
            if (time == null)
            {
                Warn("Укажите время от 00:00 до 23:59 или оставьте поле пустым.");
                Input(timeName).Focus();
                Input(timeName).SelectAll();
                return false;
            }
            return true;
        }

        // Показываем результат только после успешной записи на диск.
        bool Commit(List<Entry> next)
        {
            try { Storage.Save(file, next); }
            catch (Exception ex)
            {
                Warn("Дело не сохранено. Проверьте доступ к файлу «Мои дела.xml». " + ex.Message);
                return false;
            }
            entries = next;
            Dismiss();
            return true;
        }

        void Add()
        {
            string title, time;
            if (!Validate("Draft", "At", out title, out time)) return;
            var item = new Entry { Id = Guid.NewGuid().ToString("N"), Title = title, Day = day, Time = time, Important = pinned };
            var next = new List<Entry>(entries) { item };
            if (!Commit(next)) return;
            Input("Draft").Clear();
            Input("At").Clear();
            SetPinned(false);
            Filter(0);
            Input("Draft").Focus();
            var row = Find<StackPanel>("Rows").Children.OfType<Border>().First(x => x.Tag == item);
            row.UpdateLayout();
            row.BringIntoView();
        }

        static Entry Copy(Entry item)
        {
            return new Entry { Id = item.Id, Title = item.Title, Day = item.Day, Done = item.Done,
                Time = item.Time, Important = item.Important };
        }

        void Toggle(Entry item, bool star)
        {
            var next = new List<Entry>(entries);
            var changed = Copy(item);
            if (star) changed.Important = !changed.Important;
            else changed.Done = !changed.Done;
            next[entries.IndexOf(item)] = changed;
            if (Commit(next)) Render();
        }

        void Delete(Entry item)
        {
            var next = new List<Entry>(entries);
            int index = next.IndexOf(item);
            next.RemoveAt(index);
            if (!Commit(next)) return;
            removed = item;
            removedIndex = index;
            Render();
            Text("NoticeText").Text = "Дело удалено";
            Show("Notice",true);
            Show("Undo",true);
        }

        void Undo()
        {
            if (removed == null) return;
            var next = new List<Entry>(entries);
            next.Insert(removedIndex, removed);
            var original = removed.Day;
            if (Commit(next)) SelectDay(original);
        }

        void Warn(string message)
        {
            if (editing != null) Text("Error").Text = message;
            else
            {
                Text("NoticeText").Text = message;
                Show("Undo",removed != null);
                Show("Notice",true);
            }
        }

        void Dismiss()
        {
            removed = null;
            Show("Notice",false);
        }

        void Edit(Entry item)
        {
            editing = item;
            Input("EditTitle").Text = item.Title;
            Input("EditTime").Text = item.Time;
            var date = Find<DatePicker>("EditDay");
            date.SelectedDate = item.Day;
            date.DisplayDate = item.Day;
            Find<CheckBox>("EditStar").IsChecked = item.Important;
            Text("Error").Text = "";
            Find<Grid>("Body").IsEnabled = false;
            Show("Overlay",true);
            Input("EditTitle").Focus();
            Input("EditTitle").SelectAll();
        }

        void CloseEditor()
        {
            editing = null;
            Show("Overlay",false);
            Find<Grid>("Body").IsEnabled = true;
            Input("Draft").Focus();
        }

        void Confirm()
        {
            string title, time;
            if (!Validate("EditTitle","EditTime",out title,out time)) return;
            var date = Find<DatePicker>("EditDay").SelectedDate;
            if (!date.HasValue) { Warn("Выберите дату в календаре."); return; }
            var next = new List<Entry>(entries);
            var changed = Copy(editing);
            changed.Title = title;
            changed.Day = date.Value.Date;
            changed.Time = time;
            changed.Important = Find<CheckBox>("EditStar").IsChecked == true;
            next[entries.IndexOf(editing)] = changed;
            if (!Commit(next)) return;
            CloseEditor();
            SelectDay(changed.Day);
        }
    }
}