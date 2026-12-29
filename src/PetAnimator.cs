using System;
using System.Collections.Generic;

namespace Teclapatas
{
    internal enum Mood { Idle, Typing, Fast, Happy, Sleep }
    internal enum ParticleKind { Heart, Zzz, Sweat, Star }

    internal sealed class Particle
    {
        public ParticleKind Kind;
        public float X, Y, VX, VY, Age, Life;
    }

    internal sealed class Paw
    {
        public float Lift;          // 0 = sobre la tecla, 1 = arriba
        public float X;             // -1..1 dentro de su mitad del teclado
        public float TargetX;
        public float HoldFor;       // tiempo que le queda abajo tras golpear
        public float HopLeft;       // > 0: rebote para repetir golpe con la misma pata
        public float HopTime;
    }

    /// <summary>Convierte pulsaciones en movimiento. No sabe nada de ventanas ni de dibujo.</summary>
    internal sealed class PetAnimator   // "Right" es la pata del raton; en modo zurdo, PetWindow intercambia los lados
    {
        public const int KeyCount = 35;             // 3 filas de 10 + fila inferior de 5
        private const float FastRate = 7f;          // teclas por segundo (unas 85 palabras por minuto)
        private const float SleepAfter = 90f;
        private const float RateWindow = 1.2f;
        private const float MouseRest = 3f;         // sin usar el raton, la pata vuelve al teclado
        private const float MouseBusy = 0.35f;      // con el raton en uso, la otra pata atiende todo el teclado

        public readonly Paw Left = new Paw(), Right = new Paw();
        public readonly float[] KeyGlow = new float[KeyCount];
        public readonly List<Particle> Particles = new List<Particle>();
        public float Time, Rate, HeadY, HeadTilt, EarSwing, Blink, LookX, LookY, TailSpeed, TailPhase;
        public Mood Mood = Mood.Idle;
        public string Bubble;
        public float TiltSide = -1;                 // -1 si el dibujo se voltea (diestra), 1 si no (zurda)

        /// <summary>0 = pata derecha en el teclado, 1 = sobre el raton.</summary>
        public float Grip;
        public float MouseX, MouseY, ButtonLeft, ButtonRight, ButtonWheel;
        private bool onMouse, holdLeft, holdRight;
        private float sinceMouse = 10f, nudge;

        /// <summary>0 = mando guardado, 1 = en las dos patas.</summary>
        public float Hold;
        public PadHand PadLeft, PadRight;           // ya suavizado, listo para dibujar
        public float TapLeft, TapRight, PadGlow;
        public int PadFace;
        private const float PadRest = 45f;          // en una cinematica no lo suelta enseguida
        private const float PadBusy = 0.35f;        // hay programas que convierten el mando en teclas: esas no cuentan
        private bool onPad, padSeen;

        /// <summary>Que tan intensa esta la partida: sube con cada boton, y mas si son varios a la vez.</summary>
        public float Heat;
        public int Grimace;                         // cara de tension: 0 grito, 1 dientes apretados, 2 ojos cerrados con fuerza
        private bool intense;
        private float nextGrimace;

        /// <summary>Baterias para dibujar; -1 = no mostrar.</summary>
        public BatteryLevels Battery = BatteryLevels.None;
        private PadState pad;
        private float sincePad = 10f, sincePadMove = 10f, sincePress = 10f;

        private readonly Random random;
        private float headV, tiltV, earV, sinceKey = 10f, nextBlink = 2f, happyLeft, bubbleLeft, spawnIn;

        public PetAnimator(int seed) { random = new Random(seed); }

        /// <summary>True si conviene dibujar a toda velocidad; si no, basta con pocos cuadros.</summary>
        public bool Busy { get { return sinceKey < 1.5f || sinceVoice < 0.6f || sincePad < 0.5f || Hold > 0.01f && Hold < 0.99f || sinceMouse < 0.5f || Grip > 0.01f && Grip < 0.99f || happyLeft > 0 || Particles.Count > 0 && Mood != Mood.Sleep; } }

        public void Key(bool left)
        {
            if (onPad)
            {
                if (sincePadMove < PadBusy) return;
                onPad = false;
            }
            sinceKey = 0;
            // Una tecla del lado derecho sin raton de por medio significa que esa mano ya volvio.
            if (onMouse && !left && sinceMouse > MouseBusy && !holdLeft && !holdRight) onMouse = false;
            if (onMouse) left = true;
            Rate += 1f / RateWindow;

            Paw paw = left ? Left : Right;
            paw.TargetX = (float)(random.NextDouble() * 2 - 1);
            if (paw.Lift > 0.35f) paw.Lift = 0;                 // venia de arriba: golpe inmediato
            else { paw.HopTime = Math.Min(0.11f, 0.7f / Math.Max(Rate, 1f)); paw.HopLeft = paw.HopTime; }
            paw.HoldFor = Math.Min(0.1f, 0.85f / Math.Max(Rate, 1f));
            paw.X = paw.TargetX;

            KeyGlow[KeyUnder(left, paw.X)] = 1f;
            headV += 60f;
            tiltV += left ? -28f : 28f;
            earV += left ? 90f : -90f;
        }

