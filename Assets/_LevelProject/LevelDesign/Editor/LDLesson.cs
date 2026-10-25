using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One line of a lesson's build table: what to type into Position and Scale.</summary>
public sealed class LDTableRow
{
    public string Name;
    public LDRoleType Role;
    public Vector3 Position;
    public Vector3 Scale;
    /// <summary>Set for pacing zones: the row is an LDZone of this type and size, not a role-tagged piece.</summary>
    public LDZoneType? Zone;
    /// <summary>Set for lights: the row is a point light at Position (Scale is ignored).</summary>
    public bool Light;

    /// <summary>What the row builds, for the lesson table: a light, a zone or a role-tagged piece.</summary>
    public string KindLabel => Light ? "Işık" : Zone.HasValue ? "Bölge: " + LDPacing.ZoneLabel(Zone.Value) : LDRules.RoleLabel(Role);

    /// <summary>Lights and zones have no ghost.</summary>
    public bool HasGhost => !Light && !Zone.HasValue;
}

public sealed class LDStepResult
{
    public bool Passed => Problems.Count == 0;
    public readonly List<string> Problems = new List<string>();

    public LDStepResult Require(bool condition, string problem)
    {
        if (!condition) Problems.Add(problem);
        return this;
    }
}

public sealed class LDStep
{
    public string Title, What, Why;
    public LDTableRow[] Table = new LDTableRow[0];
    public (string Term, string Meaning)[] Terms = new (string, string)[0];
    public int[] Rules = new int[0];
    public Func<LDScanResult, LDStepResult> Check;
    public string[] ManualChecks = new string[0];
    public string ActionLabel;
    public Action Action;

    /// <summary>Passes when the automatic check (if any) passes and every manual box is ticked.</summary>
    public bool IsPassed(LDScanResult scan, Func<int, bool> manualChecked)
    {
        if (Check != null && !Check(scan).Passed) return false;
        for (int i = 0; i < ManualChecks.Length; i++)
            if (!manualChecked(i)) return false;
        return true;
    }
}

public sealed class LDLesson
{
    public string Id, Title;
    public LDStep[] Steps;
    /// <summary>The finished layout, for ghosts and the worked example; null when the lesson has none.</summary>
    public LDTableRow[] Table;
    public string ExampleScenePath;
    public LDQuestion[] Quiz = new LDQuestion[0];
    /// <summary>Runs in the worked example scene after the pieces are built and the NavMesh is baked.</summary>
    public Action AfterExampleBuilt;
}

/// <summary>One multiple-choice question; the explanation is shown after answering.</summary>
public sealed class LDQuestion
{
    public string Text;
    public string[] Options;
    public int Correct;
    public string Explanation;

    public LDQuestion(string text, int correct, string explanation, params string[] options)
    {
        Text = text;
        Correct = correct;
        Explanation = explanation;
        Options = options;
    }
}
