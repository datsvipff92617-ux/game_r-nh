using System;
using UnityEngine;

namespace UnboxIt
{
    public class CoreInteractableProxy : MonoBehaviour, IInteractable
    {
        private string _prompt;
        private Action _onInteract;

        public void Setup(string prompt, Action onInteract)
        {
            _prompt = prompt;
            _onInteract = onInteract;
        }

        public string GetInteractionPrompt() => _prompt;
        public bool CanInteract() => true;
        public void OnInteract(GameObject interactor) => _onInteract?.Invoke();
    }
}
