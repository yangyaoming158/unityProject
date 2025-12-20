using UnityEngine;

public interface ICounterable
{
    public bool CanBeCounter {get;}
    public void HandleCounter();
}
