using System;
using System.Windows;
using System.Windows.Media;

namespace MyDay
{
    // Небольшие векторные рисунки. Окно можно растянуть без потери качества.
    internal static class Art
    {
        public static Brush ColorOf(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        static Brush Gradient(string start, string end)
        {
            return new LinearGradientBrush(((SolidColorBrush)ColorOf(start)).Color,
                ((SolidColorBrush)ColorOf(end)).Color, 90);
        }

        static void Shape(DrawingContext d, string color, string path)
        {
            d.DrawGeometry(ColorOf(color), null, Geometry.Parse(path));
        }

        static void Line(DrawingContext d, string color, double width, string path)
        {
            var pen = new Pen(ColorOf(color), width) { StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            d.DrawGeometry(null, pen, Geometry.Parse(path));
        }

        static void Pine(DrawingContext d, double x, double y, double s, string color)
        {
            d.PushTransform(new TranslateTransform(x, y));
            d.PushTransform(new ScaleTransform(s, s));
            Shape(d, color, "M-1,0 L-1,-9 -11,-7 -6,-12 -10,-11 -4,-19 -9,-17 -4,-24 -6,-23 -2,-30 -4,-29 0,-42 4,-29 2,-30 7,-22 4,-23 8,-17 5,-18 10,-11 7,-12 11,-8 1,-9 1,0 Z");
            d.Pop();
            d.Pop();
        }

        public static DrawingImage Landscape()
        {
            var art = new DrawingGroup();
            using (var d = art.Open())
            {
                d.PushClip(new RectangleGeometry(new Rect(0,0,630,166)));
                d.DrawRectangle(Gradient("#FDE6CD","#FFF6DD"),null,new Rect(0,0,630,166));
                d.DrawEllipse(ColorOf("#50FFF9D7"),null,new Point(350,76),61,61);
                d.DrawEllipse(ColorOf("#FFFFE9"),null,new Point(350,76),39,39);
                Shape(d,"#FFF9E9","M147,47 C173,46 180,45 187,41 Q192,36 202,38 Q208,27 224,33 Q230,37 230,41 Q236,39 243,43 L279,46 Z M411,23 L452,20 Q457,14 469,16 Q483,3 498,16 Q511,16 514,20 L574,24 Z");
                Shape(d,"#F5C29C","M0,111 L35,98 118,91 157,80 198,86 235,72 249,73 282,58 319,80 326,78 355,89 377,87 398,81 437,88 517,76 630,68 V166 H0 Z");
                Shape(d,"#DFAC90","M85,126 L175,96 199,92 233,81 268,91 301,86 341,98 381,91 404,77 421,69 435,58 441,59 461,46 495,66 518,69 553,54 630,61 V166 H85 Z");
                Shape(d,"#FFE3C4","M399,81 L435,58 441,59 461,46 485,60 464,53 450,65 447,62 438,67 434,64 Z");
                Shape(d,"#AE9891","M90,125 L147,93 177,91 218,78 231,79 254,67 276,82 290,86 303,94 344,105 377,101 429,88 473,77 503,58 521,53 554,28 575,43 588,45 630,67 V166 H90 Z");
                Shape(d,"#FFDBC1","M473,77 L503,58 521,53 554,28 575,43 588,45 600,54 574,47 565,46 554,36 542,51 537,49 525,60 517,58 502,65 Z");
                Shape(d,"#768883","M0,104 C138,71 182,77 237,98 Q279,103 309,111 L353,115 414,106 446,96 485,93 512,80 551,74 630,48 V166 H0 Z");
                Shape(d,"#59817D","M0,118 L116,88 168,93 210,104 229,103 264,113 305,115 327,121 403,118 434,108 515,97 630,66 V166 H0 Z");
                var rng = new Random(41);
                for (int i=0; i<85; i++)
                {
                    var x = 415+i*2.7;
                    Pine(d,x,121-(x-415)*0.20,0.12+rng.NextDouble()*0.38,"#59817D");
                }
                d.DrawRectangle(Gradient("#95B6AD","#D2DAC2"),null,new Rect(0,120,630,46));
                Shape(d,"#FFE7B7","M305,120 L386,120 365,123 380,124 340,126 392,128 357,131 374,132 318,134 348,131 318,128 327,126 304,125 338,123 Z M310,139 L382,137 346,141 Z M339,145 L408,145 364,148 Z");
                Line(d,"#FFFAEB",1.3,"M342,127 h27 M318,122 h37 M337,136 h31 M330,149 h19 M281,133 h29 M390,125 h15 M238,144 h51 M377,153 h20 M310,160 h70");
                Shape(d,"#3B6C66","M0,92 Q94,89 170,107 L221,115 233,122 282,126 294,130 H0 Z");
                for(int i=0;i<32;i++)
                    Pine(d,128+i*4,107+i*0.52,0.2+rng.NextDouble()*0.54,"#3B6C66");
                Shape(d,"#316059","M403,139 Q419,136 434,132 L457,125 480,120 539,101 630,65 V166 H457 L477,160 449,156 435,150 461,146 Z");
                for(int i=0;i<15;i++)
                    Pine(d,450+i*8,135-i*2.05,0.41+rng.NextDouble()*0.93,"#316059");
                Shape(d,"#E7A666","M481,116 L510,94 545,110 V132 L509,139 481,133 Z");
                Shape(d,"#874237","M510,102 L546,107 V132 L510,139 Z");
                Shape(d,"#723F34","M476,119 L495,94 514,116 511,120 495,101 479,121 Z");
                Shape(d,"#B45337","M495,94 L531,89 551,110 513,117 Z");
                Line(d,"#F7BA7A",1.4,"M495,94 L531,89 551,110 M476,119 L495,94 513,117");
                Shape(d,"#764132","M514,96 V84 H521 V96 Z M490,134 V117 H499 V136 Z");
                Line(d,"#FFF2D6",2.5,"M517,78 C525,68 499,70 508,59");
                Shape(d,"#FFDE81","M518,120 L525,119 V127 L518,128 Z M531,118 L538,117 V125 L531,126 Z");
                Pine(d,463,140,0.90,"#214E4B");
                Pine(d,552,144,2.1,"#214E4B");
                Pine(d,581,136,2.65,"#214E4B");
                Pine(d,611,119,2.1,"#214E4B");
                Shape(d,"#163F3D","M381,166 Q421,154 463,155 Q467,147 488,151 Q505,140 516,144 Q544,127 579,132 L630,108 V166 Z");
                Pine(d,597,159,3.8,"#163F3D");
                Pine(d,630,147,2.7,"#163F3D");
                Pine(d,567,165,1.9,"#163F3D");
                Line(d,"#4A5E57",1.7,"M273,34 q6,-2 10,4 q0,-6 8,-9 M297,47 q4,-2 8,2 q1,-5 6,-6 M255,52 q4,-2 8,2 q1,-5 6,-6");
                var mist = new LinearGradientBrush { StartPoint=new Point(0,0), EndPoint=new Point(1,0) };
                mist.GradientStops.Add(new GradientStop(Color.FromRgb(255,244,228),0));
                mist.GradientStops.Add(new GradientStop(Color.FromArgb(248,255,244,228),0.12));
                mist.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,244,228),0.43));
                d.DrawRectangle(mist,null,new Rect(0,0,630,166));
                d.Pop();
            }
            art.Freeze();
            return new DrawingImage(art);
        }

