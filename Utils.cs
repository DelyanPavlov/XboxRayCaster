using System;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel.Contacts;
using Windows.Gaming.Input;
using Windows.Storage;
using Windows.UI.Xaml.Controls.Maps;

namespace UWPHelloWorld;


#region structs
public struct Vector
{
    public Vector2 pos;
    public Vector2 dir;

    public Vector(Vector2 pos, Vector2 dir)
    {
        this.pos = pos;
        this.dir = dir;
    }
}
public struct Line
{
    public Vector2 p1;
    public Vector2 p2;
    public int type;

    public Line(Vector2 p1, Vector2 p2, int type)
    {
        this.p1 = p1;
        this.p2 = p2;
        this.type = type;
    }

    public static Line operator *(Line a, Line b)
    {
        return new Line(a.p1 * b.p1, a.p2 * b.p2, a.type);
    }
};
public struct Ray
{
    public Vector3 Origin;
    public Vector3 Direction;

    public Ray(Vector3 origin, Vector3 direction)
    {
        Origin = origin;
        Direction = Vector3.Normalize(direction);
    }
}

public struct Input
{
    public Vector2 leftStick, rightStick;

    public Input(Vector2 leftStick, Vector2 rightStick)
    {
        this.leftStick = leftStick;
        this.rightStick = rightStick;
    }
}
public struct Plane
{
    public Vector3 Center;
    public Vector3 Normal;

    public Plane(Vector3 center, Vector3 normal)
    {
        Center = center;
        Normal = Vector3.Normalize(normal);
    }
}
struct ColumnData
{
    float perpWallDist;
    float texX;
    float texId;
};

public struct MapData
{
    public Player player;
    public Player OGplayer;
    public int maxX, maxY;
    public int minX, minY;
    public Line[] walls;
    public Line[] OGwalls;
    public MapData(Player player,  Line[] walls, Player OGPlayer, Line[] OGWalls, int maxX, int maxY, int minX, int minY)
    {
        this.player = player;
        this.walls = walls;
        this.OGplayer = OGPlayer;
        this.OGwalls = OGWalls;

        this.maxX = maxX;
        this.maxY = maxY;

        this.minX = minX;
        this.minY = minY;
    }

    public MapData(Player player, Line[] walls)
    {
        this.player = player;
        this.walls = walls;
    }
}

public struct TextureData
{
    public byte[] data;
    public int width;
    public int height;
    public int channels;

    public TextureData(
        byte[] data,
        int width,
        int height,
        int channels)
    {
        this.data = data;
        this.width = width;
        this.height = height;
        this.channels = channels;
    }
}

#endregion

internal class Utils
{
    public static float DT;
    static Vector2[] doorStartEnd;
    static float t = 0;

    public static bool LineLineInterection(Line line, Line wall)
    {
        float x1 = wall.p1.X;
        float y1 = wall.p1.Y;
        float x2 = wall.p2.X;
        float y2 = wall.p2.Y;

        float x3 = line.p1.X;
        float y3 = line.p1.Y;
        float x4 = line.p2.X;
        float y4 = line.p2.Y;

        float den = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);

        if (den == 0)
        {
            return false;
        }

        float t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / den;
        float u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / den;

        if (t >= 0f && t <= 1f && u >= 0 && u <= 1) return true;

