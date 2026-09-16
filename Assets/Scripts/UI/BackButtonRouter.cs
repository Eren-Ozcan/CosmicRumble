using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single owner of the Escape key / Android hardware Back button.
///
/// Every screen used to run its own <c>Input.GetKeyDown(KeyCode.Escape)</c> check, so one press
/// reached all of them at once: with two panels open both closed, and the pause menu could not
/// tell whether a panel above it had already answered the press. Handlers register here instead
/// and the highest-priority active one consumes the press; nothing else sees it.
///
/// Among handlers with the same priority the most recently registered one wins, which is the
/// panel the player opened last — the one on top.
/// </summary>
public class BackButtonRouter : MonoBehaviour
{
    /// <summary>Aim confirmation — cancelling the shot comes before any UI.</summary>
    public const int PriorityAim = 300;
    /// <summary>Ordinary panels (shop, wardrobe, lobby, …).</summary>
    public const int PriorityPanel = 200;
    /// <summary>The in-match pause menu.</summary>
    public const int PriorityPauseMenu = 100;
    /// <summary>Main menu: drawer, then the "press again to exit" confirmation.</summary>
    public const int PriorityScreen = 0;

    class Entry
    {
        public System.Func<bool> Handler;
        public int Priority;
        public long Sequence;
    }

    static BackButtonRouter _instance;
    static readonly List<Entry> _entries = new List<Entry>();
    static long _sequence;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject("[BackButtonRouter]");
        _instance = go.AddComponent<BackButtonRouter>();
        DontDestroyOnLoad(go);
    }

    /// <summary>
    /// Registers a handler. It returns true when it consumed the press, false to pass it down —
    /// so a component can stay registered for its whole lifetime and answer only while relevant.
    /// </summary>
    public static void Register(System.Func<bool> handler, int priority)
    {
        if (handler == null) return;
        Unregister(handler);
        _entries.Add(new Entry { Handler = handler, Priority = priority, Sequence = ++_sequence });
    }

    public static void Unregister(System.Func<bool> handler)
    {
        if (handler == null) return;
        for (int i = _entries.Count - 1; i >= 0; i--)
            if (_entries[i].Handler == handler) _entries.RemoveAt(i);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        Dispatch();
    }

    /// <summary>Runs one Back press through the handlers. Public so tests can fire it headlessly.</summary>
    public static bool Dispatch()
    {
        // Copy: a handler may open or close a screen, which registers/unregisters mid-loop.
        var ordered = new List<Entry>(_entries);
        ordered.Sort((a, b) =>
        {
            int byPriority = b.Priority.CompareTo(a.Priority);
            return byPriority != 0 ? byPriority : b.Sequence.CompareTo(a.Sequence);
        });

        foreach (var e in ordered)
        {
            if (e.Handler == null) continue;
            if (e.Handler()) return true;
        }
        return false;
    }
}
