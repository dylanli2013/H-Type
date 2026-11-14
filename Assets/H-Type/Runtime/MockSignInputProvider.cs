using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ASLSpaceDefense
{
    public sealed class MockSignInputProvider : MonoBehaviour, ISignInputProvider
    {
        private bool listening;
        public bool KeyboardLetters { private get; set; }
        public event Action<string> OnSignRecognized;

        public void StartListening() => listening = true;
        public void StopListening() => listening = false;

        public void Submit(string sign)
        {
            if (listening && isActiveAndEnabled)
                OnSignRecognized?.Invoke(sign);
        }

#if UNITY_EDITOR
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!listening || !KeyboardLetters || keyboard == null) return;

            for (int i = 0; i < 26; i++)
                if (keyboard[(Key)((int)Key.A + i)].wasPressedThisFrame)
                    Submit(((char)('A' + i)).ToString());
        }
#endif
    }
}
