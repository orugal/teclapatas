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

        /// <summary>0 = pata derecha en el teclado, 1 = sobre el raton.</summary>
        public float Grip;
        public float MouseX, MouseY, ButtonLeft, ButtonRight, ButtonWheel;
        private bool onMouse, holdLeft, holdRight;
        private float sinceMouse = 10f, nudge;

        private readonly Random random;
        private float headV, tiltV, earV, sinceKey = 10f, nextBlink = 2f, happyLeft, bubbleLeft, spawnIn;

        public PetAnimator(int seed) { random = new Random(seed); }

        /// <summary>True si conviene dibujar a toda velocidad; si no, basta con pocos cuadros.</summary>
        public bool Busy { get { return sinceKey < 1.5f || sinceMouse < 0.5f || Grip > 0.01f && Grip < 0.99f || happyLeft > 0 || Particles.Count > 0 && Mood != Mood.Sleep; } }

        public void Key(bool left)
        {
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
            if (!onMouse && nudge < (sinceKey < 0.5f ? 40 : 6)) return;
            GrabMouse();
            MouseX = Math.Max(-1, Math.Min(1, MouseX + dx * 0.006f));
            MouseY = Math.Max(-1, Math.Min(1, MouseY + dy * 0.006f));
        }

        public void ClickMouse(int button, bool down)
        {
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
            sinceMouse = 0;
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
            happyLeft = Math.Max(0, happyLeft - dt);
            Rate *= (float)Math.Exp(-dt / RateWindow);
            if (bubbleLeft > 0) { bubbleLeft -= dt; if (bubbleLeft <= 0) Bubble = null; }

            Mood = happyLeft > 0 ? Mood.Happy
                 : Math.Min(sinceKey, sinceMouse) > SleepAfter ? Mood.Sleep
                 : sinceKey > 0.9f ? Mood.Idle
                 : Rate > FastRate ? Mood.Fast : Mood.Typing;

            bool typing = sinceKey < 0.9f;
            StepPaw(Left, typing, dt);
            StepPaw(Right, typing && !onMouse, dt);

            for (int i = 0; i < KeyGlow.Length; i++)
                KeyGlow[i] = Math.Max(0, KeyGlow[i] - dt * 5f);

            // Resortes: cada golpe sacude cabeza y orejas.
            Spring(ref HeadY, ref headV, Mood == Mood.Sleep ? 15f : 0f, 260f, 20f, dt);
            Spring(ref HeadTilt, ref tiltV, Mood == Mood.Sleep ? 5f : 0f, 160f, 15f, dt);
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
