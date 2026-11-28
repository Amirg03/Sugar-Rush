using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TahmaStartupIntro : MonoBehaviour
{
    readonly List<Behaviour> suspended = new List<Behaviour>();
    TahmaIntroFrames frames;
    Texture2D texture;
    double frameEnd;
    int frameDelay;
    bool playing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ShowAtLaunch()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Menu") return;
        var menuRoots = scene.GetRootGameObjects();
        var overlay = new GameObject("Tahma Intro", typeof(RectTransform), typeof(Canvas));
        var intro = overlay.AddComponent<TahmaStartupIntro>();
        try
        {
            intro.Begin(menuRoots);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Destroy(overlay);
        }
    }

    void Begin(GameObject[] menuRoots)
    {
        var asset = Resources.Load<TextAsset>("TahmaIntro");
        if (!asset) throw new InvalidDataException("Missing Tahma intro frames.");
        frames = new TahmaIntroFrames(asset.bytes);
        Resources.UnloadAsset(asset);
        frameDelay = frames.ReadFrame();
        texture = new Texture2D(frames.Width, frames.Height, TextureFormat.RGB24, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        DisplayFrame();

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var background = gameObject.AddComponent<Image>();
        background.color = new Color32(frames.Pixels[0], frames.Pixels[1], frames.Pixels[2], 255);
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        logo.transform.SetParent(transform, false);
        logo.GetComponent<RawImage>().texture = texture;
        var fitter = logo.GetComponent<AspectRatioFitter>();
        fitter.aspectRatio = (float)frames.Width / frames.Height;
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        foreach (var root in menuRoots)
        {
            Suspend(root.GetComponent<Canvas>());
            Suspend(root.GetComponent<EventSystem>());
            Suspend(root.GetComponentInChildren<MenuBackButton>());
        }
        StartCoroutine(StartAfterFirstRender());
    }

    IEnumerator StartAfterFirstRender()
    {
        while ((!Application.isEditor && !UnityEngine.Rendering.SplashScreen.isFinished) || !Application.isFocused)
            yield return null;
        yield return new WaitForEndOfFrame();
        frameEnd = Time.realtimeSinceStartupAsDouble + frameDelay / 1000.0;
        playing = true;
    }

    void Suspend(Behaviour component)
    {
        if (!component || !component.enabled) return;
        suspended.Add(component);
        component.enabled = false;
    }

    void Update()
    {
        if (!playing || !Application.isFocused) return;
        double now = Time.realtimeSinceStartupAsDouble;
        if (now < frameEnd) return;
        try
        {
            if (!frames.HasNext)
            {
                Destroy(gameObject);
                return;
            }
            double duration = frames.ReadFrame() / 1000.0;
            DisplayFrame();
            // Preserve the GIF cadence, but never skip an image to catch up after a stall.
            frameEnd += duration;
            if (frameEnd <= now) frameEnd = now + duration;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Destroy(gameObject);
        }
    }

    void DisplayFrame()
    {
        texture.LoadRawTextureData(frames.Pixels);
        texture.Apply(false, false);
    }

    void OnDestroy()
    {
        foreach (var component in suspended)
            if (component) component.enabled = true;
        frames?.Dispose();
        if (texture) Destroy(texture);
    }
}

// Each changed row span stores one byte per pixel into the original GIF palette.
internal sealed class TahmaIntroFrames : IDisposable
{
    readonly BinaryReader reader;
    readonly byte[] palette;
    readonly byte[] row;
    int remaining;
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    public bool HasNext => remaining > 0;

    public TahmaIntroFrames(byte[] data)
    {
        reader = new BinaryReader(new DeflateStream(new MemoryStream(data, false), CompressionMode.Decompress));
        Width = reader.ReadUInt16();
        Height = reader.ReadUInt16();
        remaining = reader.ReadUInt16();
        palette = reader.ReadBytes(reader.ReadUInt16() * 3);
        row = new byte[Width];
        Pixels = new byte[checked(Width * Height * 3)];
    }

    public int ReadFrame()
    {
        int delay = reader.ReadUInt16();
        int spans = reader.ReadUInt16();
        for (int i = 0; i < spans; i++)
        {
            int offset = reader.ReadInt32() * 3;
            int length = reader.ReadUInt16();
            int filled = 0;
            while (filled < length)
            {
                int count = reader.Read(row, filled, length - filled);
                if (count == 0) throw new EndOfStreamException();
                filled += count;
            }
            for (int x = 0; x < length; x++)
            {
                int color = row[x] * 3;
                Pixels[offset++] = palette[color];
                Pixels[offset++] = palette[color + 1];
                Pixels[offset++] = palette[color + 2];
            }
        }
        remaining--;
        return delay;
    }

    public void Dispose() => reader.Dispose();
}
