using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MyDay
{
    internal sealed partial class Planner
    {
        const string Green = "#17685C", Faint = "#E1F0EA", Gray = "#607972";
        const string Star = "M10,1 L12.9,7.1 19.5,8 14.7,12.7 15.9,19.3 10,16.1 4.1,19.3 5.3,12.7 0.5,8 7.1,7.1 Z";
        const string Check = "M5.2,10.3 L8.6,13.7 15.1,6.6";
        const string Pencil = "M3,13 L14,2 Q15,1 16,2 L18,4 Q19,5 18,6 L7,17 2,18 Z M12,4 L16,8";
        const string Trash = "M2,5 H18 M7,5 V2 H13 V5 M4,5 L5,18 H15 L16,5 M8,8 V15 M12,8 V15";

        static Brush Paint(string hex) { return Art.ColorOf(hex); }
        static string Capital(string s) { return Char.ToUpper(s[0],Russian) + s.Substring(1); }

        void Resize()
        {
            double width = View.ActualWidth;
            bool small = View.ActualHeight < 630;
            double height = small ? 110 : 152;
            var scene = Find<Image>("Scene");
            Find<Grid>("Hero").Height = scene.Height = height;
            scene.Width = Math.Min(width * 0.65, height * 3.8);
            Text("DayTitle").FontSize = small || width < 800 ? 24 : 31;
            Find<StackPanel>("Progress").Margin = new Thickness(1,small ? 5 : 13,0,0);
            Find<System.Windows.Controls.Primitives.UniformGrid>("Week").Height = small ? 66 : 78;
            Find<Image>("Notes").Height = small ? 52 : 80;
        }

        static Grid Icon(string path, string stroke, string fill)
        {
            var grid = new Grid { Width=21,Height=21,ClipToBounds=false };
            grid.Children.Add(new Path { Data=Geometry.Parse(path), Stroke=Paint(stroke),
                StrokeThickness=1.6, StrokeLineJoin=PenLineJoin.Round, StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round, Fill=fill==null ? null : Paint(fill) });
            return grid;
        }

        static void SetTool(Button button, string name)
        {
            button.ToolTip = name;
            AutomationProperties.SetName(button,name);
        }

        static void StarState(Button button, bool active)
        {
            button.Content = Icon(Star, active ? "#D68135" : "#79918B", active ? "#F7B654" : null);
            SetTool(button, active ? "Снять отметку важности" : "Отметить как важное");
        }

        void SetPinned(bool important)
        {
            pinned = important;
            StarState(ButtonOf("Pin"),pinned);
        }

        void Render()
        {
            var tasks = entries.Where(x=>x.Day == day).ToList();
            int done = tasks.Count(t=>t.Done);
            Text("DayTitle").Text = Capital(day.ToString("dddd, d MMMM",Russian));
            Text("MonthLabel").Text = Capital(day.ToString("MMMM yyyy",Russian));
            Text("Count").Text = tasks.Count == 0 ? "День свободен" : "Выполнено " + done + " из " + tasks.Count;
            Find<Border>("ProgressFill").Width = tasks.Count == 0 ? 0 : 132.0*done/tasks.Count;
            RenderWeek();
            string[] filters = { "All","Active","Completed" };
            for(int i=0;i<filters.Length;i++)
            {
                var button = ButtonOf(filters[i]);
                button.Background = i == filter ? Paint(Faint) : Brushes.Transparent;
                button.Foreground = Paint(i == filter ? Green : Gray);
            }
            var list = Find<StackPanel>("Rows");
            list.Children.Clear();
            var visible = tasks.Where(x=>filter==0 || x.Done==(filter==2))
                .OrderBy(x=>x.Done).ThenByDescending(x=>x.Important)
                .ThenBy(x=>x.Time == "" ? "99:99" : x.Time, StringComparer.Ordinal);
            foreach (var task in visible) list.Children.Add(Row(task));
            Show("Empty",list.Children.Count == 0);
            Text("EmptyTitle").Text = tasks.Count == 0 ? "Добавьте первое дело" :
                filter == 1 ? "Все дела выполнены!" : "Пока нет выполненных дел";
            Text("EmptyHint").Text = tasks.Count == 0 ? "Напишите его в поле выше и нажмите Enter." :
                filter == 1 ? "Можно отдохнуть или выбрать другой день." : "Нажмите на кружок слева от дела, чтобы завершить его.";
        }

        void RenderWeek()
        {
            var panel = Find<System.Windows.Controls.Primitives.UniformGrid>("Week");
            panel.Children.Clear();
            var monday = day.AddDays(-(((int)day.DayOfWeek + 6)%7));
            for(int i=0;i<7;i++)
            {
                var date = monday.AddDays(i);
                bool selected = date==day;
                int count = entries.Count(t=>t.Day==date);
                var b = new Button {
                    Tag=date, Margin=new Thickness(5,0,5,0), Padding=new Thickness(0),
                    IsEnabled=date>=FirstDay && date<=LastDay,
                    Background=selected ? Paint(Green) : Brushes.White,
                    BorderBrush=Paint(selected || date==today ? Green : "#DDE5E0")
                };
                SetTool(b,Capital(date.ToString("dddd, d MMMM yyyy",Russian)) +
                    (date==today ? " • Сегодня" : "") + (count>0 ? " • Дел за день — " + count : ""));
                var stack = new StackPanel();
                var weekday = new TextBlock { Text=Capital(date.ToString("ddd",Russian)), TextAlignment=TextAlignment.Center,
                    FontSize=13, Foreground=Paint(selected ? "#EBFCF5" : i>4 ? "#B45B39" : Gray) };
                var number = new TextBlock { Text=date.Day.ToString(), TextAlignment=TextAlignment.Center,
                    FontSize=20, Foreground=Paint(selected ? "#FFFFFF" : "#243F39") };
                stack.Children.Add(weekday);
                stack.Children.Add(number);
                stack.Children.Add(new Ellipse { Width=5, Height=5, Margin=new Thickness(0,4,0,0),
                    Fill=count==0 ? Brushes.Transparent : Paint(selected ? "#FFE2AC" : Green) });
                b.Content=stack;
                b.Click += delegate { SelectDay(date); };
                panel.Children.Add(b);
            }
        }

        static Button ActionButton(string name, object icon, Action click)
        {
            var b = new Button { Width=36, Height=36, Padding=new Thickness(0), Content=icon };
            SetTool(b,name);
            b.Click += delegate { click(); };
            return b;
        }

        Border Row(Entry item)
        {
            var panel = new DockPanel();
            var circle = new Grid { Width=22,Height=22 };
            circle.Children.Add(new Ellipse { Stroke=Paint(item.Done ? Green : "#92ADA5"), StrokeThickness=1.7,
                Fill=item.Done ? Paint(Green) : Brushes.White });
            if (item.Done) circle.Children.Add(Icon(Check,"#FFFFFF",null));
            var check = ActionButton(item.Done ? "Вернуть в планы" : "Отметить выполненным",circle,delegate { Toggle(item,false); });
            DockPanel.SetDock(check,Dock.Left);
            panel.Children.Add(check);
            var remove = ActionButton("Удалить", Icon(Trash,"#7D908A",null), delegate { Delete(item); });
            var edit = ActionButton("Изменить дело", Icon(Pencil,"#607C74",null), delegate { Edit(item); });
            var star = ActionButton("",null,delegate { Toggle(item,true); });
            StarState(star,item.Important);
            foreach(var button in new[]{remove,edit,star})
            {
                DockPanel.SetDock(button,Dock.Right);
                panel.Children.Add(button);
            }
            if(item.Time!="")
            {
                var time = new Border { Background=Paint(item.Done ? "#F0F3F1" : "#EAF3EF"), Padding=new Thickness(9,3,9,4),
                    Margin=new Thickness(6,0,10,0), CornerRadius=new CornerRadius(7), VerticalAlignment=VerticalAlignment.Center,
                    Child=new TextBlock { Text=item.Time, Foreground=Paint(item.Done ? Gray : Green),
                        FontSize=14,FontWeight=FontWeights.SemiBold } };
                DockPanel.SetDock(time,Dock.Right);
                panel.Children.Add(time);
            }
            var title = new TextBlock { Text=item.Title, FontSize=16, Margin=new Thickness(9,3,6,3), TextWrapping=TextWrapping.Wrap,
                VerticalAlignment=VerticalAlignment.Center, Foreground=Paint(item.Done ? "#75857F" : "#203C36") };
            if(item.Done) title.TextDecorations=TextDecorations.Strikethrough;
            panel.Children.Add(title);
            return new Border { Child=panel, Tag=item, Background=Paint(item.Done ? "#F6F8F5" : "#FFFFFF"),
                BorderThickness=new Thickness(1), BorderBrush=Paint("#E0E7E1"), Margin=new Thickness(0,0,0,8),
                Padding=new Thickness(9,9,10,9), CornerRadius=new CornerRadius(11) };
        }
    }
}