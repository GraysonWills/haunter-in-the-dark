using System;
using System.IO;

namespace Haunter.Editor
{
    /// <summary>An original short score, rendered to PCM WAVs at edit time.</summary>
    static class OrchestralScore
    {
        static readonly string[] Tracks =
        {
            "ScoreFear", "ScoreRelief", "ScoreReturn", "ScoreDoor", "ScoreEscape", "Stillroom"
        };
        static readonly double[] Durations = { 6.4, 3.3, 3.2, 2.4, 3.8, 9.0 };
        const double Tau = 2 * Math.PI;

        internal static bool EnsureAssets(string folder, int sampleRate, Action<string, float[], int> writeWave)
        {
            bool created = false;
            for (int i = 0; i < Tracks.Length; i++)
            {
                string path = Path.Combine(folder, Tracks[i] + ".wav");
                if (File.Exists(path)) continue;
                Directory.CreateDirectory(folder);
                writeWave(path, Compose(i, sampleRate), sampleRate);
                created = true;
            }
            return created;
        }

        static float[] Compose(int track, int rate)
        {
            double seconds = Durations[track];
            var mix = new float[(int)(seconds * rate)];
            switch (track)
            {
                case 0:
                    // D and A-flat underneath a tight high-string semitone.
                    Bow(mix, rate, 38, 0, 6.4, .37, true);
                    Bow(mix, rate, 44, .08, 6.32, .30, true);
                    Bow(mix, rate, 50, .38, 5.9, .32, true);
                    Bow(mix, rate, 61, .19, 5.95, .21, true);
                    Bow(mix, rate, 62, .42, 5.64, .23, true);
                    Horn(mix, rate, 46, .58, 3.94, .22);
                    Drum(mix, rate, .25, .26);
                    Drum(mix, rate, 2.65, .19);
                    Drum(mix, rate, 4.5, .19);
                    break;
                case 1:
                    // A soft exhale, crossing from an unresolved upper voice to D minor.
                    Bow(mix, rate, 50, .03, 3.24, .32);
                    Bow(mix, rate, 57, .06, 3.18, .24);
                    Bow(mix, rate, 64, .13, 1.21, .18);
                    Bow(mix, rate, 65, .82, 2.38, .32);
                    Bow(mix, rate, 69, 1.30, 1.88, .17);
                    Horn(mix, rate, 45, .33, 2.76, .16);
                    Pluck(mix, rate, 74, 1.6, .16);
                    break;
                case 2:
                    // A lower, articulated descending figure against a dark held fifth.
                    Bow(mix, rate, 38, .04, 3.15, .28);
                    Bow(mix, rate, 45, .28, 2.84, .21);
                    Pluck(mix, rate, 62, .03, .34);
                    Pluck(mix, rate, 60, .58, .33);
                    Pluck(mix, rate, 58, 1.14, .33);
                    Pluck(mix, rate, 57, 1.79, .28);
                    Horn(mix, rate, 45, 1.02, 2.08, .18);
                    break;
                case 3:
                    // Two short, bowed and plucked notes settle on the door anchor.
                    Horn(mix, rate, 50, .05, 2.26, .26);
                    Bow(mix, rate, 57, .17, 2.13, .25);
                    Bow(mix, rate, 62, .33, 1.96, .22);
                    Pluck(mix, rate, 69, .16, .27);
                    Pluck(mix, rate, 62, .67, .27);
                    break;
                case 4:
                    Bow(mix, rate, 50, .05, 3.71, .32);
                    Bow(mix, rate, 57, .26, 3.47, .26);
                    Bow(mix, rate, 65, .59, 3.08, .25);
                    Bow(mix, rate, 69, .84, 2.84, .20);
                    Horn(mix, rate, 38, .28, 3.40, .21);
                    break;
                default:
                    RoomTone(mix, rate);
                    break;
            }

            // Preserve dynamic detail while leaving headroom for positional effects.
            double peak = 0;
            for (int i = 0; i < mix.Length; i++)
            {
                double time = (double)i / rate;
                mix[i] *= (float)Math.Min(Smooth(time / .06), Smooth((seconds - time) / .09));
                peak = Math.Max(peak, Math.Abs(mix[i]));
            }
            if (peak <= 0) return mix;
            float gain = (float)((track == 5 ? .27 : track == 0 ? .78 : .68) / peak);
            for (int i = 0; i < mix.Length; i++) mix[i] *= gain;
            return mix;
        }

