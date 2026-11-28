using UnityEngine;

namespace Jelly
{
    public struct HiveDef
    {
        public float x, z; public bool big; public int owner, n;
        public HiveDef(float x, float z, bool big, int owner, int n) { this.x = x; this.z = z; this.big = big; this.owner = owner; this.n = n; }
    }

    /// Hand-made island layouts. owner: -1 grey, 0 you (blue), 1 red, 2 yellow, 3 purple.
    public static class Levels
    {
        const int N = -1, P = 0, R = 1, Y = 2, U = 3;
        static HiveDef S(float x, float z, int o, int n) => new HiveDef(x, z, false, o, n);
        static HiveDef B(float x, float z, int o, int n) => new HiveDef(x, z, true, o, n);

        public static readonly string[] Names = { "First Swim", "Two Shores", "Crossfire", "Island Chain", "Three Crowns", "Hold the Middle", "Archipelago", "Twin Giants" };

        public static readonly HiveDef[][] All =
        {
            new[] { B(0, -5.0f, P, 12), S(-2.4f, -1.9f, N, 5), S(2.4f, -1.5f, N, 7), B(0, 1.5f, N, 10), S(0, 4.9f, R, 6) },
            new[] { S(-2.3f, -5f, P, 12), S(2.4f, -4.4f, N, 4), S(-2.6f, -1.2f, N, 8), B(1.6f, -0.6f, N, 14), S(-1.4f, 2.4f, N, 6), S(2.6f, 3.0f, N, 8), B(-0.4f, 5.1f, R, 10) },
            new[] { B(0, -5.2f, P, 14), S(-2.8f, -3.0f, N, 5), S(2.8f, -3.0f, N, 5), B(0, -0.5f, N, 16), S(-3f, 1.6f, N, 6), S(3f, 1.6f, N, 6), S(-2.3f, 4.9f, R, 10), S(2.3f, 4.9f, Y, 10) },
            new[] { S(2.6f, -5.2f, P, 12), S(-0.4f, -4.5f, N, 6), S(-3f, -2.3f, N, 9), S(1.7f, -2.2f, N, 6), B(-0.9f, 0.3f, N, 18), S(2.8f, 0.9f, N, 7), S(-3f, 2.9f, N, 5), S(0.9f, 3.0f, N, 8), B(-2.1f, 5.3f, R, 14), S(2.8f, 4.8f, Y, 10) },
            new[] { B(0, -5.3f, P, 14), S(-2.8f, -3.7f, N, 6), S(2.8f, -3.7f, N, 6), S(-1.4f, -1.3f, N, 8), S(1.4f, -1.3f, N, 8), B(0, 1.3f, N, 20), S(-3.2f, 1.3f, N, 5), S(3.2f, 1.3f, N, 5), S(-3.1f, 4.4f, R, 12), S(0, 5.3f, Y, 12), S(3.1f, 4.4f, U, 12) },
            new[] { S(-3f, -5.2f, P, 12), S(3f, -5.2f, P, 8), S(0, -3.4f, N, 10), S(-3f, -1.8f, N, 6), S(3f, -1.8f, N, 6), B(0, 0.2f, R, 20), S(-3f, 1.8f, N, 6), S(3f, 1.8f, N, 6), S(0, 3.2f, N, 9), S(-2.4f, 5.3f, Y, 14), S(2.4f, 5.3f, U, 14) },
            new[] { B(0, -5.4f, P, 16), S(-3f, -4.6f, N, 5), S(3f, -4.6f, N, 5), S(-1.5f, -2.6f, N, 8), S(1.5f, -2.6f, N, 8), S(-3.4f, -0.6f, N, 10), S(3.4f, -0.6f, N, 10), B(0, -0.3f, N, 22), S(-1.7f, 2f, N, 8), S(1.7f, 2f, N, 8), S(-3.3f, 4.2f, R, 14), S(3.3f, 4.2f, Y, 14), B(0, 5.3f, U, 16) },
            new[] { S(-1.6f, -5.3f, P, 12), S(1.6f, -5.3f, P, 12), S(-3.3f, -3f, N, 7), S(3.3f, -3f, N, 7), B(0, -2.8f, N, 24), S(-1.8f, -0.4f, N, 9), S(1.8f, -0.4f, N, 9), S(-3.4f, 1.6f, N, 8), S(3.4f, 1.6f, N, 8), B(0, 2.0f, N, 24), S(-2.2f, 4.7f, R, 16), S(2.2f, 4.7f, Y, 16) },
        };

        public static HiveDef[] Get(int level, out string name)
        {
            int k = level % All.Length, loop = level / All.Length;
            name = Names[k] + (loop > 0 ? " +" + loop : "");
            var src = All[k];
            var o = new HiveDef[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var d = src[i];
                if (loop % 2 == 1) d.x = -d.x;
                if (d.owner > 0) d.n += loop * 5;
                o[i] = d;
            }
            return o;
        }
    }
}
