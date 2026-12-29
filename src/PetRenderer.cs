using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Teclapatas
{
    internal enum Headphones { None, Classic, Gamer }

    /// <summary>
    /// Dibuja la mascota con vectores (se ve nitida a cualquier tamano).
    /// Todo va primero a una lista de capas para poder pintar debajo un borde blanco tipo
    /// calcomania, que la hace legible sobre cualquier fondo de pantalla.
    /// </summary>
    internal sealed class PetRenderer
    {
        public const int Width = 372, Height = 312;
        private const float OffsetY = 24;

        /// <summary>Centro de la mascota en la ventana. El raton ocupa el otro lado.</summary>
        public static float CenterX(bool leftHanded) { return leftHanded ? 160 : Width - 160; }

        private bool flip;          // diestra: el dibujo base se voltea
        private float ScreenSide { get { return flip ? -1 : 1; } }

        private sealed class Layer
        {
            public GraphicsPath Path;
            public Color Fill;
            public float Tube;          // > 0: el trazo se pinta como un tubo de ese grosor
            public float Outline;
            public bool Sticker;
        }

        private readonly List<Layer> layers = new List<Layer>();
        private Matrix transform = new Matrix();
        private Coat coat;
        private KeyboardStyle board;
        private PadStyle padStyle;
        private PetAnimator pet;

        public void Draw(Graphics g, float scale, PetAnimator animator, bool dog, Coat colors, KeyboardStyle keyboard, Headphones headphones, PadStyle pad, bool leftHanded)
        {
            padStyle = pad;
            flip = !leftHanded;
            pet = animator;
            coat = colors;
            board = keyboard;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            GraphicsState initial = g.Save();
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(0, OffsetY);

            layers.Clear();
            SetTransform(0, 0, 0, 0, 0);
            Tail(dog);
            SetTransform(Lean, 0, 0, 0, 0);
            Body(dog);
            HeadGroup(dog, headphones);
            SetTransform(0, 0, 0, 0, 0);
            Keyboard();
            Mouse();
            if (pet.Hold > 0.02f) Gamepad();
            Arm(pet.Left, true);
            Arm(pet.Right, false);

            // La mascota nos mira de frente: su izquierda es la derecha de la pantalla. El dibujo base
            // tiene el raton a la derecha de la pantalla, o sea en su izquierda (zurda). Para la diestra se voltea.
            GraphicsState unflipped = g.Save();
            if (flip)
            {
                g.TranslateTransform(Width, 0);
                g.ScaleTransform(-1, 1);
            }
            Flush(g);
            g.Restore(unflipped);

            foreach (Particle p in pet.Particles) DrawParticle(g, p, flip);
            if (pet.Bubble != null) DrawBubble(g, pet.Bubble, CenterX(leftHanded));
            g.Restore(initial);
        }

        // ---------- partes ----------

        private void Tail(bool dog)
        {
            float s = (float)Math.Sin(pet.TailPhase), s2 = (float)Math.Sin(pet.TailPhase - 0.9);
            var p = new GraphicsPath();
            if (dog)
            {
                p.AddBezier(200, 238, 232, 232, 246 + s * 6, 212, 250 + s * 14, 184);
                Tube(p, coat.Dark, 19);
            }
            else
            {
                p.AddBezier(200, 246, 262, 250, 252 + s * 8, 196, 274 + s2 * 13, 164);
                Tube(p, coat.Dark, 15);
            }
        }

        private void Body(bool dog)
        {
            float b = Breath() * 1.6f;
            var p = new GraphicsPath();
            p.AddClosedCurve(new[] { P(160, 150), P(204 + b, 178), P(218 + b, 226), P(196, 256), P(124, 256), P(102 - b, 226), P(116 - b, 178) }, 0.6f);
            Shape(p, coat.Fur, 4, true);
            Ellipse(160, 212, 31 + b, 34, coat.Light, 0);
        }

        private void HeadGroup(bool dog, Headphones headphones)
        {
            float y = pet.HeadY + Breath() * 1.5f;
            SetTransform(Lean, y, pet.HeadTilt, 160, 176);
            if (dog) DogHead(y); else CatHead();
            Collar();
            Face(dog);
            if (headphones != Headphones.None) DrawHeadphones(dog, headphones == Headphones.Gamer);
            if (coat.Girl) { if (dog) Bow(204, 74); else Flower(210, 66); }
        }

        private void CatHead()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float swing = pet.EarSwing * 0.35f;
                PointF tip = P(160 + side * 63 + swing, 30);
                var ear = new GraphicsPath();
                ear.AddClosedCurve(new[] { P(160 + side * 74, 104), P(160 + side * 72, 62), tip, P(160 + side * 38, 52), P(160 + side * 14, 78) }, 0.28f);
                Shape(ear, IsSiamese ? coat.Dark : coat.Fur, 4, true);
                var inner = new GraphicsPath();
                inner.AddClosedCurve(new[] { P(160 + side * 64, 88), P(160 + side * 63, 64), P(160 + side * 60 + swing, 45), P(160 + side * 42, 62), P(160 + side * 34, 80) }, 0.28f);
                Shape(inner, Color.FromArgb(255, 244, 160, 160), 0, false);
            }
            var head = new GraphicsPath();
            head.AddClosedCurve(new[] { P(160, 64), P(210, 78), P(240, 124), P(216, 166), P(160, 178), P(104, 166), P(80, 124), P(110, 78) }, 0.55f);
            Shape(head, coat.Fur, 4, true);

            if (IsSiamese) Ellipse(160, 138, 42, 34, Color.FromArgb(105, coat.Dark), 0);
            else
            {
                Stripe(160, 68, 160, 90); Stripe(143, 70, 146, 86); Stripe(177, 70, 174, 86);
                Stripe(87, 122, 100, 125); Stripe(90, 137, 102, 137);
                Stripe(233, 122, 220, 125); Stripe(230, 137, 218, 137);
            }
        }

        private void DogHead(float y)
        {
            var head = new GraphicsPath();
            head.AddClosedCurve(new[] { P(160, 58), P(204, 70), P(228, 118), P(212, 164), P(160, 180), P(108, 164), P(92, 118), P(116, 70) }, 0.55f);
            Shape(head, coat.Fur, 4, true);

            var patch = new GraphicsPath();         // mancha en un ojo
            patch.AddEllipse(170, 92, 46, 54);
            Shape(patch, Color.FromArgb(coat.Fur.GetBrightness() > 0.9f ? 255 : 120, coat.Dark), 0, false);

            for (int side = -1; side <= 1; side += 2)
            {
                SetTransform(Lean, y, pet.HeadTilt + pet.EarSwing * 1.1f + side * -Math.Min(7, Math.Abs(pet.HeadY)) * 1.2f, 160 + side * 46, 76);
                var ear = new GraphicsPath();
                ear.AddClosedCurve(new[] { P(160 + side * 32, 66), P(160 + side * 62, 68), P(160 + side * 86, 104), P(160 + side * 88, 146), P(160 + side * 70, 150), P(160 + side * 58, 112) }, 0.5f);
                Shape(ear, coat.Dark, 4, true);
            }
            SetTransform(Lean, y, pet.HeadTilt, 160, 176);
        }

        private void DrawHeadphones(bool dog, bool gamer)
        {
            float half = dog ? 66 : 77, y = 114, top = dog ? 27 : 35;
            Color dark = Color.FromArgb(255, 30, 32, 46), light = Hue(pet.Time * 70);
            Color band = gamer ? dark : Color.FromArgb(255, 238, 240, 247);

            var arc = new GraphicsPath();
            arc.AddBezier(160 - half, y - 8, 160 - half, top, 160 + half, top, 160 + half, y - 8);
            Tube(arc, band, gamer ? 13 : 9);
            if (gamer)
            {
                var glow = new GraphicsPath();
                glow.AddBezier(160 - half + 10, y - 40, 160 - half + 28, top + 13, 160 + half - 28, top + 13, 160 + half - 10, y - 40);
                Stroke(glow, light, 2.6f);

                var boom = new GraphicsPath();      // microfono
                boom.AddBezier(160 - half, y + 16, 160 - half + 4, y + 44, 116, y + 52, 131, y + 50);
                Stroke(boom, dark, 5);
                Ellipse(133, y + 50, 7, 5.5f, dark, 0);
                Ellipse(131, y + 48.5f, 2, 1.6f, light, 0);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 160 + side * (half + 1);
                Ellipse(x - side * 7, y, 8, 20, Color.FromArgb(255, 74, 76, 96), 3);
                Ellipse(x + side * 2, y, 12, 24, gamer ? dark : coat.Collar, 4);
                if (gamer)
                {
                    var ring = new GraphicsPath();
                    ring.AddEllipse(x + side * 2 - 6, y - 15, 12, 30);
                    Stroke(ring, light, 3.2f);
                }
                else Ellipse(x + side * 3, y - 6, 3.5f, 9, Color.FromArgb(110, 255, 255, 255), 0);
            }
        }

        private void Flower(float x, float y)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = i * Math.PI * 2 / 5 - Math.PI / 2;
                Ellipse(x + 9.5f * (float)Math.Cos(a), y + 9.5f * (float)Math.Sin(a), 7.5f, 7.5f, Color.White, 3);
            }
            for (int i = 0; i < 5; i++)
            {
                double a = i * Math.PI * 2 / 5 - Math.PI / 2;
                Ellipse(x + 8 * (float)Math.Cos(a), y + 8 * (float)Math.Sin(a), 7, 7, Color.White, 0);
            }
            Ellipse(x, y, 5.5f, 5.5f, Color.FromArgb(255, 255, 209, 82), 0);
        }

        private void Bow(float x, float y)
        {
            for (int side = -1; side <= 1; side += 2)
                Quad(new[] { P(x, y), P(x + side * 14, y - 12), P(x + side * 24, y - 10), P(x + side * 24, y + 9), P(x + side * 14, y + 12) }, coat.Collar, 0.45f, 4, true);
            Ellipse(x, y, 6.5f, 7.5f, coat.Collar, 3.5f);
        }

        private void Heart(float x, float y, float s, Color color)
        {
            var p = new GraphicsPath();
            p.AddBezier(x, y + 9 * s, x - 17 * s, y - 3 * s, x - 8 * s, y - 14 * s, x, y - 5 * s);
            p.AddBezier(x, y - 5 * s, x + 8 * s, y - 14 * s, x + 17 * s, y - 3 * s, x, y + 9 * s);
            Shape(p, color, 0, false);
        }

        private bool IsSiamese { get { return coat == Coats.Cats[3]; } }

        private void Collar()
        {
            var band = new GraphicsPath();
            band.AddBezier(122, 176, 140, 190, 180, 190, 198, 176);
            Tube(band, coat.Collar, 8);
            Ellipse(160, 194, 8, 8, Color.FromArgb(255, 255, 209, 82), 3);
        }

        private void Face(bool dog)
        {
            const float eyeY = 121;
            float gap = dog ? 27 : 33;
            Mood mood = pet.Mood;

            // hocico
            if (dog) Ellipse(160, 150, 32, 23, coat.Light, 0);
            else { Ellipse(148, 150, 17, 13, coat.Light, 0); Ellipse(172, 150, 17, 13, coat.Light, 0); }

            Color eye = Color.FromArgb(255, 38, 28, 36);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 160 + side * gap;
                Color stroke = dog && side == 1 && coat.Fur.GetBrightness() > 0.9f || coat.Fur.GetBrightness() < 0.35f ? Color.White : eye;
                if (mood == Mood.Happy) Arc(x - 11, eyeY - 6, 22, 18, 200, 140, stroke, 4.5f);
                else if (mood == Mood.Fast && pet.Grimace == 2)     // ojos apretados: > <
                {
                    Line(x - side * -9, eyeY - 9, x - side * 9, eyeY, stroke, 4.5f);
                    Line(x - side * -9, eyeY + 9, x - side * 9, eyeY, stroke, 4.5f);
                }
                else if (mood == Mood.Sleep) Arc(x - 11, eyeY - 10, 22, 16, 20, 140, stroke, 4.5f);
                else
                {
                    float open = Math.Max(0.1f, 1 - pet.Blink), size = mood == Mood.Fast ? 1.12f : 1f;
                    float dx = ScreenSide * pet.LookX * 4, dy = pet.LookY * 3;
                    Ellipse(x, eyeY, 14.5f * size, 16.5f * size * open, Color.White, 0);
                    Ellipse(x + dx, eyeY + dy * open, 11.5f * size, 13.5f * size * open, eye, 0);
                    if (open > 0.5f)
                    {
                        Ellipse(x + dx - 3.5f, eyeY + dy - 5, 4.2f, 4.6f, Color.White, 0);
                        Ellipse(x + dx + 4, eyeY + dy + 5, 2, 2, Color.FromArgb(200, 255, 255, 255), 0);
                    }
                    if (coat.Girl)                  // pestañas
                    {
                        Line(x + side * 12, eyeY - 9, x + side * 19, eyeY - 14, eye, 3);
                        Line(x + side * 14, eyeY - 3, x + side * 21, eyeY - 5, eye, 3);
                    }
                    if (mood == Mood.Fast)          // cejas de concentracion
                        Line(x - side * 12, eyeY - 18, x + side * 11, eyeY - 25, coat.Line, 4.5f);
                }
                Ellipse(160 + side * (gap + 23), 146, 9, 5.5f, Color.FromArgb(120, 255, 120, 130), 0);
            }

            float ny = dog ? 138 : 141;
            bool talking = pet.Talking && mood != Mood.Sleep;
            if (talking)        // habla: la boca sigue el volumen de la voz
            {
                float open = pet.Mouth, half = 7 + 4.5f * open, top = ny + 10.5f, h = 3 + 17 * open;
                var speak = new GraphicsPath();
                speak.AddClosedCurve(new[] { P(160 - half, top + h * 0.22f), P(160, top), P(160 + half, top + h * 0.22f), P(160 + half * 0.72f, top + h * 0.8f), P(160, top + h), P(160 - half * 0.72f, top + h * 0.8f) }, 0.5f);
                Shape(speak, Color.FromArgb(255, 122, 40, 52), 3, false);
                if (open > 0.3f) Ellipse(160, top + h * 0.78f, half * 0.55f, h * 0.17f, Color.FromArgb(255, 255, 134, 144), 0);
            }
            else if (mood == Mood.Fast && pet.Grimace == 1)      // dientes apretados
            {
                Quad(new[] { P(143, ny + 10), P(177, ny + 10), P(174, ny + 23), P(146, ny + 23) }, Color.White, 0.25f, 3, false);
                Line(145, ny + 16.5f, 175, ny + 16.5f, coat.Line, 2);
                for (int i = -2; i <= 2; i++) Line(160 + i * 6, ny + 11, 160 + i * 5.6f, ny + 22, coat.Line, 2);
            }
            else if (mood == Mood.Fast || mood == Mood.Happy)
            {
                var mouth = new GraphicsPath();
                mouth.AddClosedCurve(new[] { P(149, ny + 12), P(160, ny + 14), P(171, ny + 12), P(167, ny + 24), P(160, ny + 27), P(153, ny + 24) }, 0.5f);
                Shape(mouth, Color.FromArgb(255, 122, 40, 52), 3, false);
                Ellipse(160, ny + 22, 5.5f, 4, Color.FromArgb(255, 255, 134, 144), 0);
            }
            if (talking || mood != Mood.Fast || pet.Grimace != 1)
            {
                Arc(147, ny + 2, 13, 13, 10, 150, coat.Line, 3.2f);
                Arc(160, ny + 2, 13, 13, 20, 150, coat.Line, 3.2f);
            }

            if (dog)
            {
                if (mood == Mood.Typing && !talking)    // lengua afuera, concentrado
                    Ellipse(168, ny + 19, 5, 7, Color.FromArgb(255, 255, 134, 144), 2);
                Ellipse(160, ny, 11, 8, eye, 0);
                Ellipse(157, ny - 3, 3.5f, 2, Color.FromArgb(150, 255, 255, 255), 0);
            }
            else
            {
                var nose = new GraphicsPath();
                nose.AddClosedCurve(new[] { P(153, ny - 3), P(167, ny - 3), P(160, ny + 5) }, 0.35f);
                Shape(nose, Color.FromArgb(255, 238, 110, 122), 0, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Line(160 + side * 62, 144, 160 + side * 92, 138, Color.FromArgb(190, coat.Line), 2.2f);
                    Line(160 + side * 61, 153, 160 + side * 91, 156, Color.FromArgb(190, coat.Line), 2.2f);
                }
            }
        }

        private void Arm(Paw paw, bool left)
        {
            float side = left ? -1 : 1;
            float lift = Ease(paw.Lift);
            float x = 160 + side * 45 + paw.X * 15;
            float y = 236 - lift * 34;
            float grip = left ? 0 : Ease(pet.Grip), shoulder = 160 + side * 43 + Lean;
            float elbow = 160 + side * (58 + lift * 9), wrist = x + side * (6 + lift * 5);
            if (grip > 0)       // de la tecla al raton, con un saltito en el camino
            {
                float hop = (float)Math.Sin(Math.PI * grip) * 22;
                x += (MouseCenter.X - x) * grip;
                y += (MouseCenter.Y - 9 - y) * grip - hop;
                elbow += (shoulder + 38 - elbow) * grip;
                wrist += (x - 8 - wrist) * grip;
            }
            float hold = Ease(pet.Hold), width = 22;
            PointF palm = PadPoint(side * 55, 1);
            if (hold > 0)       // las dos patas rodean el mando por los costados
            {
                x += (palm.X - x) * hold;
                y += (palm.Y - y) * hold - (float)Math.Sin(Math.PI * hold) * 10;
                elbow += (shoulder + side * 27 - elbow) * hold;
                wrist += (x + side * 14 - wrist) * hold;
                width += 5 * hold;
                lift *= 1 - hold;
            }
            var arm = new GraphicsPath();
            shoulder += side * 8 * hold;
            arm.AddBezier(shoulder, 196 + 1 * hold, elbow, 206 - 4 * grip - 5 * hold, wrist, y - 14 - 6 * grip, x + side * 3 * hold, y - 3 + 14 * hold);
            Tube(arm, coat.Fur, width);
            if (hold > 0.5f)
            {
                Grasp(left ? -1 : 1, left ? pet.PadLeft : pet.PadRight, left ? pet.TapLeft : pet.TapRight, x - palm.X, y - palm.Y);
                return;
            }
            Ellipse(x, y, 17 + lift, 13.5f + lift, coat.Light, 4);
            Line(x - 5, y + 4, x - 5, y + 10, coat.Line, 2.6f);
            Line(x + 5, y + 4, x + 5, y + 10, coat.Line, 2.6f);
        }

        /// <summary>Pata que agarra el mando: el indice en el gatillo y los otros dedos alrededor de la empunadura.</summary>
        private void Grasp(int side, PadHand hand, float tap, float dx, float dy)
        {
            float squeeze = Math.Max(hand.Trigger * 3.5f, tap * 2);
            float[][] lobes =       // x hacia afuera, y, radios
            {
                new[] { 55f, 2, 13, 21 }, new[] { 47f, 14.5f, 10, 8 }, new[] { 45f - tap, 2, 11.5f, 8.5f },
                new[] { 43f, -20 + squeeze, 14, 8 }
            };
            for (int pass = 0; pass < 2; pass++)        // primero los contornos y luego los rellenos: quedan unidos
                foreach (float[] l in lobes)
                {
                    PointF p = Move(PadPoint(side * l[0], l[1]), dx, dy);
                    float grow = pass == 0 ? 2 : 0;
                    var e = new GraphicsPath();
                    e.AddEllipse(p.X - l[2] - grow, p.Y - l[3] - grow, (l[2] + grow) * 2, (l[3] + grow) * 2);
                    Shape(e, pass == 0 ? coat.Line : coat.Light, 0, false);
                }
            Crease(side, 40, 9, 53, 10, dx, dy);        // pliegues entre los dedos
            Crease(side, 46, 21, 57, 20.5f, dx, dy);

            var back = new GraphicsPath();              // el pelaje del brazo cubre el borde de afuera
            back.AddBezier(Move(PadPoint(side * 62, -17), dx, dy), Move(PadPoint(side * 71, -8), dx, dy),
                           Move(PadPoint(side * 71, 11), dx, dy), Move(PadPoint(side * 63, 20), dx, dy));
            Stroke(back, coat.Fur, 6.5f);
        }

        private void Crease(int side, float x0, float y0, float x1, float y1, float dx, float dy)
        {
            PointF a = Move(PadPoint(side * x0, y0), dx, dy), b = Move(PadPoint(side * x1, y1), dx, dy);
            Line(a.X, a.Y, b.X, b.Y, coat.Line, 3);
        }

        private static PointF Move(PointF p, float dx, float dy) { return P(p.X + dx, p.Y + dy); }

        // El mando se corre un poco hacia donde se mueven las palancas.
        private float PadX { get { return 160 + ScreenSide * Both(pet.PadLeft.X + pet.PadRight.X) * 4; } }
        private float PadY { get { return 218 + Both(pet.PadLeft.Y + pet.PadRight.Y) * 3; } }
        private static float Both(float v) { return Math.Max(-1, Math.Min(1, v)); }

        private float PadAngle { get { return ScreenSide * (pet.PadLeft.X + pet.PadRight.X) * 5; } }

        private PointF PadPoint(float x, float y)
        {
            double a = PadAngle * Math.PI / 180;
            return P(PadX + x * (float)Math.Cos(a) - y * (float)Math.Sin(a), PadY + x * (float)Math.Sin(a) + y * (float)Math.Cos(a));
        }

        /// <summary>
        /// Mando visto por detras, como se ve de frente a alguien que juega: los botones los ve la mascota
        /// y a nosotros nos quedan los gatillos y la luz.
        /// </summary>
        private void Gamepad()
        {
            float size = Ease(pet.Hold);
            transform.Dispose();
            transform = new Matrix();
            transform.Translate(PadX, PadY);
            transform.Rotate(PadAngle);
            transform.Scale(size, size);

            Color shell = padStyle.Auto ? board.Shell : padStyle.Shell, accent = padStyle.Auto ? board.Accent : padStyle.Accent;
            bool darkShell = shell.GetBrightness() < 0.4f;
            Color ink = darkShell ? Color.FromArgb(255, 190, 195, 210) : Color.FromArgb(255, 74, 76, 96);
            Color navy = darkShell ? Color.FromArgb(255, 92, 96, 118) : Color.FromArgb(255, 68, 72, 100);
            for (int side = -1; side <= 1; side += 2)       // gatillos: se hunden y toman color al apretarlos
            {
                float press = (side < 0 ? pet.PadLeft : pet.PadRight).Trigger, y = press * 4;
                Quad(new[] { P(side * 15, -8), P(side * 18, -16 + y), P(side * 44, -15 + y), P(side * 47, -5) }, Mix(navy, accent, press), 0.3f, 3.5f, false);
            }
            PointF[] outline = { P(0, -10), P(24, -12), P(40, -9), P(46, 3), P(48, 15), P(43, 24), P(34, 22), P(25, 14), P(14, 12), P(0, 12),
                                 P(-14, 12), P(-25, 14), P(-34, 22), P(-43, 24), P(-48, 15), P(-46, 3), P(-40, -9), P(-24, -12) };
            Quad(outline, shell, 0.45f, 0, false);
            Quad(new[] { P(-42, -1), P(0, -2), P(42, -1), P(44, 10), P(30, 17), P(24, 13), P(0, 11), P(-24, 13), P(-30, 17), P(-44, 10) }, Mix(shell, ink, 0.24f), 0.3f, 0, false);
            for (int side = -1; side <= 1; side += 2)       // empunaduras de color
                Quad(new[] { P(side * 24, 13), P(side * 32, 4), P(side * 45, 3), P(side * 47, 15), P(side * 43, 23), P(side * 34, 21) }, accent, 0.4f, 0, false);
            var border = new GraphicsPath();
            border.AddClosedCurve(outline, 0.45f);
            Stroke(border, coat.Line, 4);

            Battery(0, -4, pet.Battery.Pad);

            // Luz: se enciende con cualquier boton, del color del boton de accion.
            Color[] faces = { Color.FromArgb(255, 70, 206, 96), Color.FromArgb(255, 245, 72, 84), Color.FromArgb(255, 74, 150, 255), Color.FromArgb(255, 255, 206, 48) };
            float glow = Math.Min(1, pet.PadGlow * 1.6f);
            Color rest = padStyle.Auto && board.Rgb ? Hue(pet.Time * 70) : coat.Line;
            Color light = Mix(rest, pet.PadFace > 0 ? faces[pet.PadFace - 1] : accent, glow);
            if (glow > 0.05f) Ellipse(0, 4.5f, 13 * glow, 6 * glow, Color.FromArgb((int)(110 * glow), light), 0);
            Line(-4 - glow * 2, 4.5f, 4 + glow * 2, 4.5f, light, 4 + glow * 1.5f);
            SetTransform(0, 0, 0, 0, 0);
        }

        /// <summary>Se inclina un poco hacia el raton para alcanzarlo.</summary>
        private float Lean { get { return 9 * Ease(pet.Grip); } }

        private PointF MouseCenter { get { return P(313 + ScreenSide * pet.MouseX * 13, 243 + pet.MouseY * 7); } }

        /// <summary>Pilita con su nivel: verde, amarilla o roja. No dibuja nada si no se conoce.</summary>
        private void Battery(float x, float y, int level)
        {
            if (level < 0) return;
            Color dark = Color.FromArgb(255, 36, 38, 52);
            Color c = level <= 20 ? Color.FromArgb(255, 245, 72, 72) : level <= 45 ? Color.FromArgb(255, 255, 190, 50) : Color.FromArgb(255, 70, 210, 104);
            if (level <= 20 && pet.Time % 1.2f > 0.8f) c = Color.FromArgb(255, 255, 176, 176);      // parpadea
            float tip = ScreenSide, a = x - tip * 9, b = a + tip * 18 * Math.Max(0.14f, Math.Min(1, level / 100f));
            Color light = Color.FromArgb(255, 250, 250, 255);
            Line(x + tip * 12, y - 1.5f, x + tip * 12, y + 1.5f, light, 6);
            Quad(Box(x - 13, y - 7.2f, x + 13, y + 7.2f), light, 0.12f, 0, false);
            Line(x + tip * 12, y - 1.5f, x + tip * 12, y + 1.5f, dark, 3);
            Quad(Box(x - 11.4f, y - 5.7f, x + 11.4f, y + 5.7f), dark, 0.1f, 0, false);
            Quad(Box(x - 9.4f, y - 3.7f, x + 9.4f, y + 3.7f), light, 0.05f, 0, false);
            Quad(Box(a, y - 3.4f, b, y + 3.4f), c, 0.05f, 0, false);
        }

        private static PointF[] Box(float x0, float y0, float x1, float y1) { return new[] { P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1) }; }

        private void Mouse()
        {
            Quad(new[] { P(281, 217), P(343, 217), P(352, 270), P(287, 270) }, board.Pad, 0.12f, 4, true);
            if (board.Hearts) Heart(341, 262, 0.5f, Color.White);
            if (board.Rgb) Line(292, 265, 345, 265, Hue(pet.Time * 70), 3);

            Battery(332, 261, pet.Battery.Mouse);
            PointF c = MouseCenter;
            Color shell = board.Shell, lit = board.Rgb ? Hue(pet.Time * 70) : board.Lit;
            Ellipse(c.X, c.Y, 15, 20, shell, 3.5f);
            // La mascota nos mira de frente, asi que los botones quedan hacia nosotros.
            Button(c, -1, Mix(shell, lit, pet.ButtonLeft));
            Button(c, 1, Mix(shell, lit, pet.ButtonRight));
            Line(c.X, c.Y + 2, c.X, c.Y + 19, coat.Line, 2);
            Line(c.X, c.Y + 9, c.X, c.Y + 13, board.Rgb ? lit : Mix(board.Accent, lit, pet.ButtonWheel), 4.5f);
        }

        private void Button(PointF c, int side, Color color)
        {
            var p = new GraphicsPath();
            p.AddArc(c.X - 13.2f, c.Y - 18.2f, 26.4f, 36.4f, 90, -90 * side);
            p.AddLine(c.X + side * 13.2f, c.Y, c.X, c.Y);
            p.CloseFigure();
            Shape(p, color, 0, false);
        }

        private static float Ease(float t) { return t * t * (3 - 2 * t); }

        private static PointF Board(float u, float v)
        {
            float half = 96 + 14 * v;
            return P(160 - half + 2 * half * u, 214 + 48 * v);
        }

        private void Keyboard()
        {
            Quad(new[] { P(64, 214), P(256, 214), P(270, 264), P(270, 273), P(50, 273), P(50, 264) }, board.Base, 0.12f, 4, true);
            Quad(new[] { P(65, 215), P(255, 215), P(268, 263), P(52, 263) }, board.Plate, 0.08f, 0, false);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 10; col++)
                    KeyCap(row * 10 + col, 0.025f + col * 0.095f, 0.025f + (col + 1) * 0.095f, row);
            float[] edges = { 0.025f, 0.12f, 0.215f, 0.785f, 0.88f, 0.975f };
            for (int i = 0; i < 5; i++) KeyCap(30 + i, edges[i], edges[i + 1], 3);
            Battery(243, 266, pet.Battery.Keyboard);
        }

        private void KeyCap(int index, float u0, float u1, int row)
        {
            float glow = pet.KeyGlow[index];
            float v0 = 0.06f + row * 0.225f, v1 = v0 + 0.185f, gap = 0.008f, press = glow * 0.035f;
            bool accent = (index * 7 + row) % 11 == 0, fast = pet.Mood == Mood.Fast && pet.Hold < 0.5f, rainbow = board.Rgb || fast;
            Color cap = accent ? board.Accent : board.Cap;
            Color lit = rainbow ? Hue(index % 10 * 26 + row * 18 + pet.Time * (fast ? 260 : 70)) : board.Lit;
            if (fast) glow = Math.Max(glow, board.Rgb ? 0.8f : 0.45f);
            else if (board.Rgb) glow = 0.42f + 0.58f * glow;
            Quad(new[] { Board(u0 + gap, v0 + press), Board(u1 - gap, v0 + press), Board(u1 - gap, v1 + press), Board(u0 + gap, v1 + press) }, Mix(cap, lit, glow), 0.12f, 0, false);
            if (board.Hearts && (accent || index == 32))
            {
                PointF c = Board((u0 + u1) / 2, (v0 + v1) / 2 + press);
                Heart(c.X, c.Y + 1, 0.36f, accent ? Color.White : board.Accent);
            }
        }

        // ---------- particulas y globo ----------

        private static void DrawParticle(Graphics g, Particle p, bool flip)
        {
            float t = p.Age / p.Life;
            int a = (int)(255 * Math.Min(1, (1 - t) * 2.2f));
            GraphicsState state = g.Save();
            g.TranslateTransform(flip ? Width - p.X : p.X, p.Y);       // sin voltear: una Z al reves no es una Z
            using (var path = new GraphicsPath())
            {
                Color c;
                if (p.Kind == ParticleKind.Heart)
                {
                    path.AddBezier(0, 9, -17, -3, -8, -14, 0, -5);
                    path.AddBezier(0, -5, 8, -14, 17, -3, 0, 9);
                    c = Color.FromArgb(a, 255, 92, 122);
                }
                else if (p.Kind == ParticleKind.Sweat)
                {
                    path.AddBezier(0, -8, 8, 3, 4, 7, 0, 7);
                    path.AddBezier(0, 7, -4, 7, -8, 3, 0, -8);
                    c = Color.FromArgb(a, 96, 190, 255);
                }
                else if (p.Kind == ParticleKind.Star)
                {
                    path.AddPolygon(new[] { P(0, -9), P(2.4f, -2.4f), P(9, 0), P(2.4f, 2.4f), P(0, 9), P(-2.4f, 2.4f), P(-9, 0), P(-2.4f, -2.4f) });
                    c = Color.FromArgb(a, 255, 205, 74);
                }
                else
                {
                    float s = 6 + 5 * t;
                    path.AddLines(new[] { P(-s, -s), P(s, -s), P(-s, s), P(s, s) });
                    using (var halo = RoundPen(Color.FromArgb(a, 255, 255, 255), 8)) g.DrawPath(halo, path);
                    using (var pen = RoundPen(Color.FromArgb(a, 92, 110, 190), 3.6f)) g.DrawPath(pen, path);
                    g.Restore(state);
                    return;
                }
                using (var halo = RoundPen(Color.FromArgb(a, 255, 255, 255), 5)) g.DrawPath(halo, path);
                using (var brush = new SolidBrush(c)) g.FillPath(brush, path);
            }
            g.Restore(state);
        }

        private static void DrawBubble(Graphics g, string text, float centerX)
        {
            using (var font = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                SizeF size = g.MeasureString(text, font, 270, center);
                float w = size.Width + 22, h = size.Height + 10, x = centerX - w / 2, y = 22 - h / 2;
                y = Math.Max(y, -OffsetY + 3);
                using (var path = new GraphicsPath())
                {
                    float r = Math.Min(28, h);
                    path.AddArc(x, y, r, r, 180, 90);
                    path.AddArc(x + w - r, y, r, r, 270, 90);
                    path.AddArc(x + w - r, y + h - r, r, r, 0, 90);
                    path.AddLines(new[] { P(centerX + 8, y + h), P(centerX, y + h + 9), P(centerX - 8, y + h) });
                    path.AddArc(x, y + h - r, r, r, 90, 90);
                    path.CloseFigure();
                    g.FillPath(Brushes.White, path);
                    using (var pen = RoundPen(Color.FromArgb(255, 58, 52, 74), 2.5f)) g.DrawPath(pen, path);
                }
                using (var brush = new SolidBrush(Color.FromArgb(255, 58, 52, 74)))
                    g.DrawString(text, font, brush, new RectangleF(x, y, w, h), center);
            }
        }

        // ---------- capas ----------

        private float Breath() { return (float)Math.Sin(pet.Time * (pet.Mood == Mood.Sleep ? 1.6 : 2.6)); }

        private void SetTransform(float dx, float dy, float angle, float cx, float cy)
        {
            transform.Dispose();
            transform = new Matrix();
            transform.Translate(dx, dy);
            if (angle != 0) transform.RotateAt(angle, P(cx, cy));
        }

        private void Shape(GraphicsPath p, Color fill, float outline, bool sticker)
        {
            p.Transform(transform);
            layers.Add(new Layer { Path = p, Fill = fill, Outline = outline, Sticker = sticker });
        }

        private void Tube(GraphicsPath p, Color color, float width)
        {
            p.Transform(transform);
            layers.Add(new Layer { Path = p, Fill = color, Tube = width, Outline = 4, Sticker = true });
        }

        private void Ellipse(float cx, float cy, float rx, float ry, Color fill, float outline)
        {
            var p = new GraphicsPath();
            p.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
            Shape(p, fill, outline, outline >= 4);
        }

        private void Quad(PointF[] points, Color fill, float tension, float outline, bool sticker)
        {
            var p = new GraphicsPath();
            p.AddClosedCurve(points, tension);
            Shape(p, fill, outline, sticker);
        }

        private void Line(float x0, float y0, float x1, float y1, Color color, float width)
        {
            var p = new GraphicsPath();
            p.AddLine(x0, y0, x1, y1);
            Stroke(p, color, width);
        }

        private void Stripe(float x0, float y0, float x1, float y1) { Line(x0, y0, x1, y1, coat.Dark, 7); }

        private void Arc(float x, float y, float w, float h, float start, float sweep, Color color, float width)
        {
            var p = new GraphicsPath();
            p.AddArc(x, y, w, h, start, sweep);
            Stroke(p, color, width);
        }

        private void Stroke(GraphicsPath p, Color color, float width)
        {
            p.Transform(transform);
            layers.Add(new Layer { Path = p, Fill = color, Tube = width });
        }

        private void Flush(Graphics g)
        {
            using (var white = RoundPen(Color.White, 1))
                foreach (Layer l in layers)
                    if (l.Sticker) { white.Width = l.Tube + l.Outline + 9; g.DrawPath(white, l.Path); }

            foreach (Layer l in layers)
            {
                if (l.Tube > 0)
                {
                    if (l.Outline > 0) using (var pen = RoundPen(coat.Line, l.Tube + l.Outline)) g.DrawPath(pen, l.Path);
                    using (var pen = RoundPen(l.Fill, Math.Max(1, l.Tube - l.Outline))) g.DrawPath(pen, l.Path);
                }
                else
                {
                    using (var brush = new SolidBrush(l.Fill)) g.FillPath(brush, l.Path);
                    if (l.Outline > 0) using (var pen = RoundPen(coat.Line, l.Outline)) g.DrawPath(pen, l.Path);
                }
                l.Path.Dispose();
            }
            layers.Clear();
        }

        private static Pen RoundPen(Color c, float width)
        {
            return new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        private static PointF P(float x, float y) { return new PointF(x, y); }

        private static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        private static Color Hue(float degrees)
        {
            double h = degrees * Math.PI / 180;
            return Color.FromArgb(255, (int)(165 + 85 * Math.Cos(h)), (int)(165 + 85 * Math.Cos(h - 2.094)), (int)(165 + 85 * Math.Cos(h + 2.094)));
        }
    }
}
