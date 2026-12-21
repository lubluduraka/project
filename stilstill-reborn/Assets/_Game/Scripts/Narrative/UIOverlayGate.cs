using System.Collections.Generic;
using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Reference-counted LIFO overlay coordinator over <see cref="BoolEventChannelSO"/> (OnUIOverlayToggled)
    /// so overlapping overlays (e.g. Dialogue, NoteReader, EvidenceViewer) never prematurely
    /// resume player input or consume the same close/advance keypress simultaneously.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UIOverlayGate
    {
        private static readonly Dictionary<BoolEventChannelSO, List<object>> ActiveOwnerStacks =
            new Dictionary<BoolEventChannelSO, List<object>>();

        private static readonly Dictionary<BoolEventChannelSO, int> LastReleaseFrames =
            new Dictionary<BoolEventChannelSO, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            ActiveOwnerStacks.Clear();
            LastReleaseFrames.Clear();
        }

        public static bool Acquire(BoolEventChannelSO channel, object owner)
        {
            if (channel == null || owner == null)
                return false;

            if (!ActiveOwnerStacks.TryGetValue(channel, out List<object> stack))
            {
                stack = new List<object>(4);
                ActiveOwnerStacks[channel] = stack;
            }

            if (stack.Contains(owner))
                return false;

            stack.Add(owner);

            if (stack.Count == 1)
                channel.Raise(true);

            return true;
        }

        public static bool Release(BoolEventChannelSO channel, object owner)
        {
            if (channel == null || owner == null)
                return false;

            if (!ActiveOwnerStacks.TryGetValue(channel, out List<object> stack))
                return false;

            int index = stack.IndexOf(owner);
            if (index < 0)
                return false;

            stack.RemoveAt(index);
            LastReleaseFrames[channel] = Time.frameCount;

            if (stack.Count == 0)
            {
                ActiveOwnerStacks.Remove(channel);
                channel.Raise(false);
            }

            return true;
        }

        public static bool IsLocked(BoolEventChannelSO channel)
        {
            PruneDeadOwners(channel);
            return channel != null &&
                   ActiveOwnerStacks.TryGetValue(channel, out List<object> stack) &&
                   stack.Count > 0;
        }

        public static int GetLockCount(BoolEventChannelSO channel)
        {
            PruneDeadOwners(channel);
            return channel != null && ActiveOwnerStacks.TryGetValue(channel, out List<object> stack)
                ? stack.Count
                : 0;
        }

        private static void PruneDeadOwners(BoolEventChannelSO channel)
        {
            if (channel == null || !ActiveOwnerStacks.TryGetValue(channel, out List<object> stack) || stack.Count == 0)
                return;

            bool removedAny = false;
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i] is UnityEngine.Object unityObj && unityObj == null)
                {
                    stack.RemoveAt(i);
                    removedAny = true;
                }
            }

            if (removedAny && stack.Count == 0)
            {
                ActiveOwnerStacks.Remove(channel);
                LastReleaseFrames[channel] = Time.frameCount;
                channel.Raise(false);
            }
        }

        /// <summary>
        /// Returns true when <paramref name="owner"/> is the topmost active overlay on <paramref name="channel"/>,
        /// or when no channel is configured / no other overlay owns the lock.
        /// </summary>
        public static bool IsTopOwner(BoolEventChannelSO channel, object owner)
        {
            if (owner == null)
                return false;

            if (channel == null)
                return true;

            if (!ActiveOwnerStacks.TryGetValue(channel, out List<object> stack) || stack.Count == 0)
                return true;

            return ReferenceEquals(stack[stack.Count - 1], owner);
        }

        public static int GetLastReleaseFrame(BoolEventChannelSO channel)
        {
            return channel != null && LastReleaseFrames.TryGetValue(channel, out int frame)
                ? frame
                : -1;
        }
    }
}
