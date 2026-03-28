using System.Numerics;
using Raylib_cs;

class Rasterizer
{
    public Color[] pixels;
    public List<GameObj> gameObjs;
    public List<Light> lights;
    public int scrWidth, scrHeight;

    private float[] _zbuf;

    private readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");
    private readonly int LightsID = ShaderData.PropToID("lights");

    public Rasterizer(int scrWidth, int scrHeight)
    {
        this.scrWidth = scrWidth;
        this.scrHeight = scrHeight;
        this.gameObjs = new List<GameObj>();
        this.lights = new List<Light>();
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

        Span<FullPoint> full_pts = stackalloc FullPoint[6];

        Span<Vector3> obbPoints = stackalloc Vector3[8];
        Span<Plane> frustPlanes = stackalloc Plane[6];
        cam.GetFrustumPlanes(frustPlanes);

        foreach (GameObj gameObj in gameObjs)
        {
            gameObj.GetOBB(obbPoints);
            if (!Helper.IsObbInFrust(obbPoints, frustPlanes))
                continue;

            MyMaterial material = gameObj.material;
            material.data.SetStruct<Matrix4x4>(ModelToWorldID, gameObj.transform.objectToWorld);
            material.data.SetObject<List<Light>>(LightsID, lights);
            material.ImportData();

            VertShader vertShader = gameObj.material.vertShader;
            FragShader fragShader = gameObj.material.fragShader;

            Model model = gameObj.model;
            for (int i = 0; i < model.points.Length; i += 3)
            {
                Point point_a = model.points[i];
                Point point_b = model.points[i + 1];
                Point point_c = model.points[i + 2];

                Vector4 vert_a = vertShader.GetVert(model.vertices[point_a.vertId]);
                Vector4 vert_b = vertShader.GetVert(model.vertices[point_b.vertId]);
                Vector4 vert_c = vertShader.GetVert(model.vertices[point_c.vertId]);

                Vector4 clip_a = worldToClip.Mul(vert_a);
                Vector4 clip_b = worldToClip.Mul(vert_b);
                Vector4 clip_c = worldToClip.Mul(vert_c);

                // BACKFACE CULLING
                if (Vector2.Cross((clip_b - clip_a).AsVec2(), (clip_c - clip_b).AsVec2()) > 0.1f)
                    continue;

                Vector2 uv_a = model.uvs[point_a.uvId];
                Vector2 uv_b = model.uvs[point_b.uvId];
                Vector2 uv_c = model.uvs[point_c.uvId];

                Vector3 norm_a = vertShader.GetNorm(model.normals[point_a.normId]);
                Vector3 norm_b = vertShader.GetNorm(model.normals[point_b.normId]);
                Vector3 norm_c = vertShader.GetNorm(model.normals[point_c.normId]);

                float lerp_1, lerp_2;
                int lerp_count;

                int pts_ind = 0;

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_a, clip_b);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_a, clip_b, lerp_1),
                        uv = Vector2.Lerp(uv_a, uv_b, lerp_1),
                        fragNorm = Vector3.Lerp(norm_a, norm_b, lerp_1),
                        fragPos = Vector3.Lerp(vert_a.AsVec3(), vert_b.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_a, clip_b, lerp_2),
                        uv = Vector2.Lerp(uv_a, uv_b, lerp_2),
                        fragNorm = Vector3.Lerp(norm_a, norm_b, lerp_2),
                        fragPos = Vector3.Lerp(vert_a.AsVec3(), vert_b.AsVec3(), lerp_2)
                    };
                }

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_b, clip_c);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_b, clip_c, lerp_1),
                        uv = Vector2.Lerp(uv_b, uv_c, lerp_1),
                        fragNorm = Vector3.Lerp(norm_b, norm_c, lerp_1),
                        fragPos = Vector3.Lerp(vert_b.AsVec3(), vert_c.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_b, clip_c, lerp_2),
                        uv = Vector2.Lerp(uv_b, uv_c, lerp_2),
                        fragNorm = Vector3.Lerp(norm_b, norm_c, lerp_2),
                        fragPos = Vector3.Lerp(vert_b.AsVec3(), vert_c.AsVec3(), lerp_2)
                    };
                }

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_c, clip_a);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_c, clip_a, lerp_1),
                        uv = Vector2.Lerp(uv_c, uv_a, lerp_1),
                        fragNorm = Vector3.Lerp(norm_c, norm_a, lerp_1),
                        fragPos = Vector3.Lerp(vert_c.AsVec3(), vert_a.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new FullPoint
                    {
                        fragClip = Vector4.Lerp(clip_c, clip_a, lerp_2),
                        uv = Vector2.Lerp(uv_c, uv_a, lerp_2),
                        fragNorm = Vector3.Lerp(norm_c, norm_a, lerp_2),
                        fragPos = Vector3.Lerp(vert_c.AsVec3(), vert_a.AsVec3(), lerp_2)
                    };
                }

                if (pts_ind < 2)
                    continue;

                for (int j = 1; j < pts_ind - 1; j++)
                {
                    FullPoint pa = full_pts[0];
                    FullPoint pb = full_pts[j];
                    FullPoint pc = full_pts[j + 1];

                    Vector4 clip_pa = clipToViewport.Mul(pa.fragClip);
                    Vector4 clip_pb = clipToViewport.Mul(pb.fragClip);
                    Vector4 clip_pc = clipToViewport.Mul(pc.fragClip);

                    float iaw = 1.0f / clip_pa.W;
                    float ibw = 1.0f / clip_pb.W;
                    float icw = 1.0f / clip_pc.W;

                    clip_pa = new Vector4(clip_pa.X * iaw, clip_pa.Y * iaw, 1.0f / (clip_pa.Z * iaw), iaw);
                    clip_pb = new Vector4(clip_pb.X * ibw, clip_pb.Y * ibw, 1.0f / (clip_pb.Z * ibw), ibw);
                    clip_pc = new Vector4(clip_pc.X * icw, clip_pc.Y * icw, 1.0f / (clip_pc.Z * icw), icw);

                    Vector4 a = new Vector4(clip_pa.X * scrWidth, clip_pa.Y * scrHeight, clip_pa.Z, clip_pa.W);
                    Vector4 b = new Vector4(clip_pb.X * scrWidth, clip_pb.Y * scrHeight, clip_pb.Z, clip_pb.W);
                    Vector4 c = new Vector4(clip_pc.X * scrWidth, clip_pc.Y * scrHeight, clip_pc.Z, clip_pc.W);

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
                            if (_zbuf[ind] < depth) // || depth < 0.0f || depth >= 1.0f
                                continue;

                            _zbuf[ind] = depth;

                            float ta = wa * a.W;
                            float tb = wb * b.W;
                            float tc = wc * c.W;
                            float it = 1.0f / (ta + tb + tc);

                            Vector2 uv = (ta * pa.uv + tb * pb.uv + tc * pc.uv) * it;
                            uv.X = Math.Clamp(uv.X, 0.0f, 0.999f);
                            uv.Y = Math.Clamp(uv.Y, 0.0f, 0.999f);

                            Vector3 fragPos = (ta * pa.fragPos + tb * pb.fragPos + tc * pc.fragPos) * it;
                            Vector3 fragNorm = (ta * pa.fragNorm + tb * pb.fragNorm + tc * pc.fragNorm) * it;

                            pixels[ind] = fragShader.GetColor(uv, fragPos, fragNorm);
                        }
                    }
                }
            }
        }
    }

    private struct FullPoint
    {
        public Vector4 fragClip;
        public Vector3 fragPos;
        public Vector3 fragNorm;
        public Vector2 uv;
    }
}

