using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace LittleMenace
{
    public class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try { return Start(args); }
            catch (Exception ex) {
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last-error.txt"), ex.ToString());
                return 1;
            }
        }

        static int Start(string[] args)
        {
            if (args.Length > 0 && args[0] == "--self-test")
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test.txt"), Behavior.SelfTest()); return 0; }
                catch (Exception ex) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test.txt"), ex.ToString()); return 1; }
            }
            // Keep the archived companion inactive until the user re-enables it.
            // This check runs before any window, tray icon, or timer is created.
            if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "desktop-disabled.flag")))
                return 0;
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\LittleMenaceDesktopCompanion", out created))
            {
                if (!created) { MessageBox.Show("Little Menace is already running. Right-click your buddy or its taskbar tray icon for controls.", "Little Menace"); return 0; }
                Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e) {
                    File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last-error.txt"), e.Exception.ToString());
                    MessageBox.Show("Little Menace hit a snag and will close. Your work has not been changed.", "Little Menace");
                    e.Handled = true; app.Shutdown(1);
                };
                BuddyWindow window = new BuddyWindow();
                app.Run(window);
                mutex.ReleaseMutex();
            }
            return 0;
        }
    }

    public class BuddyWindow : Window
    {
        readonly BuddyState state = new BuddyState();
        readonly Random random = new Random();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly BuddyArt art = new BuddyArt();
        readonly TextBlock speech = new TextBlock();
        readonly Border bubble = new Border();
        readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        readonly RotateTransform tilt = new RotateTransform();
        readonly TranslateTransform bob = new TranslateTransform();
        TextBlock settingsStatus;
        Window settings, meme;
        SoundPlayer player;
        MemoryStream wave;
        double lastTime, remaining, nextPrank = 8, speechRemaining = 12;
        double moveFrom, moveTarget, moveTime, moveDuration, gentleTimer;
        int taps, prankIndex;
        Point mouseDown;
        bool dragging, pressed, closing;
        static readonly Brush Ink = BuddyArt.Brush("#342541");
        static readonly Brush Paper = BuddyArt.Brush("#f8f5ed");

        public BuddyWindow()
        {
            Title = "Little Menace — desktop buddy";
            Width = 248; Height = 245;
            WindowStyle = WindowStyle.None; AllowsTransparency = true;
            Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = true; ShowActivated = false;
            UseLayoutRounding = true;
            Grid root = new Grid();
            Content = root;
            speech.TextWrapping = TextWrapping.Wrap; speech.TextAlignment = TextAlignment.Center;
            speech.FontSize = 13; speech.Foreground = Ink; speech.FontFamily = new FontFamily("Segoe UI");
            bubble.Child = speech; bubble.Background = Paper; bubble.BorderBrush = Ink;
            bubble.BorderThickness = new Thickness(1.4); bubble.CornerRadius = new CornerRadius(15);
            bubble.Padding = new Thickness(12, 10, 12, 10); bubble.Margin = new Thickness(10, 3, 10, 0);
            bubble.VerticalAlignment = VerticalAlignment.Top;
            bubble.IsHitTestVisible = false;
            root.Children.Add(bubble);
            art.Width = 144; art.Height = 155; art.VerticalAlignment = VerticalAlignment.Bottom;
            art.HorizontalAlignment = HorizontalAlignment.Center; art.Margin = new Thickness(0, 0, 0, 22);
            art.Cursor = Cursors.Hand; art.RenderTransformOrigin = new Point(.5, .85);
            TransformGroup transform = new TransformGroup(); transform.Children.Add(tilt); transform.Children.Add(bob);
            art.RenderTransform = transform;
            AutomationProperties.SetName(art, "Tap buddy for a reaction; drag to move; right-click for controls");
            art.ToolTip = "Tap me · drag me · right-click for controls";
            root.Children.Add(art);
            Button menuButton = new Button { Content = "···", Width = 31, Height = 23, FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 37, 12), Background = Paper, Foreground = Ink,
                BorderBrush = BuddyArt.Brush("#c9bad8"), Cursor = Cursors.Hand };
            AutomationProperties.SetName(menuButton, "Little Menace controls");
            menuButton.Click += delegate { OpenSettings(); };
            root.Children.Add(menuButton);
            ContextMenu menu = new ContextMenu();
            AddMenu(menu, "Customize / controls", OpenSettings);
            AddMenu(menu, "Try a prank", PreviewPrank);
            AddMenu(menu, "Quiet mode on / off", delegate { state.Quiet = !state.Quiet; ApplyInputs(true); });
            AddMenu(menu, "Pause / resume", TogglePause);
            AddMenu(menu, "Take a break", StartBreak);
            AddMenu(menu, "Quit Little Menace", Quit);
            root.ContextMenu = menu;
            art.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
                pressed = true; dragging = false; mouseDown = e.GetPosition(this); moveDuration = 0;
                art.CaptureMouse(); e.Handled = true;
            };
            art.MouseMove += delegate(object sender, MouseEventArgs e) {
                if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
                Point now = e.GetPosition(this);
                if (!dragging && (now - mouseDown).Length > 7)
                {
                    dragging = true; pressed = false; art.ReleaseMouseCapture();
                    try { DragMove(); } catch (InvalidOperationException) { }
                    dragging = false; ClampPosition(); state.IdleSeconds = 0; gentleTimer = 0;
                }
            };
            art.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e) {
                art.ReleaseMouseCapture();
                if (pressed && !dragging) Tap();
                pressed = false; e.Handled = true;
            };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) TogglePause(); };
            Loaded += delegate {
                Rect area = SystemParameters.WorkArea;
                Left = area.Right - Width - 45; Top = area.Bottom - Height - 15;
                Say("I'm Miso. I live on your desktop now! Tap me, or use ··· for controls.", 14);
                Dispatcher.BeginInvoke(new Action(OpenSettings));
            };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { if (!closing) { e.Cancel = true; Quit(); } };
            BuildTray();
            BuildSound();
            timer.Interval = TimeSpan.FromMilliseconds(33);
            timer.Tick += Tick; timer.Start();
        }

        static void AddMenu(ContextMenu menu, string label, Action action)
        {
            MenuItem item = new MenuItem { Header = label }; item.Click += delegate { action(); }; menu.Items.Add(item);
        }

        void BuildTray()
        {
            tray.Icon = System.Drawing.SystemIcons.Information;
            tray.Text = "Little Menace — right-click for controls";
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Customize / controls", null, delegate { Dispatcher.Invoke(new Action(OpenSettings)); });
            menu.Items.Add("Bring buddy back", null, delegate { Dispatcher.Invoke(new Action(ReturnBuddy)); });
            menu.Items.Add("Pause / resume", null, delegate { Dispatcher.Invoke(new Action(TogglePause)); });
            menu.Items.Add("Quit Little Menace", null, delegate { Dispatcher.Invoke(new Action(Quit)); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { Dispatcher.Invoke(new Action(OpenSettings)); };
            tray.Visible = true;
        }

        void Tick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double delta = Math.Min(.2, now - lastTime); lastTime = now;
            if (state.Paused || dragging || pressed || ((Grid)Content).ContextMenu.IsOpen) { UpdateStatus(); return; }
            if (speechRemaining > 0) { speechRemaining -= delta; if (speechRemaining <= 0) bubble.Visibility = Visibility.Hidden; }
            if (state.Mode == Mood.Reacting || state.Mode == Mood.Away)
            {
                remaining -= delta;
                if (state.Mode == Mood.Reacting)
                    tilt.Angle = taps >= 3 ? 72 : Math.Sin(now * 29) * 10;
                if (remaining <= 0) { if (state.Mode == Mood.Reacting) StartBreak(); else ReturnBuddy(); }
            }
            else
            {
                state.IdleSeconds += delta;
                ApplyInputs(false);
                if (state.Mode == Mood.Mischief && state.IdleSeconds >= nextPrank) DoPrank();
                if (state.Mode == Mood.Cozy || state.Mode == Mood.Bored)
                {
                    gentleTimer += delta;
                    if (gentleTimer > 7 && settings == null) { gentleTimer = 0; MoveBy(random.Next(-90, 91), 2.5); }
                }
                tilt.Angle = moveDuration > 0 ? Math.Sin(now * 14) * 6 : 0;
            }
            bob.Y = state.Mode == Mood.Quiet ? Math.Sin(now * 1.4) * 2 : Math.Sin(now * 2.5) * 3;
            if (moveDuration > 0)
            {
                moveTime += delta;
                double t = Math.Min(1, moveTime / moveDuration); double eased = t * t * (3 - 2 * t);
                Left = moveFrom + (moveTarget - moveFrom) * eased;
                if (t >= 1) moveDuration = 0;
            }
            UpdateStatus();
        }

        void ApplyInputs(bool force)
        {
            if (state.Quiet) { StopSound(); CloseMeme(); moveDuration = 0; }
            Mood next = Behavior.Choose(state);
            if (next == state.Mode && !force) return;
            state.Mode = next; RefreshArt();
            if (next == Mood.Quiet) Say(state.Character == "vampire" ? "I can brood quietly. Watch me." : "Quiet company. You do your thing.", 6);
            else if (next == Mood.Bored) Say("Just checking... are we hanging out?", 6);
            else if (next == Mood.Mischief) DoPrank();
            else if (next == Mood.Cozy) Say("I'm " + state.Name + ". Your productivity is in excellent hands.", 6);
            UpdateStatus();
        }

        void Say(string words, double seconds)
        {
            speech.Text = words; bubble.Visibility = Visibility.Visible; speechRemaining = seconds;
        }

        void Tap()
        {
            if (state.Paused || state.Mode == Mood.Away) return;
            if (state.Mode != Mood.Reacting)
            {
                CloseMeme(); StopSound(); moveDuration = 0;
                state.Mode = Mood.Reacting; remaining = 1.1; taps = 0;
            }
            taps++; state.IdleSeconds = 0;
            Say(taps >= 3 ? "THREE TAPS? I shall remember this betrayal." : "Boop?! I need a moment to recover.", 3);
            RefreshArt();
        }

        void StartBreak()
        {
            if (state.Paused) return;
            state.Mode = Mood.Away; remaining = random.Next(5, 11);
            moveDuration = 0; StopSound(); CloseMeme(); Hide(); RefreshArt(); UpdateStatus();
        }

        void ReturnBuddy()
        {
            state.Mode = state.Quiet ? Mood.Quiet : Mood.Cozy;
            state.IdleSeconds = 0; nextPrank = 8; remaining = 0; taps = 0;
            tilt.Angle = 0; ClampPosition(); Show(); RefreshArt();
            Say(state.Quiet ? "I missed you. Quietly." : "Miss me? Of course you did.", 6);
            UpdateStatus();
        }

        void PreviewPrank()
        {
            if (state.Paused) return;
            if (state.Mode == Mood.Away || state.Mode == Mood.Reacting) ReturnBuddy();
            state.IdleSeconds = 8;
            Mood next = Behavior.Choose(state);
            if (next == Mood.Mischief) { state.Mode = next; RefreshArt(); DoPrank(); }
            else ApplyInputs(true);
        }

        void DoPrank()
        {
            if (state.Quiet || state.Paused || state.Mode == Mood.Away || state.Mode == Mood.Reacting) return;
            CloseMeme();
            // Desktop pranks: a real dash, an original meme card, or a dramatic speech.
            // No keyboard commands are sent to other programs.
            int kind = prankIndex++ % 3;
            if (kind == 0)
            {
                Rect area = SystemParameters.WorkArea;
                double destination = Left > area.Left + area.Width / 2 ? area.Left + 30 : area.Right - Width - 30;
                MoveBy(destination - Left, 2.6);
                Say(state.Character == "vampire" ? "Hold on tight, productivity." : "IMPORTANT BUSINESS. Coming through!", 5);
            }
            else if (kind == 1) { ShowMeme(); Say("A carefully curated interruption. For you.", 5); }
            else
                Say(state.Character == "vampire" ? "You named me Edward. The dramatic entrance was inevitable." : "Productivity inspection complete. You need a snack.", 7);
            if (Behavior.CanPlaySound(state)) { try { player.Play(); } catch { } }
            nextPrank = state.IdleSeconds + random.Next(12, 19);
        }

        void MoveBy(double distance, double seconds)
        {
            Rect area = SystemParameters.WorkArea;
            moveFrom = Left; moveTarget = Math.Max(area.Left, Math.Min(area.Right - Width, Left + distance));
            moveTime = 0; moveDuration = seconds;
        }

        void ClampPosition()
        {
            Rect area = SystemParameters.WorkArea;
            Left = Math.Max(area.Left, Math.Min(area.Right - Width, Left));
            Top = Math.Max(area.Top, Math.Min(area.Bottom - Height, Top));
        }

        void TogglePause()
        {
            state.Paused = !state.Paused;
            if (state.Paused) { StopSound(); Say("Paused. I'll be right here.", 99999); }
            else { ApplyInputs(true); if (state.Mode == Mood.Away) Hide(); }
            UpdateStatus();
        }

        void RefreshArt()
        {
            art.Character = state.Character; art.Mood = state.Mode;
            art.Offended = state.Mode == Mood.Reacting && taps >= 3;
            art.InvalidateVisual();
        }

        void UpdateStatus()
        {
            if (settingsStatus == null) return;
            string text = state.Paused ? "Paused — timers and movement are stopped." :
                state.Mode == Mood.Away ? "Taking a break — back in about " + Math.Max(1, (int)Math.Ceiling(remaining)) + " seconds." :
                state.Mode == Mood.Quiet ? "Quiet mode wins: no pranks or sound." :
                state.Mode == Mood.Mischief ? "Idle + mischief 60 or higher + quiet off = prank." :
                state.Mode == Mood.Bored ? "Idle + mischief below 60 = a gentle nudge." :
                state.Mode == Mood.Reacting ? "A tap caused a reaction. A short break comes next." : "Cozy — waiting for eight seconds without a tap.";
            if (settingsStatus.Text != text) settingsStatus.Text = text;
        }

        void OpenSettings()
        {
            if (settings != null) { settings.Activate(); return; }
            moveDuration = 0;
            settings = new Window { Title = "Little Menace — controls", Width = 420, Height = 650,
                Background = Paper, Foreground = Ink, FontFamily = new FontFamily("Segoe UI"),
                WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
                ResizeMode = ResizeMode.CanMinimize };
            StackPanel panel = new StackPanel { Margin = new Thickness(25) };
            ScrollViewer scroll = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            settings.Content = scroll;
            panel.Children.Add(new TextBlock { Text = "little menace", FontSize = 28, FontFamily = new FontFamily("Georgia"), Margin = new Thickness(0, 0, 0, 6) });
            panel.Children.Add(new TextBlock { Text = "A little company. A little chaos. On your desktop.", FontSize = 12, Margin = new Thickness(0, 0, 0, 20), TextWrapping = TextWrapping.Wrap });
            LabelText(panel, "Your character");
            ComboBox characters = new ComboBox { Margin = new Thickness(0, 0, 0, 12), Height = 30 };
            characters.Items.Add("Cat"); characters.Items.Add("Vampire / Edward"); characters.Items.Add("Ghost");
            characters.SelectedIndex = state.Character == "cat" ? 0 : state.Character == "vampire" ? 1 : 2;
            AutomationProperties.SetName(characters, "Character");
            panel.Children.Add(characters);
            LabelText(panel, "Name");
            TextBox name = new TextBox { Text = state.Name, MaxLength = 24, Padding = new Thickness(7), Margin = new Thickness(0, 0, 0, 10) };
            AutomationProperties.SetName(name, "Buddy name"); panel.Children.Add(name);
            name.TextChanged += delegate { state.Name = string.IsNullOrWhiteSpace(name.Text) ? "Buddy" : name.Text.Trim(); };
            characters.SelectionChanged += delegate {
                int index = characters.SelectedIndex;
                state.Character = index == 0 ? "cat" : index == 1 ? "vampire" : "ghost";
                state.Name = index == 0 ? "Miso" : index == 1 ? "Edward" : "Boo";
                name.Text = state.Name; art.CustomImage = null; RefreshArt();
                Say("I'm " + state.Name + ". Yes, the drama is included.", 7);
            };
            panel.Children.Add(ActionButton("Use my own image…", ChooseImage));
            TextBlock mischiefLabel = LabelText(panel, "Mischief: " + state.Mischief + "%");
            mischiefLabel.Margin = new Thickness(0, 13, 0, 3);
            Slider slider = new Slider { Minimum = 0, Maximum = 100, Value = state.Mischief, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 4, 0, 8) };
            AutomationProperties.SetName(slider, "Mischief level"); panel.Children.Add(slider);
            slider.ValueChanged += delegate { state.Mischief = (int)slider.Value; mischiefLabel.Text = "Mischief: " + state.Mischief + "%"; ApplyInputs(false); };
            CheckBox quiet = new CheckBox { Content = "Quiet mode — settle down", IsChecked = state.Quiet, Margin = new Thickness(0, 8, 0, 8) };
            quiet.Click += delegate { state.Quiet = quiet.IsChecked == true; ApplyInputs(true); }; panel.Children.Add(quiet);
            CheckBox sound = new CheckBox { Content = "Sound effects — a soft, short tune", IsChecked = state.Sound, Margin = new Thickness(0, 0, 0, 12) };
            sound.Click += delegate { state.Sound = sound.IsChecked == true; if (!state.Sound) StopSound(); }; panel.Children.Add(sound);
            settingsStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 8, 0, 14), MinHeight = 38 };
            panel.Children.Add(settingsStatus);
            WrapPanel buttons = new WrapPanel(); panel.Children.Add(buttons);
            buttons.Children.Add(ActionButton("Try a prank", PreviewPrank));
            buttons.Children.Add(ActionButton("Pause / resume", TogglePause));
            buttons.Children.Add(ActionButton("Bring buddy back", ReturnBuddy));
            buttons.Children.Add(ActionButton("Take a break", StartBreak));
            panel.Children.Add(new TextBlock { Text = "Tap for a reaction. Drag to move. Three quick taps add drama. Breaks last 5–10 seconds. Right-click the buddy or its tray icon for controls.", TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 13, 0, 10), Foreground = BuddyArt.Brush("#756c7a") });
            panel.Children.Add(ActionButton("Quit Little Menace", Quit));
            settings.Closed += delegate { settings = null; settingsStatus = null; };
            UpdateStatus(); settings.Show();
        }

        static TextBlock LabelText(Panel panel, string text)
        {
            TextBlock label = new TextBlock { Text = text, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) };
            panel.Children.Add(label); return label;
        }

        static Button ActionButton(string text, Action action)
        {
            Button button = new Button { Content = text, Padding = new Thickness(11, 6, 11, 6), Margin = new Thickness(0, 0, 7, 7), Background = BuddyArt.Brush("#e8dff0"), Foreground = Ink, BorderBrush = BuddyArt.Brush("#c9bad8"), Cursor = Cursors.Hand };
            button.Click += delegate { action(); }; return button;
        }

        void ChooseImage()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog {
                Title = "Choose your buddy artwork", Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp", CheckFileExists = true };
            if (dialog.ShowDialog(settings) != true) return;
            try
            {
                if (new FileInfo(dialog.FileName).Length > 5 * 1024 * 1024) throw new Exception("Choose an image smaller than 5 MB.");
                BitmapImage image = new BitmapImage();
                using (FileStream stream = File.OpenRead(dialog.FileName)) {
                    image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 300; image.StreamSource = stream; image.EndInit(); image.Freeze();
                }
                art.CustomImage = image; RefreshArt(); Say("New look. Same questionable intentions.", 7);
            }
            catch (Exception) { MessageBox.Show(settings, "That picture could not be loaded. Try a PNG or JPG smaller than 5 MB.", "Little Menace"); }
        }

        void ShowMeme()
        {
            meme = new Window { Title = "Little Menace — a tiny interruption", Width = 290, Height = 295,
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
                Topmost = true, ShowActivated = false, Background = BuddyArt.Brush("#f2ac8c") };
            Rect area = SystemParameters.WorkArea;
            meme.Left = Math.Max(area.Left + 15, Math.Min(area.Right - 305, Left - 30));
            meme.Top = Math.Max(area.Top + 15, Top - 245);
            Border frame = new Border { BorderThickness = new Thickness(2), BorderBrush = Ink, Padding = new Thickness(15) };
            StackPanel panel = new StackPanel(); frame.Child = panel; meme.Content = frame;
            Button close = ActionButton("Dismiss ×", CloseMeme); close.HorizontalAlignment = HorizontalAlignment.Right; panel.Children.Add(close);
            BuddyArt image = new BuddyArt { Character = state.Character, CustomImage = art.CustomImage, Width = 120, Height = 130 }; panel.Children.Add(image);
            panel.Children.Add(new TextBlock { Text = "I WAS HELPING.", FontSize = 23, FontWeight = FontWeights.Bold, Foreground = Ink, TextAlignment = TextAlignment.Center });
            panel.Children.Add(new TextBlock { Text = "The help was not requested.", FontSize = 12, Foreground = Ink, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
            Window thisMeme = meme;
            DispatcherTimer closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            closeTimer.Tick += delegate { closeTimer.Stop(); if (meme == thisMeme) CloseMeme(); };
            thisMeme.Closed += delegate { closeTimer.Stop(); };
            meme.Show(); closeTimer.Start();
        }

        void CloseMeme() { if (meme != null) { Window old = meme; meme = null; old.Close(); } }

        void BuildSound()
        {
            // Generate a quiet WAV in memory; never change system volume.
            int rate = 22050, count = (int)(rate * .56);
            wave = new MemoryStream(); BinaryWriter writer = new BinaryWriter(wave);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2);
            writer.Write((short)2); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
            double[] notes = { 392, 523.25, 659.25, 440 };
            for (int i = 0; i < count; i++) {
                double t = (double)i / rate; int note = Math.Min(3, (int)(t / .14));
                double local = t - note * .14, envelope = Math.Max(0, Math.Min(1, local / .02)) * Math.Max(0, 1 - local / .14);
                writer.Write((short)(1600 * envelope * Math.Sin(2 * Math.PI * notes[note] * local)));
            }
            writer.Flush(); wave.Position = 0; player = new SoundPlayer(wave);
        }

        void StopSound() { if (player != null) { try { player.Stop(); } catch { } } }

        void Quit()
        {
            if (closing) return;
            closing = true; timer.Stop(); StopSound(); CloseMeme();
            tray.Visible = false; tray.Dispose();
            if (player != null) player.Dispose(); if (wave != null) wave.Dispose();
            if (settings != null) settings.Close();
            Application.Current.Shutdown();
        }
    }
}