        public void MoveMouse(float dx, float dy)
        {
            // Un roce mientras se escribe no cuenta: hace falta un movimiento de verdad.
            nudge += Math.Abs(dx) + Math.Abs(dy);
            if (onPad && (sincePadMove < PadBusy || nudge < 40)) return;
            if (!onMouse && nudge < (sinceKey < 0.5f ? 40 : 6)) return;
            GrabMouse();
            MouseX = Math.Max(-1, Math.Min(1, MouseX + dx * 0.006f));
            MouseY = Math.Max(-1, Math.Min(1, MouseY + dy * 0.006f));
        }

        public void ClickMouse(int button, bool down)
        {
            if (onPad && sincePadMove < PadBusy) return;
            GrabMouse();
            if (button == 0) holdLeft = down;
            else if (button == 1) holdRight = down;
            if (!down) return;
            if (button == 0) ButtonLeft = 1; else if (button == 1) ButtonRight = 1; else ButtonWheel = 1;
            headV += 30f;
            earV -= 45f;
        }

        private void GrabMouse()
        {
            onMouse = true;
            onPad = false;
            sinceMouse = 0;
        }

        /// <summary>Que tan abierta esta la boca al hablar, de 0 a 1.</summary>
        public float Mouth;
        public bool Talking { get { return sinceVoice < 0.35f; } }
        private float mouthGoal, noise = 0.01f, loud = 0.12f, sinceVoice = 99f;

        /// <summary>Volumen del microfono. Aprende el ruido de fondo y que tan fuerte habla cada quien.</summary>
        public void Voice(float level, float dt)
        {
            noise += (level - noise) * Math.Min(1, dt * (level < noise ? 4f : 0.12f));
            float start = Math.Max(0.012f, noise * 2.2f);
            loud = Math.Max(start * 3, Math.Max(level, loud - loud * dt * 0.15f));
            mouthGoal = level <= start ? 0 : (float)Math.Sqrt(Math.Min(1, (level - start) / (loud * 0.8f - start)));
            if (mouthGoal > 0.15f) sinceVoice = 0;
        }

        public void Silence() { mouthGoal = 0; sinceVoice = 99f; }

        /// <summary>Estado del mando en cada lectura.</summary>
        public void Pad(PadState now)
        {
            PadState before = pad;
            pad = now;
            if (!padSeen) { padSeen = true; return; }       // la primera lectura solo sirve de referencia

            bool left = Pressed(before.Left, now.Left), right = Pressed(before.Right, now.Right);
            bool moved = Moved(before.Left, now.Left) || Moved(before.Right, now.Right);
            if (left || right || moved) sincePadMove = 0;
            if (left || right || moved || Tilted(now.Left) || Tilted(now.Right)) sincePad = 0;

            // Lo agarra solo si se usa el mando sin teclado ni raton.
            if (!onPad)
            {
                if (!left && !right && !moved || sinceKey < 0.6f || sinceMouse < 0.6f) return;
                onPad = true;
                onMouse = holdLeft = holdRight = false;
            }
            if (left) TapLeft = 1;
            if (right) TapRight = 1;
            if (!left && !right) return;

            int fresh = Count(now.Left.Buttons & ~before.Left.Buttons) + Count(now.Right.Buttons & ~before.Right.Buttons);
            int held = Count(now.Left.Buttons) + Count(now.Right.Buttons)
                     + (now.Left.Trigger > 0.4f ? 1 : 0) + (now.Right.Trigger > 0.4f ? 1 : 0);
            Heat = Math.Min(1.6f, Heat + 0.17f * Math.Max(1, fresh) + 0.1f * Math.Min(3, held - 1));
            sincePress = 0;
            Rate += 1f / RateWindow;
            PadGlow = 1;
            PadFace = now.Face;
            headV += 32f;
            tiltV += left ? -16f : 16f;
            earV += left ? 60f : -60f;
        }

        /// <summary>Muestra el mando un momento, para ver el color recien elegido.</summary>
        public void ShowPad() { showPad = 3.5f; }
        private float showPad;

        private static int Count(int bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        public void PadGone() { onPad = padSeen = false; }

        private static bool Pressed(PadHand a, PadHand b)
        {
            return (b.Buttons & ~a.Buttons) != 0 || a.Trigger < 0.4f && b.Trigger >= 0.4f;
        }

        private static bool Moved(PadHand a, PadHand b)
        {
            return Tilted(b) && Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) > 0.05f;
        }

