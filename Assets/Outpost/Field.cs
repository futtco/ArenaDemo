using UnityEngine;
using System.Collections.Generic;

// One reverse breadth-first traversal serves every pursuer.
public sealed class Field
{
    public const int W = 48, H = 36, N = W * H;
    public readonly bool[] wall = new bool[N];
    public readonly List<int> floor = new List<int>();
    readonly int[] next = new int[N], queue = new int[N];
    readonly int[] offsets = { 1, -1, W, -W };
    int goal = -1;
    public static Vector2 Point(int i) => new Vector2(i % W - W / 2, i / W - H / 2);
    public static int Cell(Vector2 p) => Mathf.FloorToInt(p.x + .5f) + W / 2 + (Mathf.FloorToInt(p.y + .5f) + H / 2) * W;
    public Field()
    {
        for (int i = 0; i < N; i++)
        {
            Vector2 p = Point(i);
            int x = (int)p.x, y = (int)p.y;
            if (x < 0)
            {
                x = -x;
                y = -y;
            }
            wall[i] = i % W == 0 || i % W == W - 1 || i < W || i >= N - W ||
                x == 5 && y >= 1 && y <= 5 || x >= 6 && x <= 8 && y == 5 ||
                x == 8 && y >= -6 && y <= -3 || x >= 9 && x <= 12 && y == -6 ||
                x == 14 && y >= 0 && y <= 8 || x == 17 && y >= -2 && y <= 6 ||
                x >= 2 && x <= 9 && y == 11 || x >= 12 && x <= 18 && y == -12 ||
                x == 2 && y >= -10 && y <= -8 || x == 20 && Mathf.Abs(y) == 9;
            if (!wall[i])
                floor.Add(i);
        }
    }
    public bool Clear(Vector2 p, float r) => !wall[Cell(p + new Vector2(r, r))] && !wall[Cell(p - new Vector2(r, r))] &&
        !wall[Cell(p + new Vector2(r, -r))] && !wall[Cell(p + new Vector2(-r, r))];
    public Vector2 Slide(Vector2 p, Vector2 d, float r)
    {
        if (Clear(p + new Vector2(d.x, 0), r))
            p.x += d.x;
        if (Clear(p + new Vector2(0, d.y), r))
            p.y += d.y;
        return p;
    }
    public bool Sight(Vector2 a, Vector2 b, float r = .1f)
    {
        int n = Mathf.CeilToInt((a - b).magnitude * 5);
        for (int j = 1; j < n; j++)
            if (!Clear(Vector2.Lerp(a, b, (float)j / n), r))
                return false;
        return true;
    }
    public void Route(Vector2 target)
    {
        int start = Cell(target);
        if (start == goal)
            return;
        goal = start;
        System.Array.Fill(next, -1);
        next[start] = start;
        queue[0] = start;
        int count = 1;
        for (int i = 0; i < count; i++)
            foreach (int d in offsets)
            {
                int k = queue[i] + d;
                if (!wall[k] && next[k] < 0)
                {
                    next[k] = queue[i];
                    queue[count++] = k;
                }
            }
    }
    public Vector2 Steer(Vector2 p, Vector2 target)
    {
        int i = Cell(p), k = next[i];
        if (k < 0 || k == goal && Sight(p, target, .29f))
            return (target - p).normalized;
        for (int n = 0; n < 3 && k != goal; n++)
        {
            int j = next[k];
            if (!Sight(p, Point(j), .32f))
                break;
            k = j;
        }
        return (Point(k) - p).normalized;
    }
}
