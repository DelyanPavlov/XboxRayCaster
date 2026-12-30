using System;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Windows.UI.Xaml;

namespace UWPHelloWorld
{
    static class RayCast
    {
        public static Vector[] rays;
        public static float[] closest, closestT;
        public static float fov = 90f;
        public static float wallSize = 30f;
        public static float projectionDist;

        static Player player;
        static Line[] walls;
        static int[] hitWall;
        static float currHead;
        public static void InitRayCaster(MapData mapDat)
        {
            player = mapDat.OGplayer;
            walls = mapDat.OGwalls;

            closest = new float[rays.Length];
            closestT = new float[rays.Length];
            hitWall = new int[rays.Length];
        }
        public static void CastWallRays(MapData mapDat)
        {
            currHead = player.rotation;
            Array.Fill(closest, int.MaxValue);
            int j = 0;
            Parallel.For(j, rays.Length, j =>
            {
                float cameraX = (2f * (j + 0.5f) / rays.Length) - 1f;

                float offsetAngle = MathF.Atan(cameraX * MathF.Tan(fov * MathF.PI / 360f));

                float rayAngle = currHead + offsetAngle * 180f / MathF.PI;
                rays[j] = new Vector(player.position, Utils.angle(rayAngle));

                Vector2 temp;
                float length, correctedLength, wallLength;

                for (int i = 0; i < walls.Length; i++)
                {
                    temp = Utils.RayLineInterection(rays[j], walls[i]);
                    length = temp.X;

                    offsetAngle = (rayAngle - currHead) * (MathF.PI / 180f);
                    correctedLength = length * MathF.Cos(offsetAngle);

                    if (correctedLength < closest[j])
                    {
                        closest[j] = correctedLength;
                        wallLength = Vector2.Distance(new Vector2(walls[i].p1.X, walls[i].p1.Y), new Vector2(walls[i].p2.X, walls[i].p2.Y));
                        closestT[j] = temp[1] * wallLength / wallSize % 1f;
                        hitWall[j] = walls[i].type;
                    }
                }
            });

            projectionDist = (rays.Length / 2f) / MathF.Tan((fov / 2f) * MathF.PI / 180f);
        }
    }
}
