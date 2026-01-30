using System.IO;
using System.Numerics;
using Raylib_cs;

namespace Gravity;

public class Program
{
    private const int size = 1000;

    private static Color[] pixels = new Color[size * size];
    private static Texture2D texture;
    private static Simulation sim = new();

    private static Vector2 cameraPos = new Vector2(2048f, 2048f);
    private static float cameraSize = 2048f;

    private static float time;
    private static string fps = "";

    public static void Main(string[] args)
    {
        string[] nums = new string[200];
        for (int i = 0; i < 200; i++)
            nums[i] = i.ToString();

        Raylib.InitWindow(size, size, "Hello World");
        texture = Raylib.LoadTexture("./Display.png");

        while (!Raylib.WindowShouldClose())
        {
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.Black);

            sim.Run();

            if (Raylib.IsMouseButtonDown(MouseButton.Middle))
            {
                cameraPos -= Raylib.GetMouseDelta();
            }

            cameraSize -= Raylib.GetMouseWheelMove() * 60;
            cameraSize = Math.Clamp(cameraSize, 256, 4096);

            DrawSim();

            time += Raylib.GetFrameTime();
            if (time > 0.5f)
            {
                time = 0f;
                fps = nums[Math.Clamp(1000 / sim.elapsedMilliseconds, 0, 199)];
            }
            Raylib.DrawText(fps, 20, 20, 30, Color.Red);

            Raylib.EndDrawing();
        }

        Raylib.UnloadTexture(texture);

        Raylib.CloseWindow();
    }

    private static void DrawSim()
    {
        Array.Clear(pixels);

        for (int i = 0; i < sim.pointsAmount; i++)
        {
            Vector2 pos = sim[i].position - cameraPos;
            pos = pos / (1 * cameraSize);
            pos *= 0.5f;
            pos.X += 0.5f;
            pos.Y += 0.5f;
            pos *= 1000f;

            int tx = (int)pos.X;
            int ty = (int)pos.Y;

            int comp = tx | ty | (999 - tx) | (999 - ty);
            if (comp < 0)
            {
                continue;
            }
            //Raylib.DrawCircle(tx, ty, 2, Color.Blue);

            pixels[ty * 1000 + tx] = Color.Blue;
        }

        // for (int i = 0; i < sim.pointsAmount; i++)
        // {
        //     Vector2 pos = sim[i].position * size / 4096f;
        //     int id = ((int)pos.Y) * size + (int)pos.X;
        //     pixels[id] = Color.Blue;
        // }

        Raylib.UpdateTexture(texture, pixels);
        Raylib.DrawTexture(texture, 0, 0, Color.White);

        // for (int y = 0; y < 1000; y += 250)
        // {
        //     for (int x = 0; x < 1000; x += 250)
        //     {
        //         Raylib.DrawRectangleLines(x, y, 250, 250, Color.Green);
        //     }
        // }
    }
}
