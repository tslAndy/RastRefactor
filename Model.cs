using System.Numerics;

class Model
{
    public Vector3[] vertices, normals;
    public Vector2[] uvs;
    public Point[] points;

    private Model(Vector3[] vertices, Vector3[] normals, Vector2[] uvs, Point[] points)
    {
        this.vertices = vertices;
        this.normals = normals;
        this.uvs = uvs;
        this.points = points;
    }

    public (Vector3, Vector3) CalculateAABB()
    {
        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vert = vertices[i];
            min = Vector3.Min(min, vert);
            max = Vector3.Max(max, vert);
        }
        return (min, max);
    }

    public static Model Load(string path)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Point> points = new List<Point>();

        foreach (string str in File.ReadLines(path))
        {
            string[] tokens = str.Split(' ');

            if (tokens.Length == 0)
                continue;

            if (tokens[0] == "v")
            {
                vertices.Add(new Vector3(
                    float.Parse(tokens[1]),
                    float.Parse(tokens[2]),
                    float.Parse(tokens[3])
                ));
            }
            else if (tokens[0] == "vn")
            {
                normals.Add(new Vector3(
                    float.Parse(tokens[1]),
                    float.Parse(tokens[2]),
                    float.Parse(tokens[3])
                ));

            }
            else if (tokens[0] == "vt")
            {
                uvs.Add(new Vector2(
                    float.Parse(tokens[1]),
                    float.Parse(tokens[2])
                ));
            }
            else if (tokens[0] == "f")
            {
                string[] point_a = tokens[1].Split('/');
                string[] point_b = tokens[2].Split('/');
                string[] point_c = tokens[3].Split('/');

                points.Add(new Point(int.Parse(point_a[0]) - 1, int.Parse(point_a[1]) - 1, int.Parse(point_a[2]) - 1));
                points.Add(new Point(int.Parse(point_b[0]) - 1, int.Parse(point_b[1]) - 1, int.Parse(point_b[2]) - 1));
                points.Add(new Point(int.Parse(point_c[0]) - 1, int.Parse(point_c[1]) - 1, int.Parse(point_c[2]) - 1));
            }
        }

        return new Model(vertices.ToArray(), normals.ToArray(), uvs.ToArray(), points.ToArray());
    }
}

