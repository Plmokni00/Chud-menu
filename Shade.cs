using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chud.UI;

internal sealed class Shade
{
    private const float Every = 0.2f, Lamps = 3f, Darkest = 0.14f, Brightest = 1.15f, Speed = 5f;

    private static readonly Dictionary<Texture, Color> Usual = new();
    private static Light[] lights = new Light[0];
    private static float lampsAt = -10f;

    private readonly Texture2D texture;
    private readonly Material paint;
    private Color baked = Color.white, seen = Color.white, now = Color.white, painted = Color.white;
    private float next;
    private bool started;

    public readonly Material[] Materials;

    public Shade()
    {
        texture = new Texture2D(Sculpt.Shades, Sculpt.Rows, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        paint = Draw.Textured(texture, new Rgb(0x2F6FD0));
        Materials = new[] { paint, Draw.Material(new Rgb(0x0A0A10)) };
        Brush(Color.white);
    }

    public void Follow(Vector3 at, Vector3 toSurface, float reach)
    {
        if (Time.time >= next)
        {
            next = Time.time + Every;
            Feel(at, toSurface, reach);
            Color light = Daylight() * baked + Glow(at);
            seen = new Color(Mathf.Clamp(light.r, Darkest, Brightest), Mathf.Clamp(light.g, Darkest, Brightest), Mathf.Clamp(light.b, Darkest, Brightest));
        }

        now = started ? Color.Lerp(now, seen, 1f - Mathf.Exp(-Speed * Time.deltaTime)) : seen;
        started = true;
        if (Mathf.Abs(now.r - painted.r) + Mathf.Abs(now.g - painted.g) + Mathf.Abs(now.b - painted.b) > 0.01f) Brush(now);
    }

    public void Bright()
    {
        next = 0f;
        baked = now = Color.white;
        if (painted != Color.white) Brush(Color.white);
    }

    private void Brush(Color light)
    {
        painted = light;
        Color[] plain = Sculpt.Swatch;
        var lit = new Color[plain.Length];
        for (int i = 0; i < lit.Length; i++) lit[i] = new Color(plain[i].r * light.r, plain[i].g * light.g, plain[i].b * light.b);
        texture.SetPixels(lit);
        texture.Apply();
    }

    private static Color Daylight()
    {
        GameLightingManager lamps = GameLightingManager.instance;
        if (lamps != null && lamps.IsDynamicLightingEnabled) return Shader.GetGlobalColor("_GT_GameLight_Ambient_Color");
        float day = Shader.GetGlobalFloat("_GT_DayCycleBrightnessOption1");
        return day > 0f ? new Color(day, day, day) : Color.white;
    }

    private static Color Glow(Vector3 at)
    {
        if (Time.time > lampsAt + Lamps)
        {
            lampsAt = Time.time;
            lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        }

        Color sum = Color.black;
        foreach (Light light in lights)
        {
            if (light == null || light.type == LightType.Directional || !light.gameObject.activeInHierarchy) continue;
            bool game = light.TryGetComponent(out GameLight lamp) && lamp.IsRegistered;
            if (!game && !light.enabled) continue;

            float reach = game ? Mathf.Sqrt((lamp.applyRange ? light.range : 1f) / GameLight.DEFAULT_RANGE) : light.range;
            Vector3 to = at - light.transform.position;
            float near = 1f - to.sqrMagnitude / (reach * reach);
            if (near <= 0f || light.type == LightType.Spot && Vector3.Angle(light.transform.forward, to) > light.spotAngle * 0.5f) continue;
            float power = Mathf.Min(1f, near * near * light.intensity * (game ? lamp.intensityMult : 1));
            sum += light.color * (game && lamp.negativeLight ? -power : power);
        }
        return sum;
    }

    private void Feel(Vector3 at, Vector3 toSurface, float reach)
    {
        if (!Physics.Raycast(at, toSurface, out RaycastHit hit, reach, ZipperPath.Solid, QueryTriggerInteraction.Ignore)) return;
        LightmapData[] maps = LightmapSettings.lightmaps;
        bool mapped = hit.collider is MeshCollider mesh && mesh.sharedMesh != null && mesh.sharedMesh.isReadable;
        if (!mapped || !hit.collider.TryGetComponent(out Renderer skin) || skin.lightmapIndex < 0 || skin.lightmapIndex >= maps.Length || hit.lightmapCoord == Vector2.zero)
        {
            baked = Color.white;
            return;
        }

        LightmapData map = maps[skin.lightmapIndex];
        float later = map.lightmapDir != null ? Shader.GetGlobalFloat("_GlobalDayNightLerpValue") : 0f;
        Read(later < 0.5f ? map.lightmapColor : map.lightmapDir, hit.lightmapCoord);
    }

    private void Read(Texture2D map, Vector2 spot)
    {
        if (map == null) return;
        if (!Usual.TryGetValue(map, out Color usual))
        {
            Usual[map] = Color.clear;
            Grab(map, Vector2.one, Vector2.zero, 32, pixels =>
            {
                Color sum = Color.clear;
                foreach (Color pixel in pixels)
                {
                    if (pixel.maxColorComponent > 0.01f) sum += new Color(pixel.r, pixel.g, pixel.b, 1f);
                }
                Usual[map] = sum;
            });
            return;
        }

        if (usual.a < 1f) return;
        float mean = (usual.r + usual.g + usual.b) / (3f * usual.a);
        Grab(map, Vector2.one * 0.002f, spot - Vector2.one * 0.001f, 1, pixels =>
        {
            Color here = pixels[0];
            baked = new Color(Compare(here.r, mean), Compare(here.g, mean), Compare(here.b, mean));
        });
    }

    private static float Compare(float here, float mean) => Mathf.Clamp(Mathf.Sqrt(here / mean), 0.3f, 1.1f);

    private static void Grab(Texture map, Vector2 scale, Vector2 offset, int size, System.Action<Color[]> done)
    {
        RenderTexture copy = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        Graphics.Blit(map, copy, scale, offset);
        AsyncGPUReadback.Request(copy, 0, answer =>
        {
            if (!answer.hasError)
            {
                Color[] pixels = answer.GetData<Color>().ToArray();
                for (int i = 0; i < pixels.Length; i++) pixels[i] *= pixels[i].a * pixels[i].a;
                done(pixels);
            }
            RenderTexture.ReleaseTemporary(copy);
        });
    }

    public void Remove()
    {
        if (paint.mainTexture == texture) Object.Destroy(paint);
        Object.Destroy(texture);
    }
}
