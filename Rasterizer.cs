using System.Numerics;
using Raylib_cs;

class Rasterizer
{
    public Color[] pixels;
    public List<GameObj> gameObjs;
    public int scrWidth, scrHeight;

    private float[] _zbuf;

    private readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");

    public Rasterizer(int scrWidth, int scrHeight)
    {
        this.scrWidth = scrWidth;
        this.scrHeight = scrHeight;
        this.gameObjs = new List<GameObj>();
        this.pixels = new Color[scrWidth * scrHeight];
        this._zbuf = new float[scrWidth * scrHeight];
    }

    public void Render(Camera cam)
    {
        Array.Fill(pixels, Color.Black);
        Array.Fill(_zbuf, float.MaxValue);

        cam.aspect = scrWidth / (float)scrHeight;
        Matrix4x4 worldToClip = cam.worldToClip;
        Matrix4x4 clipToViewport = new Matrix4x4 { M11 = 0.5f, M22 = 0.5f, M33 = 1.0f, M44 = 1.0f, M41 = 0.5f, M42 = 0.5f };

        foreach (GameObj gameObj in gameObjs)
        {
            MyMaterial material = gameObj.material;
            material.data.SetStruct<Matrix4x4>(ModelToWorldID, gameObj.transform.objectToWorld);
            material.ImportData();

            VertShader vertShader = gameObj.material.vertShader;
            FragShader fragShader = gameObj.material.fragShader;

            Model model = gameObj.model;
            for (int i = 0; i < model.points.Length; i += 3)
            {
                Point point_a = model.points[i];
                Point point_b = model.points[i + 1];
                Point point_c = model.points[i + 2];

                Vector4 va = vertShader.GetVert(model.vertices[point_a.vertId]);
                Vector4 vb = vertShader.GetVert(model.vertices[point_b.vertId]);
                Vector4 vc = vertShader.GetVert(model.vertices[point_c.vertId]);

                va = worldToClip.Mul(va);
                vb = worldToClip.Mul(vb);
                vc = worldToClip.Mul(vc);

                // BACKFACE CULLING
                if (Vector2.Cross((vb - va).AsVec2(), (vc - vb).AsVec2()) > 0)
                    continue;

                // TODO: clipping


                float lerp_a = Helper.ClampEdge(va, vb);




                // ----------------- 
                va = clipToViewport.Mul(va);
                vb = clipToViewport.Mul(vb);
                vc = clipToViewport.Mul(vc);

                float iaw = 1.0f / va.W;
                float ibw = 1.0f / vb.W;
                float icw = 1.0f / vc.W;

                va = new Vector4(va.X * iaw, va.Y * iaw, 1.0f / (va.Z * iaw), iaw);
                vb = new Vector4(vb.X * ibw, vb.Y * ibw, 1.0f / (vb.Z * ibw), ibw);
                vc = new Vector4(vc.X * icw, vc.Y * icw, 1.0f / (vc.Z * icw), icw);

                Vector4 a = new Vector4(va.X * scrWidth, va.Y * scrHeight, va.Z, va.W);
                Vector4 b = new Vector4(vb.X * scrWidth, vb.Y * scrHeight, vb.Z, vb.W);
                Vector4 c = new Vector4(vc.X * scrWidth, vc.Y * scrHeight, vc.Z, vc.W);

                Vector2 at = a.AsVec2();
                Vector2 bt = b.AsVec2();
                Vector2 ct = c.AsVec2();

                Vector2 n1 = (bt - at).AsNorm();
                Vector2 n2 = (ct - bt).AsNorm();
                Vector2 n3 = (at - ct).AsNorm();

                Vector2 min = Vector2.Min(Vector2.Min(at, bt), ct);
                Vector2 max = Vector2.Max(Vector2.Max(at, bt), ct);

                float ist = 1.0f / (Vector2.Cross(ct - at, bt - at));

                int start_x = Math.Clamp((int)MathF.Floor(min.X), 0, scrWidth - 1);
                int start_y = Math.Clamp((int)MathF.Floor(min.Y), 0, scrHeight - 1);
                int end_x = Math.Clamp((int)MathF.Ceiling(max.X), 0, scrWidth - 1);
                int end_y = Math.Clamp((int)MathF.Ceiling(max.Y), 0, scrHeight - 1);

                Vector2 uv_a = model.uvs[point_a.uvId];
                Vector2 uv_b = model.uvs[point_b.uvId];
                Vector2 uv_c = model.uvs[point_c.uvId];

                for (int y = start_y; y < end_y; y++)
                {
                    for (int x = start_x; x < end_x; x++)
                    {
                        Vector2 p = new Vector2(x, y);

                        float s1 = Vector2.Dot(p - at, n1);
                        float s2 = Vector2.Dot(p - bt, n2);
                        float s3 = Vector2.Dot(p - ct, n3);

                        if (s1 > 0 || s2 > 0 || s3 > 0)
                            continue;

                        float sa = Vector2.Cross(ct - p, bt - p);
                        float sb = Vector2.Cross(at - p, ct - p);
                        float sc = Vector2.Cross(bt - p, at - p);

                        float wa = sa * ist;
                        float wb = sb * ist;
                        float wc = sc * ist;

                        float wa_s = wa * a.Z;
                        float wb_s = wb * b.Z;
                        float wc_s = wc * c.Z;

                        float depth = 1.0f / (wa_s + wb_s + wc_s);

                        int ind = y * scrWidth + x;
                        if (depth < 0.0f || depth > 0.999f || _zbuf[ind] < depth)
                            continue;

                        _zbuf[ind] = depth;

                        float ta = wa * a.W;
                        float tb = wb * b.W;
                        float tc = wc * c.W;

                        Vector2 uv = (ta * uv_a + tb * uv_b + tc * uv_c) / (ta + tb + tc);
                        uv.X = Math.Clamp(uv.X, 0.0f, 0.999f);
                        uv.Y = Math.Clamp(uv.Y, 0.0f, 0.999f);

                        // Console.WriteLine(uv);

                        pixels[ind] = fragShader.GetColor(uv, Vector3.NaN, Vector3.NaN);
                    }
                }
            }
        }
    }

    private struct FullPoint
    {
        public Vector2 uv;
        public Vector3 fragPos;
        public Vector3 fragNorm;
    }
}

