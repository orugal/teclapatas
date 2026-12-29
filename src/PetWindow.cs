using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Teclapatas
{
    /// <summary>Ventana sin bordes con transparencia real, siempre visible, que se puede arrastrar.</summary>
    internal sealed class PetWindow : Form
    {
        private readonly Settings settings = Settings.Load();
        private readonly InputListener input = new InputListener();
        private readonly PetRenderer renderer = new PetRenderer();
        private readonly PetAnimator pet = new PetAnimator(Environment.TickCount);
        private readonly Timer timer = new Timer(), padTimer = new Timer();
        private readonly GamepadReader gamepad = new GamepadReader();
        private readonly Timer batteryTimer = new Timer(), voiceTimer = new Timer();
        private readonly VoiceMeter voice = new VoiceMeter();
        private BatteryLevels battery = BatteryLevels.None;
        private bool warnedMouse, warnedKeyboard, warnedPad;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();

        private const int ActiveInterval = 31;
        private Bitmap canvas;
        private float dpi = 1;
        private double lastFrame, lastSave;
        private Point dragFrom, windowFrom;
        private bool dragging, moved;
        private string bubbleLink;
        private IntPtr iconHandle;
        private readonly Random random = new Random();
        private readonly Bitmap diceIcon = DrawDice();

        public PetWindow()
        {
            Text = Config.AppName;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Cursor = Cursors.Hand;

            menu.Opening += delegate { BuildMenu(); };
            BuildMenu();
            tray.Text = Config.AppName;
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { MoveInsideScreen(); pet.Pet(); }
            };

            input.KeyPressed += OnKeyPressed;
            input.MouseMoved += delegate(float dx, float dy) { pet.MoveMouse(dx, dy); WakeUp(); };
            input.MouseButton += delegate(int button, bool down) { pet.ClickMouse(settings.LeftHanded && button < 2 ? 1 - button : button, down); WakeUp(); };
            timer.Tick += delegate { Frame(); };
            padTimer.Tick += delegate { ReadGamepad(); };
            batteryTimer.Tick += delegate { ReadBattery(); };
            voiceTimer.Interval = 40;
            voiceTimer.Tick += delegate { pet.Voice(voice.Read(), 0.04f); WakeUp(); };
        }

        private float PetScale { get { return dpi * settings.SizePercent / 100f * 0.75f; } }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            dpi = Native.DpiScale(Handle);
            ResizeCanvas();
            if (settings.X == int.MinValue)
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.Right - Width - 24, area.Bottom - Height);
            }
            else Location = new Point(settings.X, settings.Y);
            MoveInsideScreen();

            TopMost = settings.TopMost;
            ApplyClickThrough();
            UpdateTrayIcon();
            tray.Visible = true;

            if (!input.Start(Handle))
                pet.Say(Lang.T("No pude escuchar el teclado", "I couldn't listen to the keyboard"), 8);
            else if (settings.KeysTotal == 0)
                pet.Say(Lang.T("¡Hola! Escribe algo :)", "Hi! Type something :)"), 7);

            timer.Interval = ActiveInterval;
            timer.Start();
            padTimer.Interval = 1000;
            padTimer.Start();
            batteryTimer.Interval = 4000;
            batteryTimer.Start();
            voice.DeviceId = settings.Microphone;
            voiceTimer.Enabled = settings.Talk;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_INPUT) input.HandleInput(m.LParam);
            else if (m.Msg == Native.WM_MOUSEACTIVATE) { m.Result = new IntPtr(3); return; }    // no roba el foco
            else if (m.Msg == Native.WM_DPICHANGED)
            {
                dpi = (m.WParam.ToInt64() & 0xFFFF) / 96f;
                ResizeCanvas();
                return;
            }
            base.WndProc(ref m);
        }

        // ---------- animacion ----------

        private void OnKeyPressed(bool left)
        {
            pet.Key(settings.LeftHanded ? !left : left);
            settings.RollDay();
            settings.KeysToday++;
            settings.KeysTotal++;
            if (settings.KeysTotal >= settings.NextMilestone) Milestone();
            WakeUp();
        }

        private void ReadGamepad()
        {
            PadState state;
            bool connected = gamepad.Connected ? gamepad.Read(out state) : gamepad.Find() & gamepad.Read(out state);
            if (connected)
            {
                if (settings.LeftHanded) { PadHand h = state.Left; state.Left = state.Right; state.Right = h; }
                pet.Pad(state);
                WakeUp();
            }
            else pet.PadGone();

            // Conectado se lee seguido, para no perder toques cortos; si no hay mando, se busca cada 3 segundos.
            int interval = connected ? 20 : 3000;
            if (padTimer.Interval != interval)
            {
                padTimer.Interval = interval;
                batteryTimer.Interval = 2500;       // se conecto o desconecto un mando: actualiza pronto
            }
        }

        /// <summary>Cada 3 minutos, en segundo plano para no trabar la animacion.</summary>
        private void ReadBattery()
        {
            batteryTimer.Interval = 180000;
            if (!settings.ShowBattery) return;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                BatteryLevels levels = BatteryLevels.None;
                try { levels = BatteryReader.Read(); }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
                try { BeginInvoke((MethodInvoker)delegate { ShowBattery(levels); }); }
                catch (InvalidOperationException) { }       // se estaba cerrando
            });
        }

        private void ShowBattery(BatteryLevels levels)
        {
            battery = levels;
            pet.Battery = settings.ShowBattery ? levels : BatteryLevels.None;
            if (!settings.ShowBattery) return;
            Warn(levels.Mouse, ref warnedMouse, Lang.T("Al mouse le queda poca batería", "Your mouse battery is low"));
            Warn(levels.Keyboard, ref warnedKeyboard, Lang.T("Al teclado le queda poca batería", "Your keyboard battery is low"));
            Warn(levels.Pad, ref warnedPad, Lang.T("Al mando le queda poca batería", "Your controller battery is low"));
        }

        /// <summary>Avisa una sola vez, hasta que se vuelva a cargar.</summary>
        private void Warn(int level, ref bool warned, string text)
        {
            if (level > 35) warned = false;
            if (level < 0 || level > 25 || warned) return;
            warned = true;
            pet.Say(text, 8);
        }

        private string BatteryText()
        {
            string text = "";
            if (battery.Mouse >= 0) text += "  ·  Mouse " + battery.Mouse + " %";
            if (battery.Keyboard >= 0) text += Lang.T("  ·  Teclado ", "  ·  Keyboard ") + battery.Keyboard + " %";
            if (battery.Pad >= 0) text += Lang.T("  ·  Mando ", "  ·  Controller ") + battery.Pad + " %";
            return text.Length == 0 ? "" : Lang.T("Batería", "Battery") + text;
        }

        private void WakeUp()
        {
            if (pet.Busy && timer.Interval != ActiveInterval) { timer.Interval = ActiveInterval; Frame(); }
        }

        private void Milestone()
        {
            string count = settings.KeysTotal.ToString("N0");
            bubbleLink = FirstDonationLink();
            pet.Say(bubbleLink == null
                ? Lang.T("¡" + count + " teclas juntos!", count + " keys together!")
                : Lang.T("¡" + count + " teclas juntos! ¿Me invitas un café?", count + " keys together! Buy me a coffee?"), 12);
            settings.NextMilestone = settings.NextMilestone < 50000 ? 50000 : settings.NextMilestone * 2;
        }

        private void Frame()
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)(now - lastFrame);
            lastFrame = now;

            Point c = Cursor.Position;
            float cx = Left + PetRenderer.CenterX(settings.LeftHanded) * PetScale, cy = Top + Height * 0.45f;
            pet.Look(Soft((c.X - cx) / 260f), Soft((c.Y - cy) / 260f));

            pet.TiltSide = settings.LeftHanded ? 1 : -1;
            pet.Step(dt);
            if (pet.Bubble == null) bubbleLink = null;
            Render();

            // Ahorro de CPU: unos 30 cuadros por segundo con accion y 15 en reposo.
            int interval = pet.Busy ? ActiveInterval : pet.Mood == Mood.Sleep ? 120 : 66;
            if (timer.Interval != interval) timer.Interval = interval;

            if (now - lastSave > 120) { lastSave = now; settings.Save(); }
        }

        private static float Soft(float v) { return Math.Max(-1, Math.Min(1, v)); }

        private void ResizeCanvas()
        {
            if (canvas != null) canvas.Dispose();
            int w = (int)Math.Ceiling(PetRenderer.Width * PetScale), h = (int)Math.Ceiling(PetRenderer.Height * PetScale);
            canvas = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            Size = new Size(w, h);
        }

        private void Render()
        {
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.Transparent);
                renderer.Draw(g, PetScale, pet, settings.Dog, CurrentCoat, Keyboards.All[settings.Keyboard], settings.Headphones, Pads.All[settings.Pad], settings.LeftHanded);
            }

            IntPtr screen = Native.GetDC(IntPtr.Zero), memory = Native.CreateCompatibleDC(screen);
            IntPtr bitmap = canvas.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(memory, bitmap);
            try
            {
                var pos = new Native.POINT(Left, Top);
                var size = new Native.SIZE(canvas.Width, canvas.Height);
                var origin = new Native.POINT(0, 0);
                var blend = new Native.BLENDFUNCTION { Alpha = 255, Format = 1 };
                Native.UpdateLayeredWindow(Handle, screen, ref pos, ref size, memory, ref origin, 0, ref blend, 2);
            }
            finally
            {
                Native.SelectObject(memory, old);
                Native.DeleteObject(bitmap);
                Native.DeleteDC(memory);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }

        private Coat CurrentCoat { get { return (settings.Dog ? Coats.Dogs : Coats.Cats)[settings.Coat]; } }

        // ---------- raton ----------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            moved = false;
            dragFrom = Cursor.Position;
            windowFrom = Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            Point p = Cursor.Position;
            if (Math.Abs(p.X - dragFrom.X) + Math.Abs(p.Y - dragFrom.Y) > 5) moved = true;
            if (moved) Location = new Point(windowFrom.X + p.X - dragFrom.X, windowFrom.Y + p.Y - dragFrom.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                Native.SetForegroundWindow(Handle);     // para que el menu se cierre al hacer clic afuera
                menu.Show(Cursor.Position);
                return;
            }
            if (!dragging) return;
            dragging = false;
            if (moved) { MoveInsideScreen(); SavePosition(); return; }

            if (bubbleLink != null) { Open(bubbleLink); bubbleLink = null; }
            pet.Pet();
            settings.RollDay();
            pet.Say(Lang.T("Hoy: ", "Today: ") + settings.KeysToday.ToString("N0") + Lang.T(" teclas", " keys"), 2.5f);
        }

        private void MoveInsideScreen()
        {
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            Location = new Point(
                Math.Max(area.Left, Math.Min(area.Right - Width, Left)),
                Math.Max(area.Top, Math.Min(area.Bottom - Height, Top)));
        }

        private void SavePosition() { settings.X = Left; settings.Y = Top; settings.Save(); }

        // ---------- menu ----------

        private void BuildMenu()
        {
            while (menu.Items.Count > 0) menu.Items[0].Dispose();

            ToolStripItem count = menu.Items.Add(
                Lang.T("Hoy: ", "Today: ") + settings.KeysToday.ToString("N0") + "  ·  Total: " + settings.KeysTotal.ToString("N0"));
            count.Enabled = false;
            string batteries = settings.ShowBattery ? BatteryText() : "";
            if (batteries.Length > 0) menu.Items.Add(batteries).Enabled = false;
            menu.Items.Add(new ToolStripSeparator());

            Add(menu.Items, Lang.T("Look al azar", "Random look"), false, delegate { RandomLook(); });
            menu.Items[menu.Items.Count - 1].Image = diceIcon;
            menu.Items.Add(new ToolStripSeparator());

            Add(menu.Items, Lang.T("Gato", "Cat"), !settings.Dog, delegate { settings.Dog = false; LookChanged(); });
            Add(menu.Items, Lang.T("Perro", "Dog"), settings.Dog, delegate { settings.Dog = true; LookChanged(); });

            var coats = new ToolStripMenuItem(Lang.T("Pelaje", "Coat"));
            Coat[] options = settings.Dog ? Coats.Dogs : Coats.Cats;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                Add(coats.DropDownItems, options[i].Name, settings.Coat == i, delegate { settings.Coat = index; LookChanged(); });
            }
            menu.Items.Add(coats);

            var boards = new ToolStripMenuItem(Lang.T("Teclado", "Keyboard"));
            for (int i = 0; i < Keyboards.All.Length; i++)
            {
                int index = i;
                Add(boards.DropDownItems, Keyboards.All[i].Name, settings.Keyboard == i, delegate { settings.Keyboard = index; LookChanged(); });
            }
            menu.Items.Add(boards);

            var pads = new ToolStripMenuItem(Lang.T("Mando", "Controller"));
            for (int i = 0; i < Pads.All.Length; i++)
            {
                int index = i;
                Add(pads.DropDownItems, Pads.All[i].Name, settings.Pad == i, delegate { settings.Pad = index; LookChanged(); pet.ShowPad(); });
            }
            menu.Items.Add(pads);

            var headphones = new ToolStripMenuItem(Lang.T("Audífonos", "Headphones"));
            string[] names = { Lang.T("Ninguno", "None"), Lang.T("De diadema", "Classic"), "Gamer" };
            for (int i = 0; i < names.Length; i++)
            {
                var option = (Headphones)i;
                Add(headphones.DropDownItems, names[i], settings.Headphones == option, delegate { settings.Headphones = option; LookChanged(); });
            }
            menu.Items.Add(headphones);

            var sizes = new ToolStripMenuItem(Lang.T("Tamaño", "Size"));
            AddSize(sizes, Lang.T("Pequeño", "Small"), 70);
            AddSize(sizes, Lang.T("Mediano", "Medium"), 100);
            AddSize(sizes, Lang.T("Grande", "Large"), 150);
            AddSize(sizes, Lang.T("Gigante", "Huge"), 220);
            menu.Items.Add(sizes);
            menu.Items.Add(new ToolStripSeparator());

            Add(menu.Items, Lang.T("Modo zurdo (espejo)", "Left-handed (mirror)"), settings.LeftHanded, delegate { ToggleHand(); });
            menu.Items.Add(MicrophoneMenu());
            Add(menu.Items, Lang.T("Mostrar baterías", "Show batteries"), settings.ShowBattery, delegate
            {
                settings.ShowBattery = !settings.ShowBattery;
                settings.Save();
                if (settings.ShowBattery) ReadBattery();
                else ShowBattery(BatteryLevels.None);
            });
            Add(menu.Items, Lang.T("Siempre visible", "Always on top"), settings.TopMost,
                delegate { settings.TopMost = TopMost = !settings.TopMost; settings.Save(); });
            Add(menu.Items, Lang.T("Dejar pasar los clics", "Click-through"), settings.ClickThrough, delegate
            {
                settings.ClickThrough = !settings.ClickThrough;
                ApplyClickThrough();
                settings.Save();
                if (settings.ClickThrough)
                    pet.Say(Lang.T("Mi menú está junto al reloj", "My menu is next to the clock"), 5);
            });
            Add(menu.Items, Lang.T("Iniciar con Windows", "Start with Windows"), Settings.StartWithWindows,
                delegate { Settings.StartWithWindows = !Settings.StartWithWindows; });
            menu.Items.Add(new ToolStripSeparator());

            AddDonations();
            Add(menu.Items, Lang.T("Ver en GitHub", "View on GitHub") + "  (v" + Config.Version + ")", false, delegate { Open(Config.RepoUrl); });
            Add(menu.Items, Lang.T("Salir", "Exit"), false, delegate { Close(); });
        }

        /// <summary>Con que microfono mueve la boca. No silencia el microfono de los demas programas.</summary>
        private ToolStripMenuItem MicrophoneMenu()
        {
            var mics = new ToolStripMenuItem(Lang.T("Mover la boca con el micrófono", "Move mouth with microphone"));
            Add(mics.DropDownItems, Lang.T("Apagado", "Off"), !settings.Talk, delegate { UseMicrophone(false, settings.Microphone); });
            mics.DropDownItems.Add(new ToolStripSeparator());

            List<KeyValuePair<string, string>> found = VoiceMeter.Microphones();
            bool chosen = false;
            foreach (KeyValuePair<string, string> m in found) chosen |= m.Key == settings.Microphone;
            Add(mics.DropDownItems, Lang.T("Predeterminado de Windows", "Windows default"), settings.Talk && !chosen, delegate { UseMicrophone(true, ""); });
            foreach (KeyValuePair<string, string> m in found)
            {
                string id = m.Key;
                Add(mics.DropDownItems, m.Value.Replace("&", "&&"), settings.Talk && id == settings.Microphone, delegate { UseMicrophone(true, id); });
            }
            return mics;
        }

        private void UseMicrophone(bool on, string id)
        {
            settings.Talk = voiceTimer.Enabled = on;
            settings.Microphone = voice.DeviceId = id;
            settings.Save();
            voice.Release();
            pet.Silence();
            if (on) pet.Say(Lang.T("Solo miro el volumen, no te escucho", "I only see the volume, I can't hear you"), 6);
        }

        private void AddDonations()
        {
            if (FirstDonationLink() == null) return;
            var donate = new ToolStripMenuItem(Lang.T("♥ Invítame un café", "♥ Buy me a coffee"));
            foreach (string[] link in Config.DonationLinks)
            {
                string url = link[1];
                if (url.Length > 0) Add(donate.DropDownItems, link[0], false, delegate { Open(url); });
            }
            if (Lang.Spanish && Config.BreBKey.Length > 0)
                Add(donate.DropDownItems, "Bre-B (Colombia): copiar llave " + Config.BreBKey, false, delegate { CopyBreB(); });

            // Con un solo enlace no hace falta submenu: el clic va directo.
            if (donate.DropDownItems.Count == 1)
            {
                donate.DropDownItems.Clear();
                string only = FirstDonationLink();
                donate.Click += delegate { Open(only); };
            }
            menu.Items.Add(donate);
        }

        private void CopyBreB()
        {
            try
            {
                Clipboard.SetText(Config.BreBKey);
                pet.Say("¡Gracias! Llave copiada: " + Config.BreBKey, 7);
            }
            catch (System.Runtime.InteropServices.ExternalException)    // otro programa tiene ocupado el portapapeles
            {
                pet.Say("Mi llave Bre-B es " + Config.BreBKey, 10);
            }
        }

        private static string FirstDonationLink()
        {
            foreach (string[] link in Config.DonationLinks) if (link[1].Length > 0) return link[1];
            return null;
        }

        private static void Add(ToolStripItemCollection items, string text, bool isChecked, EventHandler click)
        {
            items.Add(new ToolStripMenuItem(text, null, click) { Checked = isChecked });
        }

        private void AddSize(ToolStripMenuItem parent, string text, int percent)
        {
            Add(parent.DropDownItems, text, settings.SizePercent == percent, delegate
            {
                // Crece desde la base, para que siga "parada" en el mismo sitio.
                int bottom = Bottom, center = Left + Width / 2;
                settings.SizePercent = percent;
                ResizeCanvas();
                Location = new Point(center - Width / 2, bottom - Height);
                MoveInsideScreen();
                SavePosition();
            });
        }

        private void ToggleHand()
        {
            float before = PetRenderer.CenterX(settings.LeftHanded);
            settings.LeftHanded = !settings.LeftHanded;
            // Se corre la ventana para que la mascota siga en el mismo sitio y solo el raton cambie de lado.
            Left += (int)Math.Round((before - PetRenderer.CenterX(settings.LeftHanded)) * PetScale);
            MoveInsideScreen();
            SavePosition();
            pet.Pet();
        }

        private void RandomLook()
        {
            string before = LookKey();
            do                                      // que siempre se note el cambio
            {
                settings.Dog = random.Next(2) == 0;
                settings.Coat = random.Next((settings.Dog ? Coats.Dogs : Coats.Cats).Length);
                settings.Keyboard = random.Next(Keyboards.All.Length);
                settings.Headphones = (Headphones)random.Next(3);
                settings.Pad = random.Next(Pads.All.Length);
            } while (LookKey() == before);
            LookChanged();
            pet.Say(Lang.T("¡Nuevo look!", "New look!"), 2.5f);
        }

        private string LookKey() { return settings.Dog + "/" + settings.Coat + "/" + settings.Keyboard + "/" + settings.Headphones; }

        private static Bitmap DrawDice()
        {
            var b = new Bitmap(32, 32, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            using (var body = new System.Drawing.Drawing2D.GraphicsPath())
            using (var pen = new Pen(Color.FromArgb(255, 90, 42, 60), 2.4f))
            using (var red = new SolidBrush(Color.FromArgb(255, 232, 72, 92)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TranslateTransform(16, 16);
                g.RotateTransform(-12);
                body.AddArc(-12, -12, 8, 8, 180, 90);
                body.AddArc(4, -12, 8, 8, 270, 90);
                body.AddArc(4, 4, 8, 8, 0, 90);
                body.AddArc(-12, 4, 8, 8, 90, 90);
                body.CloseFigure();
                g.FillPath(red, body);
                g.DrawPath(pen, body);
                foreach (int x in new[] { -6, 0, 6 }) g.FillEllipse(Brushes.White, x - 2.6f, x - 2.6f, 5.2f, 5.2f);
                g.FillEllipse(Brushes.White, 3.4f, -8.6f, 5.2f, 5.2f);
                g.FillEllipse(Brushes.White, -8.6f, 3.4f, 5.2f, 5.2f);
            }
            return b;
        }

        private void LookChanged() { UpdateTrayIcon(); settings.Save(); pet.Pet(); }

        private void ApplyClickThrough()
        {
            int style = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            style = settings.ClickThrough ? style | Native.WS_EX_TRANSPARENT : style & ~Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE, style);
        }

        private void UpdateTrayIcon()
        {
            using (var full = new Bitmap(64, 64, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(full))
                {
                    const float zoom = 64f / 200;
                    g.TranslateTransform((100 - PetRenderer.CenterX(false)) * zoom, -42 * zoom);
                    renderer.Draw(g, zoom, new PetAnimator(1), settings.Dog, CurrentCoat, Keyboards.All[settings.Keyboard], settings.Headphones, Pads.All[settings.Pad], false);
                }
                IntPtr previous = iconHandle;
                iconHandle = full.GetHicon();
                tray.Icon = Icon.FromHandle(iconHandle);
                if (previous != IntPtr.Zero) Native.DestroyIcon(previous);
            }
        }

        private static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            padTimer.Stop();
            batteryTimer.Stop();
            voiceTimer.Stop();
            voice.Release();
            input.Stop();
            tray.Visible = false;
            tray.Dispose();
            SavePosition();
            base.OnFormClosed(e);
        }
    }
}