        return false;
    }
    public static bool checkCol(Line playerMove, Line[] walls)
    {
        for (int i = 0; i < walls.Length; i++)
        {
            if (Utils.LineLineInterection(playerMove, walls[i]))
            {
                return true;
            }
        }
        return false;
    }
    public static async Task<TextureData> LoadTGA(string fileName)
    {
        byte[] fileData = await ReadTexture(fileName);

        using (MemoryStream ms = new MemoryStream(fileData))
        using (BinaryReader br = new BinaryReader(ms))
        {
            byte idLength = br.ReadByte();
            byte colorMapType = br.ReadByte();
            byte imageType = br.ReadByte();

            if (imageType != 2 || colorMapType != 0)
            {
                throw new Exception("Only uncompressed RGB(A) TGA supported.");
            }

            br.BaseStream.Seek(5, SeekOrigin.Current);

            br.BaseStream.Seek(4, SeekOrigin.Current);

            int width = br.ReadUInt16();
            int height = br.ReadUInt16();

            byte bpp = br.ReadByte();
            byte descriptor = br.ReadByte();

            int channels = bpp / 8;

            if (channels != 3 && channels != 4)
            {
                throw new Exception("Only 24-bit or 32-bit TGA supported.");
            }

            if (idLength > 0)
            {
                br.BaseStream.Seek(idLength, SeekOrigin.Current);
            }

            int pixelCount = width * height;

            byte[] data = br.ReadBytes(pixelCount * channels);

            for (int i = 0; i < data.Length; i += channels)
            {
                byte temp = data[i];
                data[i] = data[i + 2];
                data[i + 2] = temp;
            }

            bool originTop = (descriptor & 0x20) != 0;

            if (originTop)
            {
                int stride = width * channels;
                byte[] flipped = new byte[data.Length];

                for (int y = 0; y < height; y++)
                {
                    Buffer.BlockCopy(data,y * stride, flipped, (height - 1 - y) * stride, stride);
                }

                data = flipped;
            }

            return new TextureData(data, height, width, channels );
        }
    }

    public static async Task<MapData> LoadMap()
    {
        Vector2 player;
        Vector2 OGPlayer;
        Line[] walls;
        Line[] OGGWalls;
        string levelData = await ReadLevel();
        string[] data = levelData.Split(Environment.NewLine + "#" + Environment.NewLine);

        string[] playerDat = data[0].Split(", ");
        string[] wallData = data[1].Split(Environment.NewLine);
        string[] doorData = data[2].Split(Environment.NewLine);
        string[] entityData = data[3].Split(Environment.NewLine);

        int[] lineDat = new int[5];
        int[] doorDat = new int[5];
        int[] entityDat = new int[3];
        int minX = int.MaxValue, minY = int.MaxValue;
        int maxX = 0, maxY = 0;

        string[] temp = new string[4];
        Vector2[] points = new Vector2[2];

        player = new Vector2(Convert.ToInt32(playerDat[0]), Convert.ToInt32(playerDat[1]));
        OGPlayer = player;

        walls = new Line[wallData.Length];
        OGGWalls = new Line[wallData.Length];
        for (int i = 0; i < wallData.Length; i++)
        {
            temp = wallData[i].Split(", ");
            for (int j = 0; j < temp.Length; j++)
            {
                lineDat[j] = Convert.ToInt32(temp[j]);
            }
            points[0] = new Vector2(lineDat[0], lineDat[1]);
            points[1] = new Vector2(lineDat[2], lineDat[3]);

            maxX = (int)MathF.Max(lineDat[0], maxX);
            maxY = (int)MathF.Max(lineDat[1], maxY);
            maxX = (int)MathF.Max(lineDat[2], maxX);
            maxY = (int)MathF.Max(lineDat[3], maxY);

            minX = (int)MathF.Min(lineDat[0], minX);
            minY = (int)MathF.Min(lineDat[1], minY);
            minX = (int)MathF.Min(lineDat[2], minX);
            minY = (int)MathF.Min(lineDat[3], minY);

            walls[i] = new Line(points[0], points[1], lineDat[4]);
            OGGWalls[i] = walls[i];
        }
        return ScaleMap(new MapData(new Player(player, 90f), walls, new Player(OGPlayer, 90f), OGGWalls, maxX, maxY, minX, minY));
    }
    public static Vector2 angle(float angle)
    {
        float angleRad = (float)(angle * (Math.PI / 180));
        return new Vector2(MathF.Cos(angleRad), MathF.Sin(angleRad));
    }
    public static Vector2 RayLineInterection(Vector ray, Line line)
    {
        float x1 = line.p1.X;
        float y1 = line.p1.Y;
        float x2 = line.p2.X;
        float y2 = line.p2.Y;

        float x3 = ray.pos.X;
        float y3 = ray.pos.Y;
        float x4 = ray.pos.X + ray.dir.X;
        float y4 = ray.pos.Y + ray.dir.Y;

        float den = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);

        if (den == 0)
        {
            return new Vector2(int.MaxValue, 0f);
        }

        float t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / den;
        float u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / den;

        if (t >= 0f && t <= 1f && u > 0) return new Vector2(u, t);

        return new Vector2(int.MaxValue, int.MaxValue);
    }

    public static Input HandleInput()
    {
        Vector2 leftStick = new Vector2(0);
        Vector2 righttStick = new Vector2(0);
        if (Gamepad.Gamepads.Count > 0)
        {
            var controller = Gamepad.Gamepads[0];
            var reading = controller.GetCurrentReading();
            double leftX = 0, leftY = 0, rightX = 0, rightY = 0;

            if (Math.Abs(reading.LeftThumbstickX) > 0.1) leftX = reading.LeftThumbstickX;
            if (Math.Abs(reading.LeftThumbstickY) > 0.1) leftY = reading.LeftThumbstickY;
            if (Math.Abs(reading.RightThumbstickX) > 0.1) rightX = reading.RightThumbstickX;
            if (Math.Abs(reading.RightThumbstickY) > 0.1) rightY = reading.RightThumbstickY;

            leftStick = new Vector2((float)leftX, (float)leftY);
            if(leftStick.Length() > 1)
            {
                leftStick = Vector2.Normalize(leftStick);
            }
            righttStick = new Vector2((float)rightX, (float)rightY);
        }

        return new Input(leftStick, righttStick);
    }

    public static MapData ScaleMap(MapData mapDat)
    {
        Vector2 len = new Vector2(mapDat.maxX - mapDat.minX , mapDat.maxY - mapDat.minY);
        for (int i = 0; i < mapDat.walls.Length; i++)
        {
            mapDat.walls[i].p1 = (mapDat.walls[i].p1 - new Vector2(mapDat.minX, mapDat.minY)) / len;
            mapDat.walls[i].p2 = (mapDat.walls[i].p2 - new Vector2(mapDat.minX, mapDat.minY)) / len;
        }

        mapDat.player.position = (mapDat.player.position - new Vector2(mapDat.minX, mapDat.minY)) / len;

        return mapDat;
    }

    private static async Task<string> ReadLevel()
    {
        StorageFile file = await StorageFile.GetFileFromApplicationUriAsync(new System.Uri("ms-appx:///Assets/map.txt"));

        return await FileIO.ReadTextAsync(file);
    }

    private static async Task<byte[]> ReadTexture(string fileName)
    {
        StorageFile file = await StorageFile.GetFileFromApplicationUriAsync(new System.Uri($"ms-appx:///Assets/maptextures/"+fileName));

        var buffer = await FileIO.ReadBufferAsync(file);

        return buffer.ToArray();
    }
}