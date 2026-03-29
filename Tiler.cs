using System.Numerics;

class Tiler<T>
{
    public int width, height;

    private int[] _tiles;
    private List<T>[] _levels;
    private GetPos _getPos;

    public delegate Vector2 GetPos(in T frag);

    public Tiler(int width, int height, int levelsCount, GetPos getPos)
    {
        this.width = width;
        this.height = height;
        this._tiles = new int[width * height];
        this._levels = new List<T>[levelsCount];
        this._getPos = getPos;

        for (int i = 0; i < _levels.Length; i++)
            _levels[i] = new List<T>();
    }

    public void Reset()
    {
        Array.Fill(_tiles, 0);
        for (int i = 0; i < _levels.Length; i++)
            _levels[i].Clear();
    }

    public int levelsCount => _levels.Length;
    public IReadOnlyList<T> GetLevel(int level) => _levels[level];

    public void AddTrig(T a, T b, T c)
    {
        Vector2 posA = _getPos(in a) * new Vector2(width, height);
        Vector2 posB = _getPos(in b) * new Vector2(width, height);
        Vector2 posC = _getPos(in c) * new Vector2(width, height);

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
                int cur = _tiles[i]++;
                ind = Math.Max(ind, cur);
            }
        }

        if (ind < 0)
            return;

        ind = Math.Min(ind, _levels.Length - 1);
        _levels[ind].Add(a);
        _levels[ind].Add(b);
        _levels[ind].Add(c);
    }
}
