using System;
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
        private readonly Timer timer = new Timer();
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
                renderer.Draw(g, PetScale, pet, settings.Dog, CurrentCoat, Keyboards.All[settings.Keyboard], settings.Headphones, settings.LeftHanded);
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
                    renderer.Draw(g, zoom, new PetAnimator(1), settings.Dog, CurrentCoat, Keyboards.All[settings.Keyboard], settings.Headphones, false);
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
            input.Stop();
            tray.Visible = false;
            tray.Dispose();
            SavePosition();
            base.OnFormClosed(e);
        }
    }
}
