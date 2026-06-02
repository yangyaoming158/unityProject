using UnityEngine;

namespace Game.Core
{
    public interface ICounterable
    {
        public bool CanBeCounter {get;}
        public void HandleCounter();
    }
}