        private static bool Tilted(PadHand h) { return Math.Abs(h.X) + Math.Abs(h.Y) > 0.25f || h.Trigger > 0.4f; }

        private void StepPad(float dt)
        {
            sincePad += dt;
            sincePadMove += dt;
            sincePress += dt;
            Heat *= (float)Math.Exp(-dt / 1.6f);
            bool was = intense;
            intense = onPad && Heat > (intense ? 0.45f : 0.8f);
            nextGrimace -= dt;
            if (intense && (!was || nextGrimace <= 0))
            {
                Grimace = was ? (Grimace + 1 + random.Next(2)) % 3 : random.Next(3);
                nextGrimace = 1.1f + (float)random.NextDouble() * 0.9f;
            }
            if (!intense) Grimace = 0;
            if (sincePad > PadRest) onPad = false;
            showPad = Math.Max(0, showPad - dt);
            if (sinceKey < 0.1f || sinceMouse < 0.1f && nudge > 40) showPad = 0;
            float goal = onPad || showPad > 0 ? 1 : 0;
            Hold += Math.Sign(goal - Hold) * Math.Min(dt * 5f, Math.Abs(goal - Hold));
            Follow(ref PadLeft, onPad ? pad.Left : new PadHand(), dt);
            Follow(ref PadRight, onPad ? pad.Right : new PadHand(), dt);
            TapLeft = Math.Max(0, TapLeft - dt * 7);
            TapRight = Math.Max(0, TapRight - dt * 7);
            PadGlow = Math.Max(0, PadGlow - dt * 3.5f);
        }

        private static void Follow(ref PadHand h, PadHand to, float dt)
        {
            float k = Math.Min(1, dt * 22);
            h.X += (to.X - h.X) * k;
            h.Y += (to.Y - h.Y) * k;
            h.Trigger += (to.Trigger - h.Trigger) * k;
        }

        /// <summary>
        /// Tecla del dibujo que se ilumina. Es al azar dentro de la mitad correcta, a proposito:
        /// asi nadie puede leer lo que escribes mirando la mascota (streaming, reuniones...).
        /// </summary>
        private int KeyUnder(bool left, float x)
        {
            int col = (int)Math.Round((left ? 2.0 : 7.0) + x * 1.6);
            return random.Next(1, 3) * 10 + Math.Max(0, Math.Min(9, col));
        }

        public void Pet()
        {
            happyLeft = 1.8f;
            sinceKey = Math.Min(sinceKey, 10f);
            for (int i = 0; i < 4; i++)
                Spawn(ParticleKind.Heart, 110 + 34 * i, 74 + random.Next(0, 16), random.Next(-12, 13), -34 - random.Next(0, 16), 1.4f);
        }

        public void Say(string text, float seconds) { Bubble = text; bubbleLeft = seconds; }

        public void Look(float x, float y) { targetLookX = x; targetLookY = y; }
        private float targetLookX, targetLookY;

        public void Step(float dt)
        {
            dt = Math.Min(dt, 0.1f);
            Time += dt;
            sinceKey += dt;
            sinceMouse += dt;
            StepMouse(dt);
            StepPad(dt);
            sinceVoice += dt;
            Mouth += (mouthGoal - Mouth) * Math.Min(1, dt * (mouthGoal > Mouth ? 28 : 16));
            happyLeft = Math.Max(0, happyLeft - dt);
            Rate *= (float)Math.Exp(-dt / RateWindow);
            if (bubbleLeft > 0) { bubbleLeft -= dt; if (bubbleLeft <= 0) Bubble = null; }

            Mood = happyLeft > 0 ? Mood.Happy
                 : Math.Min(Math.Min(sincePad, sinceVoice), Math.Min(sinceKey, sinceMouse)) > SleepAfter ? Mood.Sleep
                 : intense ? Mood.Fast
                 : (onPad ? sincePress : sinceKey) > 0.9f ? Mood.Idle
                 : Rate > FastRate && !onPad ? Mood.Fast : Mood.Typing;

            bool typing = sinceKey < 0.9f && !onPad;
            StepPaw(Left, typing, dt);
            StepPaw(Right, typing && !onMouse, dt);

            for (int i = 0; i < KeyGlow.Length; i++)
                KeyGlow[i] = Math.Max(0, KeyGlow[i] - dt * 5f);

            // Resortes: cada golpe sacude cabeza y orejas.
            Spring(ref HeadY, ref headV, Mood == Mood.Sleep ? 15f : 0f, 260f, 20f, dt);
            Spring(ref HeadTilt, ref tiltV, Mood == Mood.Sleep ? 5f : (PadLeft.X + PadRight.X) * TiltSide * 3f, 160f, 15f, dt);
            Spring(ref EarSwing, ref earV, 0f, 130f, 9f, dt);

            float wag = Mood == Mood.Happy ? 13f : Mood == Mood.Fast ? 9f : Mood == Mood.Typing ? 5f : Mood == Mood.Sleep ? 0.8f : 2.2f;
            TailSpeed += (wag - TailSpeed) * Math.Min(1, dt * 4);
            TailPhase += TailSpeed * dt;

            // Parpadeo
            nextBlink -= dt;
            Blink = nextBlink < 0.14f ? 1f - Math.Abs(nextBlink - 0.07f) / 0.07f : 0f;
            if (nextBlink <= 0) nextBlink = 2f + (float)random.NextDouble() * 3.5f;

            bool lookDown = typing && !onMouse;
            float lx = lookDown ? 0 : targetLookX, ly = lookDown ? 0.9f : targetLookY;
            if (onPad && sincePad < 4f)             // mira hacia donde mueves las palancas
            {
                lx = Math.Max(-1, Math.Min(1, pad.Left.X + pad.Right.X)) * 0.8f;
                ly = 0.25f + Math.Max(-1, Math.Min(1, pad.Left.Y + pad.Right.Y)) * 0.5f;
            }
            LookX += (lx - LookX) * Math.Min(1, dt * 9);
            LookY += (ly - LookY) * Math.Min(1, dt * 9);

            StepParticles(dt);
        }

