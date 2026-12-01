public interface IActionStrategy
{
    bool CanPerform {get;}
    bool Complete {get;}

    void ActionStart() 
    {
        // No-op
    }

    void ActionUpdate() 
    {
        // No-op
    }

    void ActionStop() 
    {
        // No-op
    }
}
