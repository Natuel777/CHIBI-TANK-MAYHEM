using UnityEngine;

public class EnemyFlatTank : GoapAgent
{
    [Header("Known Positions (Flat Tank)")]
    [SerializeField] private Transform _restingPosition;

    // Dsp poner en un SO
    [Header("Stats (Flat Tank)")]
    public float health = 100;
     
    
    private GameObject _target;
    private Vector3 _destination;
}
