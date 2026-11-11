using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Temporary presentation background for photographing the real running app.
// The character and controls are separate, live Little Menace windows.
public class PhotoBackdrop
{
    static Brush Color(string value) { return (Brush)new BrushConverter().ConvertFromString(value); }
    static TextBlock Text(string words, double size, string color, double x, double y, bool serif)
    {
        TextBlock text = new TextBlock { Text = words, FontSize = size, Foreground = Color(color),
            FontFamily = new FontFamily(serif ? "Georgia" : "Segoe UI"), LineHeight = size * 1.17 };
        Canvas.SetLeft(text, x); Canvas.SetTop(text, y); return text;
    }
    [STAThread]
    public static void Main()
    {
        Application app = new Application();
        Window window = new Window { Title = "Little Menace — prototype photo backdrop", Width = SystemParameters.WorkArea.Width, Height = SystemParameters.WorkArea.Height,
            Left = 0, Top = 0, ResizeMode = ResizeMode.NoResize, Background = Color("#f8f5ed") };
        Canvas canvas = new Canvas(); window.Content = canvas;
        canvas.Children.Add(Text("LITTLE MENACE  /  DESIGNING FOR FEELING", 12, "#775897", 48, 30, false));
        canvas.Children.Add(Text("A little company.\nA little chaos.", 54, "#342541", 48, 91, true));
        canvas.Children.Add(Text("Windows desktop prototype", 18, "#342541", 50, 245, false));
        canvas.Children.Add(Text("A customizable companion that reacts, interrupts,\nand comes back when you least expect it.", 14, "#756c7a", 50, 281, false));
        Border badge = new Border { Background = Color("#e8dff0"), CornerRadius = new CornerRadius(16), Padding = new Thickness(15, 7, 15, 7),
            Child = new TextBlock { Text = "IN PROGRESS", FontSize = 11, Foreground = Color("#775897") } };
        Canvas.SetLeft(badge, 50); Canvas.SetTop(badge, 357); canvas.Children.Add(badge);
        Border characterArea = new Border { Width = 640, Height = 200, Background = Color("#dce9e0"), CornerRadius = new CornerRadius(18) };
        Canvas.SetLeft(characterArea, 50); Canvas.SetTop(characterArea, 545); canvas.Children.Add(characterArea);
        canvas.Children.Add(Text("THE DESIGN QUESTION", 11, "#775897", 80, 580, false));
        canvas.Children.Add(Text("When does cute become annoying?", 28, "#342541", 80, 610, true));
        canvas.Children.Add(Text("Companionship → surprise → playful frustration → relief", 12, "#756c7a", 80, 658, false));
        canvas.Children.Add(Text("MSTU 5013 · Mid-module check-in", 10, "#756c7a", 50, 765, false));
        canvas.Children.Add(Text("Live companion + live controls · staged on a clean background", 10, "#756c7a", 810, 765, false));
        app.Run(window);
    }
}
