using Microsoft.Graphics.Canvas;
using System;
using System.Collections.Generic;
using Windows.UI;
using System.Numerics;
using System.Text;
using Windows.Graphics.DirectX;

namespace UWPHelloWorld;

internal class MemoryBitmap : IDisposable
{
    private CanvasBitmap bmp { get; set; }
    private byte[] byteBuffer;
    private int width;
    private int height;

    public MemoryBitmap(ICanvasResourceCreator crc, int width, int height)
    {
        this.width = width;
        this.height = height;

        byteBuffer = new byte[width * height * 4];
        bmp = CanvasBitmap.CreateFromBytes(crc, byteBuffer, width, height, DirectXPixelFormat.R8G8B8A8UIntNormalized);
        
    }

    public void Clear()
    {
        for (int i = 0; i < byteBuffer.Length; i += 4)
        {
            byteBuffer[i] = 0;
            byteBuffer[i + 1] = 0;
            byteBuffer[i + 2] = 0;
            byteBuffer[i + 3] = 255;
        }
    }

    public void DrawLine(int x, int y1, int y2, Color color)
    {
        if (x < 0 || x >= width)
            return;

        y1 = Math.Max(0, y1);
        y2 = Math.Min(height, y2);

        for (int i = y1; i < y2; i++)
        {
            int index = (i * width + x) * 4;

            byteBuffer[index] = color.R;
            byteBuffer[index + 1] = color.G;
            byteBuffer[index + 2] = color.B;
            byteBuffer[index + 3] = color.A;
        }
    }

    public void ShowImage(CanvasDrawingSession ds)
    {
        bmp.SetPixelBytes(byteBuffer);
        ds.DrawImage(bmp);
    }

    public void Dispose()
    {
        bmp.Dispose();
    }
}