using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UltimaCinta.Interaction;

[InitializeOnLoad]
public static class ArchiveFilmPlayCheck
{
    private const string Key = "UC.ArchiveFilm";
    private static double start;
    private static int phase;
    private static float began;
    private static bool captured;
    static ArchiveFilmPlayCheck()
    {
        if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
    }

    public static void Run()
    {
        ArchiveShotCheck.Run();
        SessionState.SetBool(Key, true);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (start == 0) start = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - start > 90) throw new Exception("Tiempo agotado en fase " + phase);
            var world = UnityEngine.Object.FindAnyObjectByType<GhostWorldController>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerInventory>();
            if (!world || !world.CurrentType || !player || !player.HasJournal) return;
            var film = player.GetComponent<ArchiveCinematic>();
            if (!film) return;
            object Field(string name) => typeof(ArchiveCinematic).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(film);
            var view = (Camera)Field("view");
            if (!view) return;
            if (phase == 0)
            {
                if (!view.enabled || !(bool)Field("arrival")) return;
                var note = UnityEngine.Object.FindAnyObjectByType<ArchiveInscription>();
                Time.captureFramerate = 15;
                film.PlayAt(note.transform, true);
                if (!(GameObject)Field("phantom") || !(RenderTexture)Field("reflection") || view.enabled)
                    throw new Exception("No se inició el inserto");
                began = Time.unscaledTime;
                phase = 1;
            }
            else if (phase == 1 && !captured && Time.unscaledTime - began > world.Config.archiveShotSeconds * .32f)
            {
                var camera = (Camera)Field("shot");
                var target = (RenderTexture)Field("reflection");
                var previous = RenderTexture.active;
                camera.Render();
                RenderTexture.active = target;
                var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                pixels.Apply();
                System.IO.File.WriteAllBytes("Logs/archive-rear.png", pixels.EncodeToPNG());
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(pixels);
                captured = true;
            }
            else if (phase == 1 && Time.unscaledTime - began > world.Config.archiveShotSeconds * .72f)
            {
                if (!(GameObject)Field("phantom")) throw new Exception("Aparición interrumpida");
                ScreenCapture.CaptureScreenshot("Logs/archive-face.png");
                phase = 2;
            }
            else if (phase == 2 && view.enabled)
            {
                if ((Camera)Field("shot") || (GameObject)Field("phantom") || (RenderTexture)Field("reflection"))
                    throw new Exception("Quedaron recursos del inserto");
                Debug.Log("ARCHIVE_PLAY PASS aparición y retorno de cámara");
                Finish(0);
            }
        }
        catch (Exception e) { Debug.LogException(e); Finish(1); }
    }

    private static void Finish(int code)
    {
        Time.captureFramerate = 0;
        SessionState.EraseBool(Key);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(code);
    }
}