        private void StepMouse(float dt)
        {
            nudge *= (float)Math.Exp(-dt * 6);
            if (sinceMouse > MouseRest && !holdLeft && !holdRight) onMouse = false;
            Grip += Math.Sign((onMouse ? 1 : 0) - Grip) * Math.Min(dt * 6.5f, Math.Abs((onMouse ? 1 : 0) - Grip));

            float back = (float)Math.Exp(-dt * (sinceMouse > 0.15f ? 3f : 0.8f));     // vuelve al centro de la alfombrilla
            MouseX *= back;
            MouseY *= back;
            ButtonLeft = holdLeft ? 1 : Math.Max(0, ButtonLeft - dt * 6);
            ButtonRight = holdRight ? 1 : Math.Max(0, ButtonRight - dt * 6);
            ButtonWheel = Math.Max(0, ButtonWheel - dt * 6);
        }

        private void StepPaw(Paw paw, bool typing, float dt)
        {
            if (paw.HopLeft > 0)
            {
                paw.HopLeft = Math.Max(0, paw.HopLeft - dt);
                paw.Lift = 0.55f * (float)Math.Sin(Math.PI * paw.HopLeft / paw.HopTime);
                return;
            }
            if (paw.HoldFor > 0) { paw.HoldFor -= dt; paw.Lift = 0; return; }

            float target = typing ? 1f : 0f;
            float speed = typing ? 14f + Rate * 1.6f : 9f;
            paw.Lift += (target - paw.Lift) * Math.Min(1, dt * speed);
            if (!typing) paw.X += (0 - paw.X) * Math.Min(1, dt * 5);
        }

        private void StepParticles(float dt)
        {
            spawnIn -= dt;
            if (spawnIn <= 0)
            {
                if (Mood == Mood.Sleep) { Spawn(ParticleKind.Zzz, 222, 78, 9, -15, 2.6f); spawnIn = 1.3f; }
                else if (Mood == Mood.Fast)
                {
                    bool l = random.Next(2) == 0;
                    Spawn(random.Next(3) == 0 ? ParticleKind.Sweat : ParticleKind.Star,
                        l ? 78 : 242, 100 + random.Next(0, 40), (l ? -1 : 1) * random.Next(20, 46), -random.Next(20, 55), 0.65f);
                    spawnIn = 0.14f;
                }
            }
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                Particle p = Particles[i];
                p.Age += dt;
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                if (p.Kind == ParticleKind.Sweat) p.VY += 190 * dt;
                if (p.Age >= p.Life) Particles.RemoveAt(i);
            }
        }

        private void Spawn(ParticleKind kind, float x, float y, float vx, float vy, float life)
        {
            Particles.Add(new Particle { Kind = kind, X = x, Y = y, VX = vx, VY = vy, Life = life });
        }

        private static void Spring(ref float pos, ref float vel, float target, float stiffness, float damping, float dt)
        {
            for (int i = 0; i < 4; i++)         // subpasos: estable aunque baje la tasa de cuadros
            {
                float h = dt / 4;
                vel += ((target - pos) * stiffness - vel * damping) * h;
                pos += vel * h;
            }
        }
    }
}
