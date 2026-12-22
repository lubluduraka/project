using System;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    /// <summary>
    /// Q1 (Chapter 1.04 "Первый отголосок"): Alice's nursery cabinet.
    /// Exists only while Q is held/toggled active (EchoAnchored).
    /// Pressing E opens the drawer, sets EchoCabinetOpened, and reveals
    /// the real persistent battery and torn drawing on the floor.
    /// </summary>
    public sealed class EchoCabinetPuzzle : MonoBehaviour, IInteractable
    {
        public EchoObject echoObject;
        public MemoryFlashController echoController;
        public GameObject batteryPickup;
        public GameObject drawingPickup;
        public Transform drawerPivot;
        public string promptText = "Открыть ящик тумбы";
        public bool isOpened;

        public event Action CabinetOpened;

        private void Awake()
        {
            if (!echoController)
                echoController = FindAnyObjectByType<MemoryFlashController>();
            if (!echoObject)
                echoObject = GetComponentInParent<EchoObject>();
            // An inactive echo handle may awaken after the checkpoint restored both pickups.
            if (restored) return;
            if (batteryPickup) batteryPickup.SetActive(isOpened);
            if (drawingPickup) drawingPickup.SetActive(isOpened);
        }

        public string GetPromptText() => promptText;

        public bool CanInteract()
        {
            if (!isActiveAndEnabled || isOpened)
                return false;
            return echoController != null && echoController.IsEchoActive;
        }

        public void Interact(PlayerContext context)
        {
            if (!CanInteract())
                return;
            OpenCabinet();
        }

        public void OpenCabinet()
        {
            if (isOpened)
                return;
            isOpened = true;
            if (drawerPivot)
                drawerPivot.localPosition += new Vector3(0f, 0f, -0.26f);
            if (batteryPickup)
                batteryPickup.SetActive(true);
            if (drawingPickup)
                drawingPickup.SetActive(true);
            CabinetOpened?.Invoke();
        }

        private bool restored;

        public void RestoreOpenedState(bool batteryAlreadyTaken, bool drawingAlreadyTaken = false)
        {
            restored = true;
            if (!isOpened && drawerPivot)
                drawerPivot.localPosition += new Vector3(0f, 0f, -0.26f);
            isOpened = true;
            if (batteryPickup) batteryPickup.SetActive(!batteryAlreadyTaken);
            if (drawingPickup) drawingPickup.SetActive(!drawingAlreadyTaken);
        }
    }
}
