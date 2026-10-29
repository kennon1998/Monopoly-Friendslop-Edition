// Synthesizes the board game's small sound effects as 16-bit mono WAV files.
const int Rate = 44100;
var outDir = args[0];
var rng = new Random(1935);

float Noise() => (float)(rng.NextDouble() * 2 - 1);

// A wooden "tock": a few damped partials plus a very short noise tick.
float[] Knock(float seconds, float[] freqs, float[] amps, float decay, float noiseAmp, float noiseDecay)
{
    var s = new float[(int)(seconds * Rate)];
    for (int i = 0; i < s.Length; i++)
    {
        float t = i / (float)Rate, v = 0;
        for (int k = 0; k < freqs.Length; k++) v += amps[k] * MathF.Sin(2 * MathF.PI * freqs[k] * t) * MathF.Exp(-t / (decay * (1f - 0.15f * k)));
        v += noiseAmp * Noise() * MathF.Exp(-t / noiseDecay);
        s[i] = v;
    }
    return s;
}

void Mix(float[] into, float[] add, int at, float gain)
{
    for (int i = 0; i < add.Length && at + i < into.Length; i++) if (at + i >= 0) into[at + i] += add[i] * gain;
}

// Gentle one-pole low-pass to take the edge off noise.
float[] LowPass(float[] s, float cutoff)
{
    float a = 1f - MathF.Exp(-2 * MathF.PI * cutoff / Rate), y = 0;
    var o = new float[s.Length];
    for (int i = 0; i < s.Length; i++) { y += a * (s[i] - y); o[i] = y; }
    return o;
}

float[] Normalize(float[] s, float peak)
{
    float max = s.Max(MathF.Abs);
    if (max > 0) for (int i = 0; i < s.Length; i++) s[i] *= peak / max;
    // 4 ms fade at both ends so nothing clicks.
    int f = Rate / 250;
    for (int i = 0; i < f && i < s.Length; i++) { s[i] *= i / (float)f; s[^(i + 1)] *= i / (float)f; }
    return s;
}

void Write(string name, float[] s)
{
    using var w = new BinaryWriter(File.Create(Path.Combine(outDir, name + ".wav")));
    int bytes = s.Length * 2;
    w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8);
    w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
    w.Write("data"u8); w.Write(bytes);
    foreach (var v in s) w.Write((short)Math.Clamp(v * 32767f, -32768f, 32767f));
    Console.WriteLine($"{name}.wav  {s.Length / (float)Rate:0.00}s");
}

float[] DieClack(float pitch) => Knock(0.09f, new[] { 1750f * pitch, 2900f * pitch, 4600f * pitch }, new[] { 0.6f, 0.35f, 0.15f }, 0.012f, 0.55f, 0.003f);

// Dice bounce: one crisp clack, the second die a hair later and a little different.
var bounce = new float[(int)(0.12f * Rate)];
Mix(bounce, DieClack(1.0f), 0, 1f);
Mix(bounce, DieClack(1.13f), (int)(0.011f * Rate), 0.7f);
Write("dice_bounce", Normalize(bounce, 0.8f));

// Dice shake: two dice rattling in a hand, a seamless 1.2 s loop of irregular soft clicks.
var shake = new float[(int)(1.2f * Rate)];
for (float t = 0.01f; t < 1.15f; t += 0.035f + (float)rng.NextDouble() * 0.05f)
    Mix(shake, DieClack(0.8f + (float)rng.NextDouble() * 0.5f), (int)(t * Rate), 0.35f + (float)rng.NextDouble() * 0.45f);
Write("dice_shake", Normalize(LowPass(shake, 6000f), 0.45f));

// Dice throw: a short soft whoosh of filtered noise swelling and fading.
var whoosh = new float[(int)(0.28f * Rate)];
for (int i = 0; i < whoosh.Length; i++)
{
    float t = i / (float)whoosh.Length;
    whoosh[i] = Noise() * MathF.Sin(MathF.PI * t) * MathF.Sin(MathF.PI * t);
}
Write("dice_throw", Normalize(LowPass(LowPass(whoosh, 1800f), 2500f), 0.35f));

// Token step: a quiet felt-on-cardboard tap.
Write("token_step", Normalize(LowPass(Knock(0.07f, new[] { 820f, 1500f }, new[] { 0.7f, 0.25f }, 0.012f, 0.25f, 0.002f), 4000f), 0.32f));

// Token land: the piece settling, a soft low thud with a tiny tap on top.
var land = Knock(0.16f, new[] { 190f, 380f, 900f }, new[] { 0.8f, 0.35f, 0.12f }, 0.035f, 0.18f, 0.003f);
Write("token_land", Normalize(LowPass(land, 3000f), 0.42f));

// Jail siren: a police wail, two rising and falling sweeps of a bright buzzy tone, with a touch of speaker grit.
var siren = new float[(int)(2.4f * Rate)];
float sirenPhase = 0;
for (int i = 0; i < siren.Length; i++)
{
    float t = i / (float)Rate;
    float sweep = 0.5f - 0.5f * MathF.Cos(2 * MathF.PI * t / 1.2f);
    float f = 620f + 760f * sweep;
    sirenPhase += 2 * MathF.PI * f / Rate;
    float v = MathF.Sin(sirenPhase) + 0.45f * MathF.Sin(2 * sirenPhase) + 0.25f * MathF.Sin(3 * sirenPhase) + 0.12f * MathF.Sin(5 * sirenPhase);
    float env = MathF.Min(1f, t / 0.08f) * MathF.Min(1f, (2.4f - t) / 0.35f);
    siren[i] = MathF.Tanh(v * 1.4f) * env + 0.02f * Noise() * env;
}
Write("jail_siren", Normalize(LowPass(siren, 5500f), 0.55f));

// Jail cage: the big cell landing, a heavy metal clang with a ringing, slightly out-of-tune tail.
var clang = Knock(1.3f, new[] { 180f, 412f, 655f, 1127f, 1790f }, new[] { 0.9f, 0.6f, 0.45f, 0.3f, 0.18f }, 0.32f, 0.5f, 0.01f);
Write("jail_cage", Normalize(LowPass(clang, 6500f), 0.6f));
