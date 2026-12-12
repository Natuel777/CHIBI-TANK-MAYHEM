using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class CaptureObjective : ICaptureTargetFinder, ICaptureParticipation
{
    [SerializeField] private ChibiSoldierCaptureTarget[] _targets;
    [SerializeField] private float _captureDistance = 4f;
    [SerializeField] private float _captureThreshold = 100f;

    private readonly Dictionary<ChibiSoldierCaptureTarget, CaptureState> _states = new Dictionary<ChibiSoldierCaptureTarget, CaptureState>();

    public event Action<ChibiSoldierCaptureTarget> TargetCaptured;
    public float CaptureDistance => _captureDistance;

    private sealed class CaptureState
    {
        public readonly List<ChibiSoldier> Soldiers = new List<ChibiSoldier>();
        public float Progress;
        public bool IsCaptured;
    }

    public void Initialize()
    {
        _states.Clear();

        foreach(ChibiSoldierCaptureTarget target in _targets)
        {
            if(target == null || _states.ContainsKey(target)) continue;

            _states.Add(target, new CaptureState());
        }
    }

    public void Configure(float captureDistance, float captureThreshold)
    {
        _captureDistance = captureDistance;
        _captureThreshold = Mathf.Max(1f, captureThreshold);
    }

    public void Tick(float deltaTime)
    {
        foreach(KeyValuePair<ChibiSoldierCaptureTarget, CaptureState> pair in _states)
        {
            CaptureState state = pair.Value;

            if(state.IsCaptured || state.Soldiers.Count == 0) continue;

            state.Progress += state.Soldiers.Count * deltaTime;
            pair.Key.SetCaptureProgress(state.Progress / _captureThreshold);

            if(state.Progress >= _captureThreshold) Complete(pair.Key, state);
        }
    }

    private void Complete(ChibiSoldierCaptureTarget target, CaptureState state)
    {
        state.IsCaptured = true;
        target.SendEvent(NPCEvents.OnChibiSoldierTargetCaptured);

        foreach(ChibiSoldier soldier in state.Soldiers.ToArray())
            soldier.SendEvent(NPCEvents.ChibiSoldierHasCapturedTarget);

        TargetCaptured?.Invoke(target);
    }

    public bool IsCapturable(ChibiSoldierCaptureTarget target) =>
        _states.TryGetValue(target, out CaptureState state) && !state.IsCaptured;

    public bool TryGetClosestCapturable(Vector3 from, out ChibiSoldierCaptureTarget closest)
    {
        closest = null;
        float bestSqrDistance = Mathf.Infinity;

        foreach(KeyValuePair<ChibiSoldierCaptureTarget, CaptureState> pair in _states)
        {
            if(pair.Value.IsCaptured) continue;

            float sqrDistance = (pair.Key.transform.position - from).sqrMagnitude;

            if(sqrDistance >= bestSqrDistance) continue;

            bestSqrDistance = sqrDistance;
            closest = pair.Key;
        }

        return closest != null;
    }

    public bool TryJoin(ChibiSoldierCaptureTarget target, ChibiSoldier soldier)
    {
        if(!_states.TryGetValue(target, out CaptureState state) || state.IsCaptured) return false;

        state.Soldiers.Add(soldier);
        return true;
    }

    public void Leave(ChibiSoldierCaptureTarget target, ChibiSoldier soldier)
    {
        if(_states.TryGetValue(target, out CaptureState state)) state.Soldiers.Remove(soldier);
    }
}
