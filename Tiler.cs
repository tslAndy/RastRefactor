using System.Numerics;

class Tiler
{
    public int width, height;

    private int[] tiles;
    private List<Fragment>[] levels;

    public Tiler(int width, int height, int levelsCount)
    {
        this.width = width;
        this.height = height;
        this.tiles = new int[width * height];
        this.levels = new List<Fragment>[levelsCount];

        for (int i = 0; i < levels.Length; i++)
            levels[i] = new List<Fragment>();
    }

    public void Reset()
    {
        Array.Fill(tiles, 0);
        for (int i = 0; i < levels.Length; i++)
            levels[i].Clear();
    }

    public int levelsCount => levels.Length;
    public IReadOnlyList<Fragment> GetLevel(int level) => levels[level];

    public void AddTrig(Fragment a, Fragment b, Fragment c)
    {
        // levels[0].Add(a);
        // levels[0].Add(b);
        // levels[0].Add(c);
        //
        // return;

        Vector2 posA = new Vector2(a.fragClip.X * width, a.fragClip.Y * height);
        Vector2 posB = new Vector2(b.fragClip.X * width, b.fragClip.Y * height);
        Vector2 posC = new Vector2(c.fragClip.X * width, c.fragClip.Y * height);

        Vector2 min = Vector2.Min(Vector2.Min(posA, posB), posC);
        Vector2 max = Vector2.Max(Vector2.Max(posA, posB), posC);

        int sx = Math.Clamp((int)Math.Floor(min.X), 0, width - 1);
        int ex = Math.Clamp((int)MathF.Ceiling(max.X), 0, width);
        int sy = Math.Clamp((int)Math.Floor(min.Y), 0, height - 1);
        int ey = Math.Clamp((int)MathF.Ceiling(max.Y), 0, height);

        int ind = -1;
        for (int y = sy; y < ey; y++)
        {
            for (int x = sx; x < ex; x++)
            {
                int i = y * width + x;
                int cur = tiles[i]++;
                ind = Math.Max(ind, cur);
            }
        }

        if (ind < 0)
            return;

        ind = Math.Min(ind, levels.Length - 1);
        levels[ind].Add(a);
        levels[ind].Add(b);
        levels[ind].Add(c);
    }
}
