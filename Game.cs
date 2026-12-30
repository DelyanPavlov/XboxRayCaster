using Windows.UI.Xaml;
using Windows.Foundation;
using Windows.UI;
using System.Collections.Generic;
using Windows.Gaming.Input;
using System.Numerics;
using System.Diagnostics;

namespace UWPHelloWorld
{
    public class Game
    {
        private DispatcherTimer timer;
        public Stopwatch FrameTime;
        private MainPage page;
        private Player player;
        private Line[] walls;
        private Input inp;
        public TextureData[] textures = new TextureData[1];
        private MapData readMap;

        public Game(MainPage mainPage)
        {
            page = mainPage;

            timer = new DispatcherTimer();
            timer.Interval = System.TimeSpan.FromMilliseconds(1);
            timer.Tick += GameLoop;
        }

        public async void Start()
        {
            readMap = await Utils.LoadMap();
            textures[0] = await Utils.LoadTGA("wall1.tga");

            player = readMap.player;
            RayCast.rays = new Vector[MainPage.gameWidth];
            RayCast.InitRayCaster(readMap);

            FrameTime = new Stopwatch();
            timer.Start();
        }

        public void Stop()
        {
            timer.Stop();
        }

        private void GameLoop(object sender, object e)
        {
            FrameTime.Restart();
            FrameTime.Start();
            Update();
            Render();
            FrameTime.Stop();
        }

        private void Update()
        {
            inp = Utils.HandleInput();
            player.MovePlayer(0.005f, readMap, inp.leftStick);
            readMap.OGplayer.MoveOGPlayer(0.005f, readMap, inp.leftStick);
            player.RotatePlayer(inp.rightStick.X, 2f);
            readMap.player = player;
            readMap.OGplayer.rotation = player.rotation;

            RayCast.CastWallRays(readMap);
        }

        private void Render()
        {
            page.DrawWalls(RayCast.closest, RayCast.closestT, textures, RayCast.projectionDist);
            page.DrawMiniMap(readMap, Colors.Green, Colors.Red, 1);
        }
    }
}