        static void Bow(float[] mix, int rate, int note, double start, double length, double gain, bool shaken = false)
        {
            int first = (int)(start * rate), limit = Math.Min(mix.Length, first + (int)(length * rate));
            double frequency = Pitch(note), phase = note * .28;
            for (int i = first; i < limit; i++)
            {
                double t = (double)(i - first) / rate;
                double envelope = Smooth(t / (shaken ? .72 : .43)) * Smooth((length - t) / (shaken ? .20 : .58));
                double w = Tau * frequency * t + .113 * Math.Sin(Tau * 5.25 * t + phase);
                double partials = Math.Sin(w) + .46 * Math.Sin(2 * w + .2) + .26 * Math.Sin(3 * w)
                    + .12 * Math.Sin(4 * w + .7) + .08 * Math.Sin(5 * w) + .038 * Math.Sin(7 * w);
                double section = .37 * Math.Sin(w * 1.0025 + phase) + .21 * Math.Sin(2 * w * .997 + phase);
                double tremolo = shaken ? .74 + .26 * Math.Sin(Tau * 8.2 * t + phase) : .95 + .05 * Math.Sin(Tau * 2.1 * t + phase);
                mix[i] += (float)(gain * envelope * tremolo * (partials + section));
            }
        }

        static void Horn(float[] mix, int rate, int note, double start, double length, double gain)
        {
            int first = (int)(start * rate), limit = Math.Min(mix.Length, first + (int)(length * rate));
            double frequency = Pitch(note);
            for (int i = first; i < limit; i++)
            {
                double t = (double)(i - first) / rate;
                double w = Tau * frequency * t + .051 * Math.Sin(Tau * 4.75 * t);
                double tone = Math.Sin(w) + .36 * Math.Sin(2 * w) + .19 * Math.Sin(3 * w) + .09 * Math.Sin(5 * w);
                mix[i] += (float)(gain * Smooth(t / .52) * Smooth((length - t) / .48) * tone);
            }
        }

        static void Pluck(float[] mix, int rate, int note, double start, double gain)
        {
            int first = (int)(start * rate), limit = Math.Min(mix.Length, first + (int)(1.25 * rate));
            double frequency = Pitch(note);
            for (int i = first; i < limit; i++)
            {
                double t = (double)(i - first) / rate, w = Tau * frequency * t;
                double tone = Math.Sin(w) + .52 * Math.Sin(2 * w) + .23 * Math.Sin(3 * w + .2);
                mix[i] += (float)(gain * Smooth(t / .012) * Math.Exp(-t * 6.2) * tone);
            }
        }

        static void Drum(float[] mix, int rate, double start, double gain)
        {
            int first = (int)(start * rate), limit = Math.Min(mix.Length, first + (int)(1.2 * rate));
            for (int i = first; i < limit; i++)
            {
                double t = (double)(i - first) / rate;
                double w = Tau * (47 * t + .25 * (1 - Math.Exp(-t * 25)));
                double tone = Math.Sin(w) + .28 * Math.Sin(1.58 * w) + .16 * Math.Sin(2.14 * w);
                mix[i] += (float)(gain * Smooth(t / .035) * Math.Exp(-t * 4.5) * tone);
            }
        }

        static void RoomTone(float[] mix, int rate)
        {
            var random = new Random(424);
            double air = 0;
            for (int i = 0; i < mix.Length; i++)
            {
                double t = (double)i / rate;
                air += (random.NextDouble() * 2 - 1 - air) * .023;
                double breath = .72 + .22 * Math.Sin(Tau * t / 9);
                double brass = .057 * Math.Sin(Tau * 36.2 * t) + .031 * Math.Sin(Tau * 73.1 * t);
                mix[i] = (float)(breath * (brass + air * .38));
            }
        }

        static double Pitch(int note) => 440 * Math.Pow(2, (note - 69) / 12.0);

        static double Smooth(double value)
        {
            double t = Math.Max(0, Math.Min(1, value));
            return t * t * (3 - 2 * t);
        }
    }
}
