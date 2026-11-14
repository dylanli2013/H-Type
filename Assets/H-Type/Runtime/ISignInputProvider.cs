using System;

namespace ASLSpaceDefense
{
    public interface ISignInputProvider
    {
        event Action<string> OnSignRecognized;
        void StartListening();
        void StopListening();
    }
}
