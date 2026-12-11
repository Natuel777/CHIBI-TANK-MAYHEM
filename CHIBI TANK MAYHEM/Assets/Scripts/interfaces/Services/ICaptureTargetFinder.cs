using UnityEngine;

public interface ICaptureTargetFinder
{
    float CaptureDistance { get; }
    bool IsCapturable(ChibiSoldierCaptureTarget target);
    bool TryGetClosestCapturable(Vector3 from, out ChibiSoldierCaptureTarget closest);
}
