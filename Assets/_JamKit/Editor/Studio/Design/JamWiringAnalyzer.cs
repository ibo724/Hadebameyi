using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspects the active scene's GameSignal graph, UnityEvent persistent bindings, locked Doors,
/// Encounters and ObjectiveSequences to surface broken or unwired gameplay logic.
/// </summary>
public static class JamWiringAnalyzer
{
    public sealed class SignalFlow
    {
        public GameSignal Signal;
        public readonly List<Component> Raisers = new List<Component>();
        public readonly List<Component> Listeners = new List<Component>();
    }

    public sealed class WiringProblem
    {
        public MessageType Severity;
        public string Category;
        public string Message;
        public UnityEngine.Object Target;
    }

    public sealed class Report
    {
        public readonly List<SignalFlow> Signals = new List<SignalFlow>();
        public readonly List<WiringProblem> Problems = new List<WiringProblem>();
        public int PersistentEventCount;
    }

    public static Report AnalyzeActiveScene()
    {
        var report = new Report();
        var map = new Dictionary<GameSignal, SignalFlow>();

        SignalFlow GetOrAdd(GameSignal sig)
        {
            if (sig == null) return null;
            if (!map.TryGetValue(sig, out SignalFlow flow))
            {
                flow = new SignalFlow { Signal = sig };
                map[sig] = flow;
                report.Signals.Add(flow);
            }
            return flow;
        }

        // 1. Direct component signal references
        foreach (Switch sw in UnityEngine.Object.FindObjectsByType<Switch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (sw.raiseWhenOn != null) GetOrAdd(sw.raiseWhenOn).Raisers.Add(sw);

        foreach (Socket sk in UnityEngine.Object.FindObjectsByType<Socket>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (sk.filledSignal != null) GetOrAdd(sk.filledSignal).Raisers.Add(sk);

        foreach (Encounter enc in UnityEngine.Object.FindObjectsByType<Encounter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (enc.clearedSignal != null) GetOrAdd(enc.clearedSignal).Raisers.Add(enc);

        foreach (SignalListener sl in UnityEngine.Object.FindObjectsByType<SignalListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sl.signal != null) GetOrAdd(sl.signal).Listeners.Add(sl);
            else
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Warning,
                    Category = "Sinyal Dinleyici",
                    Message = $"'{sl.name}' SignalListener bileşeninde dinlenecek GameSignal boş.",
                    Target = sl.gameObject,
                });
        }

        foreach (GameLoop gl in UnityEngine.Object.FindObjectsByType<GameLoop>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (gl.winSignal != null) GetOrAdd(gl.winSignal).Listeners.Add(gl);
            if (gl.loseSignal != null) GetOrAdd(gl.loseSignal).Listeners.Add(gl);
        }

        foreach (ObjectiveSequence seq in UnityEngine.Object.FindObjectsByType<ObjectiveSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (seq.steps == null || seq.steps.Length == 0)
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Warning,
                    Category = "Görev Zinciri",
                    Message = $"'{seq.name}' ObjectiveSequence içinde hiç adım tanımlanmamış.",
                    Target = seq.gameObject,
                });
                continue;
            }
            for (int i = 0; i < seq.steps.Length; i++)
            {
                ObjectiveSequence.Step s = seq.steps[i];
                if (s == null) continue;
                if (s.kind == ObjectiveKind.Signal)
                {
                    if (s.signal != null) GetOrAdd(s.signal).Listeners.Add(seq);
                    else report.Problems.Add(new WiringProblem { Severity = MessageType.Error, Category = "Görev Adımı", Message = $"'{seq.name}' adım {i + 1} (Sinyal bekle) sinyal referansı boş.", Target = seq.gameObject });
                }
                else if (s.kind == ObjectiveKind.Interact && s.interactable == null)
                    report.Problems.Add(new WiringProblem { Severity = MessageType.Error, Category = "Görev Adımı", Message = $"'{seq.name}' adım {i + 1} (Nesneyi kullan) Interactable boş.", Target = seq.gameObject });
                else if (s.kind == ObjectiveKind.Collect && s.item == null)
                    report.Problems.Add(new WiringProblem { Severity = MessageType.Error, Category = "Görev Adımı", Message = $"'{seq.name}' adım {i + 1} (Eşya topla) ItemDefinition boş.", Target = seq.gameObject });
                else if (s.kind == ObjectiveKind.ReachArea && s.area == null)
                    report.Problems.Add(new WiringProblem { Severity = MessageType.Error, Category = "Görev Adımı", Message = $"'{seq.name}' adım {i + 1} (Alana ulaş) TriggerVolume boş.", Target = seq.gameObject });
                else if (s.kind == ObjectiveKind.Destroy && (s.targets == null || s.targets.Length == 0))
                    report.Problems.Add(new WiringProblem { Severity = MessageType.Error, Category = "Görev Adımı", Message = $"'{seq.name}' adım {i + 1} (Hedefleri yok et) hedef listesi boş.", Target = seq.gameObject });
            }
        }

        // 2. Scan all MonoBehaviours for UnityEvent persistent calls (broken targets + GameSignal.Raise calls)
        var unlockedDoors = new HashSet<Door>();
        foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            // Only scan scene gameplay components (skip Unity UI internal graphics for speed)
            string ns = mb.GetType().Namespace;
            if (!string.IsNullOrEmpty(ns) && (ns.StartsWith("UnityEngine.UI") || ns.StartsWith("TMPro"))) continue;

            var so = new SerializedObject(mb);
            SerializedProperty it = so.GetIterator();
            bool enterChildren = true;
            while (it.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (it.propertyType != SerializedPropertyType.Generic) continue;
                SerializedProperty calls = it.FindPropertyRelative("m_PersistentCalls.m_Calls");
                if (calls == null || !calls.isArray) continue;
                enterChildren = false;

                for (int i = 0; i < calls.arraySize; i++)
                {
                    report.PersistentEventCount++;
                    SerializedProperty call = calls.GetArrayElementAtIndex(i);
                    UnityEngine.Object target = call.FindPropertyRelative("m_Target")?.objectReferenceValue;
                    string method = call.FindPropertyRelative("m_MethodName")?.stringValue;

                    if (target == null)
                    {
                        report.Problems.Add(new WiringProblem
                        {
                            Severity = MessageType.Error,
                            Category = "Kırık Olay",
                            Message = $"'{mb.name}.{it.name}' içindeki {i + 1}. UnityEvent hedefi silinmiş (Missing/Null)!",
                            Target = mb.gameObject,
                        });
                        continue;
                    }
                    if (string.IsNullOrEmpty(method))
                    {
                        report.Problems.Add(new WiringProblem
                        {
                            Severity = MessageType.Warning,
                            Category = "Eksik Metot",
                            Message = $"'{mb.name}.{it.name}' içindeki {i + 1}. olayda hedef ({target.name}) var ama çağrılacak metot seçilmemiş.",
                            Target = mb.gameObject,
                        });
                        continue;
                    }

                    if (target is GameSignal sig && method == "Raise")
                    {
                        SignalFlow flow = GetOrAdd(sig);
                        if (!flow.Raisers.Contains(mb)) flow.Raisers.Add(mb);
                    }
                    else if (target is Door door && (method == "Unlock" || method == "Open" || method == "Toggle"))
                    {
                        unlockedDoors.Add(door);
                    }
                }
            }
        }

        // 3. Orphan signal checks
        foreach (SignalFlow flow in report.Signals)
        {
            if (flow.Raisers.Count == 0)
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Warning,
                    Category = "Sahipsiz Sinyal",
                    Message = $"'{flow.Signal.name}' sinyali dinleniyor ama sahnede hiçbir nesne onu tetiklemiyor!",
                    Target = flow.Signal,
                });
            }
            if (flow.Listeners.Count == 0)
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Info,
                    Category = "Dinlenmeyen Sinyal",
                    Message = $"'{flow.Signal.name}' tetikleniyor ama sahnede dinleyeni yok.",
                    Target = flow.Signal,
                });
            }
        }

        // 4. Locked doors without matching Pickup or Unlock caller
        Pickup[] pickups = UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Door door in UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (door.requiredItem != null)
            {
                bool foundPickup = false;
                foreach (Pickup p in pickups)
                    if (p.kind == PickupKind.Item && p.item == door.requiredItem) { foundPickup = true; break; }
                if (!foundPickup)
                {
                    report.Problems.Add(new WiringProblem
                    {
                        Severity = MessageType.Warning,
                        Category = "Eksik Anahtar",
                        Message = $"'{door.name}' kapısı '{door.requiredItem.displayName}' eşyasını istiyor ama sahnede bu eşyayı veren Toplanabilir yok.",
                        Target = door.gameObject,
                    });
                }
            }
            if (door.startLocked && !unlockedDoors.Contains(door))
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Warning,
                    Category = "Kilitli Kapı",
                    Message = $"'{door.name}' başta kilitli (startLocked) ama sahnede hiçbir UnityEvent onun Unlock/Open metodunu çağırmıyor.",
                    Target = door.gameObject,
                });
            }
        }

        // 5. Encounters without trigger or waves
        foreach (Encounter enc in UnityEngine.Object.FindObjectsByType<Encounter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (enc.start == EncounterStart.OnTrigger && enc.trigger == null)
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Error,
                    Category = "Çatışma Dalgası",
                    Message = $"'{enc.name}' Tetik Hacmine girince başlayacak ama Trigger alanı boş!",
                    Target = enc.gameObject,
                });
            }
            if (enc.waves == null || enc.waves.Length == 0)
            {
                report.Problems.Add(new WiringProblem
                {
                    Severity = MessageType.Warning,
                    Category = "Çatışma Dalgası",
                    Message = $"'{enc.name}' içinde hiç dalga (wave) tanımlı değil.",
                    Target = enc.gameObject,
                });
            }
        }

        return report;
    }
}
