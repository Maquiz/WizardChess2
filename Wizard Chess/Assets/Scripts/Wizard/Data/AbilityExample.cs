using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A short example of one ability on a 6x6 corner of the board, recorded from the real rules by PlaytestCapture (tour "examples").
/// Played back by AbilityExampleView. Stored in Resources/AbilityExamples.json. Do not edit by hand; record again instead.
/// </summary>
[Serializable]
public class AbilityExample
{
    public int element, piece;
    public bool active;
    public List<Actor> actors = new List<Actor>();
    public List<Change> before = new List<Change>();   // effects already on the board
    public List<Step> steps = new List<Step>();

    [Serializable] public class Actor { public int piece, color, element, x, y; }

    [Serializable]
    public class Step
    {
        public string label;
        public List<Change> changes = new List<Change>();
    }

    /// <summary>kind: move, take, effect, clear, status, option, target, refuse. value: effect or status type, or stone wall hit points in extra.</summary>
    [Serializable] public class Change { public string kind; public int actor = -1, x, y, value, extra; }
}

[Serializable]
public class AbilityExampleSet
{
    public const int Size = 6;
    public List<AbilityExample> examples = new List<AbilityExample>();

    private static AbilityExampleSet loaded;

    public static AbilityExample Find(int element, int piece, bool active)
    {
        if (loaded == null)
        {
            TextAsset t = Resources.Load<TextAsset>("AbilityExamples");
            loaded = t != null ? JsonUtility.FromJson<AbilityExampleSet>(t.text) : new AbilityExampleSet();
        }
        return loaded.examples.Find(e => e.element == element && e.piece == piece && e.active == active);
    }
}
