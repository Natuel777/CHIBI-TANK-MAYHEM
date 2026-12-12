using UnityEngine;

public interface IGameManager
{
    void DestroyObject(GameObject obj);

    bool PlayerIsAlreadyDead {get;}

    void SetTimeScale(bool value);
}
