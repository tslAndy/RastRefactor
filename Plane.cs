using System.Numerics;

struct Plane
{
    public Vector3 pos, norm;

    public float SignedDistance(Vector3 point) => Vector3.Dot(point - pos, norm);
}
