// Genera las imagenes del README y el icono sin abrir la ventana.
// Uso: Preview.exe <carpeta de salida> sheet|demo|icon|poses
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Teclapatas
{
    internal static class Preview
    {
        private static readonly PetRenderer Renderer = new PetRenderer();

        private static void Main(string[] args)
        {
            string dir = args[0];
            if (args[1] == "sheet") Sheet(dir);
            else if (args[1] == "demo") Demo(dir);
            else if (args[1] == "poses") Poses(dir);
            else Icon(dir);
        }

        private static void Paint(Graphics g, float x, float y, float scale, PetAnimator a, bool dog, Coat c, int keyboard = 0, Headphones h = Headphones.None, bool leftHanded = false, int pad = 0)
        {
            using (var b = new Bitmap((int)(PetRenderer.Width * scale), (int)(PetRenderer.Height * scale), PixelFormat.Format32bppPArgb))
            {
                using (Graphics t = Graphics.FromImage(b)) Renderer.Draw(t, scale, a, dog, c, Keyboards.All[keyboard], h, Pads.All[pad], leftHanded);
                g.DrawImage(b, x, y, b.Width, b.Height);
            }
        }

        private static PetAnimator Simulate(Mood mood)
        {
            var a = new PetAnimator(4);
            float rate = mood == Mood.Fast ? 12 : mood == Mood.Typing ? 4 : 0, next = 0;
            float total = mood == Mood.Sleep ? 95 : 3.03f;
            bool left = false;
            for (float t = 0; t < total; t += 1 / 60f)
            {
                if (rate > 0 && t >= next) { a.Key(left = !left); next += 1 / rate; }
                a.Step(1 / 60f);
            }
            if (mood == Mood.Happy) { a.Pet(); for (int i = 0; i < 20; i++) a.Step(1 / 60f); }
            return a;
        }

        private static void Sheet(string dir)
        {
            Mood[] moods = { Mood.Idle, Mood.Typing, Mood.Fast, Mood.Happy, Mood.Sleep };
            using (var b = new Bitmap(372 * 5, 312 * 4))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.FromArgb(108, 142, 173));
                    for (int row = 0; row < 4; row++)
                        for (int i = 0; i < 5; i++)
                        {
                            bool dog = row % 2 == 1;
                            Coat[] coats = dog ? Coats.Dogs : Coats.Cats;
                            Paint(g, i * 372, row * 312, 1, Simulate(moods[i]), dog, coats[row < 2 ? 4 : i], row < 2 ? (i + 1) % 4 : i % 4, (Headphones)(1 + (row + i) % 2));
                        }
                }
                b.Save(Path.Combine(dir, "sheet.png"), ImageFormat.Png);
            }
        }

        private static void Demo(string dir)
        {
            var cat = new PetAnimator(7);
            var dog = new PetAnimator(11);
            var random = new Random(3);
            float next = 0.7f, nextDog = 0.8f;
            for (int f = 0; f < 420; f++)               // 16,8 s a 25 cuadros por segundo
            {
                for (int s = 0; s < 2; s++)
                {
                    float t = f / 25f + s / 50f;
                    float rate = t < 2.4f ? 4 : t < 4.6f ? 12 : t > 6.4f && t < 9.4f ? 5 : 0;
                    if (rate > 0 && t >= next) { cat.Key(random.Next(2) == 0 || t > 6); next = t + (0.6f + (float)random.NextDouble() * 0.8f) / rate; }
                    if (rate > 0 && t >= nextDog) { dog.Key(random.Next(2) == 0 || t > 6); nextDog = t + (0.6f + (float)random.NextDouble() * 0.8f) / rate; }
                    if (f == 250 && s == 0) { cat.Pet(); dog.Pet(); }
                    if (t > 4.9f && t < 9.4f)           // raton solo y luego raton + teclas, como jugando
                    {
                        float dx = 9 * (float)Math.Cos(t * 7), dy = 8 * (float)Math.Sin(t * 5);
                        cat.MoveMouse(dx, dy);
                        dog.MoveMouse(-dx, dy);
                        bool down = f % 14 < 3;
                        if (s == 0 && f % 14 == 0 || s == 0 && f % 14 == 3) { cat.ClickMouse(0, down); dog.ClickMouse(0, down); }
                    }
                    if (t > 10.6f)                      // mando
                    {
                        var pad = new PadState();
                        if (t > 11.4f)
                        {
                            pad.Left.X = (float)Math.Sin(t * 3.2);
                            pad.Left.Y = (float)Math.Cos(t * 2.3) * 0.7f;
                            pad.Right.Buttons = t > 14.2f ? (f % 4 < 2 ? 7 : 0) : f % 9 < 4 ? 1 : 0;
                            pad.Face = 1 + f / 9 % 4;
                        }
                        cat.Pad(pad);
                        dog.Pad(pad);
                    }
                    cat.Step(1 / 50f);
                    dog.Step(1 / 50f);
                }
                using (var b = new Bitmap(760, 320))
                {
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.Clear(Color.FromArgb(188, 224, 216));
                        int look = f / 60;              // cambia de estilo cada 2,4 s
                        int[] coats = { 0, 4, 2, 4, 1, 0, 2 }, boards = { 0, 3, 2, 3, 1, 0, 2 }, phones = { 0, 1, 2, 0, 1, 1, 2 }, pads = { 0, 0, 0, 0, 0, 1, 3 };
                        Paint(g, 8, 2, 1, cat, false, Coats.Cats[coats[look]], boards[look], (Headphones)phones[look], false, pads[look]);
                        Paint(g, 384, 2, 1, dog, true, Coats.Dogs[coats[look]], boards[look], (Headphones)phones[look], false, pads[look]);
                    }
                    b.Save(Path.Combine(dir, "f" + f.ToString("000") + ".png"), ImageFormat.Png);
                }
            }
        }

        /// <summary>Imagenes sueltas, con fondo transparente, para la documentacion.</summary>
        private static void Poses(string dir)
        {
            for (int i = 0; i < Coats.Cats.Length; i++)
            {
                Save(dir, "cat" + i, Simulate(Mood.Idle), false, Coats.Cats[i], i == 4 ? 3 : 0, Headphones.None);
                Save(dir, "dog" + i, Simulate(Mood.Idle), true, Coats.Dogs[i], i == 4 ? 3 : 0, Headphones.None);
            }
            for (int i = 0; i < Keyboards.All.Length; i++)
                Save(dir, "board" + i, Simulate(Mood.Typing), i % 2 == 1, i % 2 == 1 ? Coats.Dogs[i] : Coats.Cats[i], i, Headphones.None);
            Save(dir, "phones1", Simulate(Mood.Happy), false, Coats.Cats[0], 0, Headphones.Classic);
            Save(dir, "phones2", Simulate(Mood.Fast), true, Coats.Dogs[2], 2, Headphones.Gamer);
            Save(dir, "typing", Simulate(Mood.Typing), false, Coats.Cats[0], 0, Headphones.None);
            Save(dir, "fast", Simulate(Mood.Fast), true, Coats.Dogs[0], 0, Headphones.None);
            Save(dir, "sleep", Simulate(Mood.Sleep), true, Coats.Dogs[1], 1, Headphones.None);
            Save(dir, "happy", Simulate(Mood.Happy), false, Coats.Cats[4], 3, Headphones.None);

            var play = new PetAnimator(4);
            for (int f = 0; f < 124; f++)
            {
                play.MoveMouse(6, 2);
                if (f % 14 == 0) play.Key(true);
                if (f == 120) play.ClickMouse(0, true);
                play.Step(1 / 60f);
            }
            Save(dir, "play", play, false, Coats.Cats[2], 2, Headphones.Gamer);
            Save(dir, "pad", Gamepad(1), true, Coats.Dogs[0], 0, Headphones.Classic, false, 1);
            for (int i = 0; i < 3; i++)
            {
                PetAnimator hot = Gamepad(1 + i);
                hot.Mood = Mood.Fast; hot.Grimace = i;
                Save(dir, "hot" + i, hot, i == 1, i == 1 ? Coats.Dogs[0] : Coats.Cats[i == 0 ? 0 : 4], i == 2 ? 3 : 0, (Headphones)i, false, i == 2 ? 7 : 1);
            }
            for (int i = 0; i < 4; i++)
            {
                PetAnimator talk = i < 2 ? Simulate(Mood.Idle) : Gamepad(i == 3 ? 1 : 0);
                if (i == 3) { talk.Mood = Mood.Fast; talk.Grimace = 1; }
                for (int f = 0; f < 8; f++) talk.Voice(0.3f * (i == 0 ? 0.12f : i == 1 ? 1f : 0.7f), 0.04f);
                Mood keep = talk.Mood;
                for (int f = 0; f < 6; f++) talk.Step(1 / 60f);
                talk.Mood = keep;
                Save(dir, "talk" + i, talk, i % 2 == 1, i % 2 == 1 ? Coats.Dogs[0] : Coats.Cats[0], i > 1 ? 2 : 0, i == 0 ? Headphones.None : Headphones.Gamer, false, 1);
            }
            var charged = Gamepad(0);
            charged.Battery = new BatteryLevels { Mouse = 82, Keyboard = 38, Pad = 15 };
            Save(dir, "battery", charged, false, Coats.Cats[0], 0, Headphones.None, false, 1);
            var desk = Simulate(Mood.Idle);
            desk.Battery = charged.Battery;
            Save(dir, "battery2", desk, true, Coats.Dogs[1], 2, Headphones.None);
            int[] keys = { 0, 0, 2, 2, 0, 1, 2, 3 };
            for (int i = 0; i < Pads.All.Length; i++)
                Save(dir, "pad" + i, Gamepad(i == 0 ? 0 : 1 + i % 4), i % 2 == 1, i % 2 == 1 ? Coats.Dogs[i / 2 + (i == 7 ? 1 : 0)] : Coats.Cats[i / 2], keys[i], (Headphones)(i % 3), false, i);
            Save(dir, "left", play, false, Coats.Cats[2], 2, Headphones.Gamer, true);
        }

        private static PetAnimator Gamepad(int pose)
        {
            var a = new PetAnimator(4);
            var s = new PadState();
            a.Pad(s);
            for (int f = 0; f < 60; f++) a.Step(1 / 60f);
            s.Left.X = pose == 1 ? 1 : pose == 2 ? -1 : 0.4f;
            s.Left.Y = pose == 3 ? 0.9f : 0;
            s.Right.Trigger = pose == 2 ? 1 : 0;
            a.Pad(s);
            for (int f = 0; f < 50; f++) a.Step(1 / 60f);
            if (pose > 0) { s.Right.Buttons = 1; s.Face = pose; a.Pad(s); }
            for (int f = 0; f < 3; f++) a.Step(1 / 60f);
            return a;
        }

        private static void Save(string dir, string name, PetAnimator a, bool dog, Coat c, int keyboard, Headphones h, bool leftHanded = false, int pad = 0)
        {
            using (var b = new Bitmap(PetRenderer.Width * 2, PetRenderer.Height * 2, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(b)) Renderer.Draw(g, 2, a, dog, c, Keyboards.All[keyboard], h, Pads.All[pad], leftHanded);
                b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
            }
        }

        private static void Icon(string dir)
        {
            var a = new PetAnimator(1);
            a.Step(0.01f);
            using (var full = new Bitmap(PetRenderer.Width * 2, 312 * 2, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(full)) Renderer.Draw(g, 2, a, false, Coats.Cats[0], Keyboards.All[0], Headphones.None, Pads.All[0], false);
                using (Bitmap head = full.Clone(new Rectangle(224, 74, 400, 400), PixelFormat.Format32bppPArgb))
                    head.Save(Path.Combine(dir, "icon.png"), ImageFormat.Png);
            }
        }
    }
}
