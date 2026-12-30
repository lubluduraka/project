using System;
using System.Collections;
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

        private bool restored;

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
            if (batteryPickup) batteryPickup.SetActive(true);
            if (drawingPickup) drawingPickup.SetActive(true);

            if (!Application.isPlaying || Application.isBatchMode)
            {
                if (drawerPivot)
                    drawerPivot.localPosition += new Vector3(0f, 0f, -0.26f);
            }
            else
            {
                // The handle is switched off on Q-up. The parent stays awake until both
                // real objects have landed, even when the drawer is no longer visible.
                MonoBehaviour host = echoObject ? echoObject : this;
                host.StartCoroutine(AnimateOpen());
            }

            CabinetOpened?.Invoke();
        }

        private IEnumerator AnimateOpen()
        {
            Vector3 drawerStart = drawerPivot ? drawerPivot.localPosition : Vector3.zero;
            Vector3 drawerEnd = drawerStart + new Vector3(0f, 0f, -0.26f);

            Transform battT = batteryPickup ? batteryPickup.transform : null;
            Transform drawT = drawingPickup ? drawingPickup.transform : null;
            Vector3 battEnd = battT ? battT.position : Vector3.zero;
            Vector3 drawEnd = drawT ? drawT.position : Vector3.zero;
            Vector3 origin = transform.position + Vector3.up * 0.62f;

            float duration = 0.36f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                if (drawerPivot) drawerPivot.localPosition = Vector3.Lerp(drawerStart, drawerEnd, ease);

                float arc = Mathf.Sin(u * Mathf.PI) * 0.24f;
                if (battT && battT.gameObject.activeSelf)
                    battT.position = Vector3.Lerp(origin, battEnd, u) + Vector3.up * arc;
                if (drawT && drawT.gameObject.activeSelf)
                    drawT.position = Vector3.Lerp(origin + Vector3.left * 0.14f, drawEnd, u) + Vector3.up * (arc * 1.15f);

                yield return null;
            }
            if (drawerPivot) drawerPivot.localPosition = drawerEnd;
            if (battT && battT.gameObject.activeSelf) battT.position = battEnd;
            if (drawT && drawT.gameObject.activeSelf) drawT.position = drawEnd;
        }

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
