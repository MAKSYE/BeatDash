using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// ВАЖЛИВО: цей файл має лежати в папці з назвою Editor (наприклад, Assets/Editor/).
// Додає в Inspector компонента LevelMusicGuide кнопки прослуховування музики прямо в редакторі:
// червона лінія їде по рівню в Scene view синхронно з піснею.
[CustomEditor(typeof(LevelMusicGuide))]
public class LevelMusicGuideEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LevelMusicGuide guide = (LevelMusicGuide)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Прослуховування в редакторі", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Грати від маркера StartPosition", GUILayout.Height(28)))
                MusicPreview.Play(guide, true);

            if (GUILayout.Button("Грати з початку", GUILayout.Height(28)))
                MusicPreview.Play(guide, false);

            if (GUILayout.Button("Стоп", GUILayout.Height(28)))
                MusicPreview.Stop();
        }

        MusicPreview.Follow = EditorGUILayout.Toggle("Scene view слідує за лінією", MusicPreview.Follow);

        if (MusicPreview.IsPlaying)
        {
            EditorGUILayout.HelpBox("Грає: " + MusicPreview.CurrentTime.ToString("F2") + " с", MessageType.None);
            Repaint();
        }
    }
}

[InitializeOnLoad]
public static class MusicPreview
{
    private static LevelMusicGuide guide;
    private static bool playing;
    private static double clockStart;
    private static float startTime;

    public static bool IsPlaying { get { return playing; } }

    public static bool Follow
    {
        get { return EditorPrefs.GetBool("MusicGuide_Follow", true); }
        set { EditorPrefs.SetBool("MusicGuide_Follow", value); }
    }

    // позиція в пісні за годинником редактора (запуск звуку займає лічені мілісекунди)
    public static float CurrentTime
    {
        get { return startTime + (float)(EditorApplication.timeSinceStartup - clockStart); }
    }

    static MusicPreview()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state => Stop();
    }

    public static void Play(LevelMusicGuide g, bool fromMarker)
    {
        if (g == null || g.clip == null)
        {
            Debug.LogWarning("LevelMusicGuide: не призначено Clip.");
            return;
        }

        float t0 = 0f;
        if (fromMarker)
        {
            StartPosition sp = UnityEngine.Object.FindAnyObjectByType<StartPosition>();
            if (sp != null) t0 = g.TimeAtX(sp.transform.position.x, sp.reverseOrbsPassed);
            else t0 = g.musicOffsetSeconds;
        }
        t0 = Mathf.Clamp(t0, 0f, g.clip.length - 0.05f);

        if (!StartClip(g.clip, t0))
        {
            Debug.LogWarning("LevelMusicGuide: не вдалось запустити прослуховування (внутрішній API редактора недоступний " +
                             "у цій версії Unity). Сітка й StartPosition працюють без нього.");
            return;
        }

        guide = g;
        startTime = t0;
        clockStart = EditorApplication.timeSinceStartup;
        playing = true;
    }

    public static void Stop()
    {
        playing = false;
        StopClips();
        SceneView.RepaintAll();
    }

    private static void Tick()
    {
        if (!playing) return;

        if (guide == null || guide.clip == null || CurrentTime >= guide.clip.length)
        {
            Stop();
            return;
        }

        if (Follow)
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                Vector3 pivot = view.pivot;
                pivot.x = guide.XAtTime(CurrentTime);
                view.pivot = pivot;
            }
        }

        SceneView.RepaintAll();
    }

    private static void OnSceneGUI(SceneView view)
    {
        if (!playing || guide == null) return;

        float t = CurrentTime;
        float x = guide.XAtTime(t);

        Handles.color = Color.red;
        Handles.DrawAAPolyLine(4f, new Vector3(x, guide.lineBottom, 0f), new Vector3(x, guide.lineTop, 0f));
        Handles.Label(new Vector3(x, guide.lineTop + 1f, 0f), "музика " + t.ToString("F2") + " с");
    }

    // ---------- внутрішній API редактора (через рефлексію) ----------

    private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static Type AudioUtilType
    {
        get { return typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil"); }
    }

    private static bool StartClip(AudioClip clip, float time)
    {
        try
        {
            Type type = AudioUtilType;
            if (type == null) return false;

            StopClips();

            Type[] args = { typeof(AudioClip), typeof(int), typeof(bool) };
            MethodInfo method = type.GetMethod("PlayPreviewClip", Flags, null, args, null);
            if (method == null) method = type.GetMethod("PlayClip", Flags, null, args, null);
            if (method == null) return false;

            int sample = Mathf.Clamp((int)(time * clip.frequency), 0, Mathf.Max(0, clip.samples - 1));
            method.Invoke(null, new object[] { clip, sample, false });
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("LevelMusicGuide: " + e.Message);
            return false;
        }
    }

    private static void StopClips()
    {
        try
        {
            Type type = AudioUtilType;
            if (type == null) return;

            MethodInfo method = type.GetMethod("StopAllPreviewClips", Flags, null, Type.EmptyTypes, null);
            if (method == null) method = type.GetMethod("StopAllClips", Flags, null, Type.EmptyTypes, null);
            if (method != null) method.Invoke(null, null);
        }
        catch (Exception)
        {
            // нічого: просто не вдалось зупинити
        }
    }
}