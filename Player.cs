using System;
using System.Numerics;
using System.Collections.Generic;
using System.Text;
using Windows.Graphics.Imaging;

namespace UWPHelloWorld;

public class Player
{
    public Vector2 position;

    public float rotation;
    Vector2 playerNewPos;

    public Player(Vector2 position, float rotation)
    {
        this.position = position;
        this.rotation = rotation;
    }

    public void MovePlayer(float moveSpeed, MapData map, Vector2 move)
    {
        Vector2 mapSize = new Vector2(map.maxX - map.minX, map.maxY - map.minY);
        float mapScale = Math.Min(mapSize.X, mapSize.Y);

        Vector2 forward = Utils.angle(rotation);
        Vector2 right = Utils.angle(rotation + 90);

        Vector2 movement = forward * move.Y + right * move.X;

        playerNewPos = position;
        playerNewPos += movement * new Vector2(moveSpeed, moveSpeed) * 0.75f * mapScale / mapSize;

        if (move.Length() > 0 && !Utils.checkCol(new Line(new Vector2(playerNewPos.X, position.Y), position, 1), map.walls))
        {
            position.X = playerNewPos.X;
        }
        if (move.Length() > 0 && !Utils.checkCol(new Line(new Vector2(position.X, playerNewPos.Y), position, 1), map.walls))
        {
            position.Y = playerNewPos.Y;
        }
    }

    public void MoveOGPlayer(float moveSpeed, MapData map, Vector2 move)
    {
        Vector2 mapSize = new Vector2(map.maxX - map.minX, map.maxY - map.minY);
        float mapScale = Math.Min(mapSize.X, mapSize.Y);

        Vector2 forward = Utils.angle(rotation);
        Vector2 right = Utils.angle(rotation + 90);

        Vector2 movement = forward * move.Y + right * move.X;

        playerNewPos = position;
        playerNewPos += movement * new Vector2(moveSpeed, moveSpeed) * 0.75f * mapScale;

        if (move.Length() > 0 && !Utils.checkCol(new Line(new Vector2(playerNewPos.X, position.Y), position, 1), map.OGwalls))
        {
            position.X = playerNewPos.X;
        }
        if (move.Length() > 0 && !Utils.checkCol(new Line(new Vector2(position.X, playerNewPos.Y), position, 1), map.OGwalls))
        {
            position.Y = playerNewPos.Y;
        }
    }

    public void RotatePlayer(float rotInp, float rotationSpeed)
    {
        rotation += rotInp * rotationSpeed;
    }
}
