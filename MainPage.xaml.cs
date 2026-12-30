using Microsoft.Graphics.Canvas;
using System;
using System.Numerics;
using Windows.Gaming.Input;
using Windows.Graphics.Display;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace UWPHelloWorld
{
    public sealed partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();
        }

        public Game game;
        private MemoryBitmap bmp;

        public static int gameWidth;

        private void SwapChainPanel_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            float width = (float)e.NewSize.Width;
            float height = (float)e.NewSize.Height;

            if (width <= 0 || height <= 0)
            {
                return;
            }

            float dpi = DisplayInformation.GetForCurrentView().LogicalDpi;

            if (GamePanel.SwapChain == null)
            {
                GamePanel.SwapChain = new CanvasSwapChain(CanvasDevice.GetSharedDevice(), width, height, dpi);
                bmp = new MemoryBitmap(GamePanel.SwapChain, (int)GamePanel.ActualWidth, (int)GamePanel.ActualHeight);
            }
            else
            {
                GamePanel.SwapChain.ResizeBuffers(width, height, dpi);
                bmp = new MemoryBitmap(GamePanel.SwapChain, (int)GamePanel.ActualWidth, (int)GamePanel.ActualHeight);
            }

            if (game == null && GamePanel.SwapChain != null)
            {
                gameWidth = (int)GamePanel.ActualWidth;
                game = new Game(this);
                game.Start();
            }
        }

        private void MiniMap_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            float width = (float)e.NewSize.Width;
            float height = (float)e.NewSize.Height;

            if (width <= 0 || height <= 0)
            {
                return;
            }

            float dpi = DisplayInformation.GetForCurrentView().LogicalDpi;

            if (MiniMapPanel.SwapChain == null)
            {
                MiniMapPanel.SwapChain = new CanvasSwapChain(CanvasDevice.GetSharedDevice(), width, height, dpi);
            }
            else
            {
                MiniMapPanel.SwapChain.ResizeBuffers(width, height, dpi);
            }

            if (game == null && MiniMapPanel.SwapChain != null)
            {
                gameWidth = (int)MiniMapPanel.ActualWidth;
                game = new Game(this);
                game.Start();
            }
        }

        public void DrawMiniMap(MapData map, Color color, Color pColor, float thickness = 2)
        {
            var swapChain = MiniMapPanel.SwapChain;

            float width = (float)MiniMapPanel.ActualWidth;
            float height = (float)MiniMapPanel.ActualHeight;

            float mapWidth = map.maxX - map.minX;
            float mapHeight = map.maxY - map.minY;

            float scale = MathF.Min(width / mapWidth, height / mapHeight);

            Vector2 drawScale = new Vector2(mapWidth * scale, mapHeight * scale);

            Vector2 offset = new Vector2((width - drawScale.X) / 2f, (height - drawScale.Y) / 2f);

            if (swapChain == null)
            {
                return;
            }

            using (var ds = swapChain.CreateDrawingSession(Colors.Black))
            {
                foreach (Line wall in map.walls)
                {
                    ds.DrawLine(wall.p1.X * drawScale.X + offset.X, wall.p1.Y * drawScale.Y + offset.Y,
                                wall.p2.X * drawScale.X + offset.X, wall.p2.Y * drawScale.Y + offset.Y, color, thickness);
                }

                ds.FillCircle(map.player.position * drawScale + offset, 2, pColor);
            }
            swapChain.Present();

        }

        public void DrawWalls(float[] closest, float[] closestT, TextureData[] textures, float projectionDist)
        {
            Controller.Text = Gamepad.Gamepads.Count > 0 ? "Controller connected" : "Controller isn't Connected";
            var swapChain = GamePanel.SwapChain;

            float middle = (float)GamePanel.ActualHeight / 2;

            using var ds = swapChain.CreateDrawingSession(Colors.Black);
            bmp.Clear();

            for (int i = 0; i < closest.Length; i++)
            {
                float wallHeight = (RayCast.wallSize * projectionDist) / closest[i];
                int individualHeight = (int)MathF.Round(wallHeight / textures[0].height);

                int texCol = (int)((1 - closestT[i]) * textures[0].width);
                int offset = (int)(middle - wallHeight / 2);

                for (int j = 0; j < textures[0].height - 2; j++)
                {
                    float yStart = offset + (j / (float)textures[0].height) * wallHeight;
                    float yEnd = offset + ((j + 1) / (float)textures[0].height) * wallHeight;

                    int screenY0 = (int)MathF.Round(yStart);
                    int screenY1 = (int)MathF.Round(yEnd);

                    int colorInd = Math.Min((j * textures[0].height + texCol) * textures[0].channels, textures[0].height * textures[0].width * textures[0].channels - 3);

                    Color wallColor = Color.FromArgb(255, textures[0].data[colorInd], textures[0].data[colorInd + 1], textures[0].data[colorInd + 2]);

                    bmp.DrawLine(i, screenY0, screenY1, wallColor);
                }
            }
            bmp.ShowImage(ds);
            swapChain.Present();
            FrameTime.Text = $"Frame Time: {game.FrameTime.ElapsedTicks}tiks";
        }
    }
}