        public static DrawingImage Notebook()
        {
            var art = new DrawingGroup();
            using(var d=art.Open())
            {
                d.DrawEllipse(ColorOf("#F2EEE4"),null,new Point(55,43),49,34);
                d.PushTransform(new RotateTransform(-9,55,43));
                d.DrawRoundedRectangle(ColorOf("#287063"),null,new Rect(29,9,52,66),7,7);
                d.DrawRoundedRectangle(ColorOf("#FFFEF9"),new Pen(ColorOf("#305A50"),1.8),new Rect(25,6,52,65),6,6);
                Line(d,"#345B54",3,"M36,2 V11 M50,2 V11 M64,2 V11");
                Line(d,"#A7C0B9",2.8,"M49,26 H66 M49,40 H63 M49,54 H57");
                Line(d,"#337A69",2.5,"M33,25 l3,3 6,-7 M33,39 l3,3 6,-7");
                d.DrawEllipse(null,new Pen(ColorOf("#A7C0B9"),1.6),new Point(37,54),3.5,3.5);
                d.Pop();
                Shape(d,"#F3A765","M63,64 L88,29 Q93,25 97,35 L72,69 61,74 Z");
                Shape(d,"#C6774A","M63,64 L72,69 61,74 Z M70,67 L95,32 97,35 72,69 Z");
                Line(d,"#E99D63",2.6,"M11,21 h9 M15.5,16.5 V25.5 M98,53 h8 M102,49 V57");
            }
            return new DrawingImage(art);
        }

        public static DrawingImage Logo()
        {
            var art=new DrawingGroup();
            using(var d=art.Open())
            {
                d.DrawRoundedRectangle(ColorOf("#166458"),null,new Rect(0,0,64,64),17,17);
                d.DrawRoundedRectangle(ColorOf("#FFF6E7"),null,new Rect(12,14,40,39),6,6);
                Line(d,"#F2A263",5,"M22,10 V18 M42,10 V18");
                Line(d,"#166458",5,"M21,34 l7,7 14,-15");
            }
            return new DrawingImage(art);
        }
    }
}