using System;
using System.Windows;
using System.Windows.Media;

namespace LittleMenace
{
    // Original vector characters: change the colors and paths to customize them.
    public class BuddyArt : FrameworkElement
    {
        public string Character = "cat";
        public Mood Mood = Mood.Cozy;
        public bool Offended;
        public ImageSource CustomImage;
        static readonly Brush Ink = Brush("#342541");
        public static Brush Brush(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }

        static void Shape(DrawingContext dc, string path, string color, double width)
        {
            Pen pen = width > 0 ? new Pen(Ink, width) : null;
            if (pen != null) { pen.StartLineCap = PenLineCap.Round; pen.EndLineCap = PenLineCap.Round; pen.LineJoin = PenLineJoin.Round; }
            dc.DrawGeometry(color == null ? null : Brush(color), pen, Geometry.Parse(path));
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            dc.PushTransform(new ScaleTransform(ActualWidth / 140, ActualHeight / 150));
            dc.DrawEllipse(Brush("#22000000"), null, new Point(70, 141), 47, 6);
            if (CustomImage != null)
            {
                double ratio = Math.Min(130 / CustomImage.Width, 137 / CustomImage.Height);
                double w = CustomImage.Width * ratio, h = CustomImage.Height * ratio;
                dc.DrawImage(CustomImage, new Rect((140 - w) / 2, 138 - h, w, h));
                dc.Pop(); return;
            }
            if (Character == "vampire")
            {
                Shape(dc, "M39 94 L17 136 70 125 122 136 99 94 Z", "#604c75", 3);
                Shape(dc, "M51 94 L46 133 94 133 87 94 Z", "#e5dce9", 3);
                Shape(dc, "M56 95 L70 111 83 95", "#f5bd9c", 2);
                Shape(dc, "M34 58 C29 28 52 18 75 20 C104 20 110 44 106 67 L98 96 42 96 Z", "#5c413c", 3);
                Shape(dc, "M39 56 L58 49 70 58 87 44 101 55 L101 81 C101 104 86 112 70 112 C54 112 39 101 39 80 Z", "#eee3d3", 3);
                Shape(dc, "M20 42 L23 34 26 42 34 45 26 48 23 56 20 48 12 45 Z M111 77 L113 70 115 77 122 79 115 81 113 88 111 81 104 79 Z", "#f6d67d", 0);
                Shape(dc, "M48 133 L48 140 M93 133 L93 140", null, 5);
            }
            else if (Character == "ghost")
            {
                Shape(dc, "M27 76 C27 42 42 25 70 25 C98 25 114 45 114 76 L114 127 99 118 85 129 70 119 56 130 41 119 27 128 Z", "#f9f4e9", 3);
                dc.DrawEllipse(Brush("#f2ac8c"), null, new Point(40, 84), 7, 4);
                dc.DrawEllipse(Brush("#f2ac8c"), null, new Point(99, 84), 7, 4);
                Shape(dc, "M29 91 L16 99 M114 91 L125 83", null, 3);
            }
            else
            {
                Shape(dc, "M101 113 C134 117 134 86 119 84 C104 82 105 99 112 99", null, 16);
                dc.DrawGeometry(null, new Pen(Brush("#a99ac7"), 10), Geometry.Parse("M101 113 C134 117 134 86 119 84 C104 82 105 99 112 99"));
                Shape(dc, "M44 87 C33 101 30 118 37 131 L99 131 C106 117 101 99 90 87", "#a99ac7", 3);
                Shape(dc, "M36 55 L32 22 58 37 C66 34 75 34 82 37 L107 22 102 57 C110 84 96 104 69 104 C42 104 27 82 36 55 Z", "#b5a8d2", 3);
                Shape(dc, "M39 34 L42 52 52 42 M87 42 L99 32 96 51", "#ecc6cc", 0);
                Shape(dc, "M46 83 L26 80 M45 89 L28 93 M92 83 L113 80 M92 89 L110 93", null, 1.5);
                dc.DrawEllipse(Brush("#d9cee8"), null, new Point(69, 118), 15, 14);
                Shape(dc, "M46 119 L46 132 M60 120 L60 132 M79 120 L79 132 M93 119 L93 132", null, 2.5);
                Shape(dc, "M41 133 L63 133 M76 133 L98 133", null, 4);
            }
            // Expression is a response too: quiet eyes, surprise, or comic outrage.
            if (Mood == Mood.Quiet)
                Shape(dc, "M49 72 Q54 78 59 72 M79 72 Q84 78 89 72", null, 2.5);
            else if (Offended)
                Shape(dc, "M48 67 L59 72 M79 72 L90 67 M49 77 L59 77 M79 77 L89 77", null, 2.5);
            else
            {
                double r = Mood == Mood.Reacting ? 5 : 3.2;
                dc.DrawEllipse(Ink, null, new Point(54, 72), r, 5);
                dc.DrawEllipse(Ink, null, new Point(84, 72), r, 5);
            }
            if (Mood == Mood.Reacting || Character == "ghost")
                dc.DrawEllipse(Ink, null, new Point(70, 91), 6, 8);
            else if (Character == "cat")
            {
                Shape(dc, "M65 81 L70 85 75 81 Z", "#342541", 0);
                Shape(dc, "M70 85 C69 92 60 92 59 87 M70 85 C71 92 80 92 81 87", null, 2);
            }
            else
            {
                Shape(dc, "M59 87 Q70 96 81 86", null, 2.5);
                Shape(dc, "M62 88 L65 95 68 89 M76 88 L78 95 81 86", "#ffffff", 1);
            }
            dc.Pop();
        }
    }
}
