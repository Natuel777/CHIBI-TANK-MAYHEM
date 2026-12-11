public interface ICaptureParticipation
{
    bool TryJoin(ChibiSoldierCaptureTarget target, ChibiSoldier soldier);
    void Leave(ChibiSoldierCaptureTarget target, ChibiSoldier soldier);
}
