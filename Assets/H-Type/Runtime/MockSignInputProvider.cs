using System;
using UnityEngine;

namespace ASLSpaceDefense
{
    public sealed class MockSignInputProvider : MonoBehaviour, ISignInputProvider
    {
        private bool listening;
        public event Action<string> OnSignRecognized;

        public void StartListening() => listening = true;
        public void StopListening() => listening = false;

        public void Submit(string sign)
        {
            if (listening && isActiveAndEnabled)
                OnSignRecognized?.Invoke(sign);
        }

    }
}
