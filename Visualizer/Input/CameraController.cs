using System.Numerics;
using Raylib_cs;

namespace Montgisard;

public class CameraController
{
    public Camera2D Camera;

    public CameraController(int screenWidth, int screenHeight)
    {
        Camera = new Camera2D
        {
            Target = new Vector2(120f, 0f),
            Offset = new Vector2(screenWidth / 2f, screenHeight / 2f),
            Rotation = 0f,
            Zoom = 0.65f
        };
    }

    public void Update()
    {
        // Перетаскивание карты правой или средней кнопкой мыши
        if (Raylib.IsMouseButtonDown(MouseButton.Right) || Raylib.IsMouseButtonDown(MouseButton.Middle))
        {
            Vector2 delta = Raylib.GetMouseDelta();
            Camera.Target -= delta / Camera.Zoom;
        }

        // Масштабирование колесом мыши
        float wheel = Raylib.GetMouseWheelMove();
        if (wheel != 0f)
        {
            Camera.Zoom = Math.Clamp(Camera.Zoom + wheel * 0.12f * Camera.Zoom, 0.15f, 4.5f);
        }
    }
}
