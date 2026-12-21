using System;
using System.Collections.Generic;

namespace Hexiege.Infrastructure
{
    /// <summary>Committed server deadlines ordered by due time, then by admission order.</summary>
    public sealed class CommittedTimedImpactQueue
    {
        private readonly List<(double Due, int Frame, Action Dispatch)> _pending = new();
        private ulong _lastSerial;

        public bool HasAdmissionSerials(int count) => count >= 0 && (ulong)count <= ulong.MaxValue - _lastSerial;

        public bool TrySchedule(double due, int frame, Action dispatch, out ulong serial)
        {
            serial = 0;
            if (double.IsNaN(due) || double.IsInfinity(due) || dispatch == null || !HasAdmissionSerials(1))
                return false;
            int index = _pending.Count;
            while (index > 0 && _pending[index - 1].Due <= due)
                index--;
            _pending.Insert(index, (due, frame, dispatch));
            serial = ++_lastSerial;
            return true;
        }

        public bool TryTakeDue(double now, int frame, out Action dispatch)
        {
            dispatch = null;
            for (int index = _pending.Count - 1; index >= 0; index--)
            {
                var next = _pending[index];
                if (!UnitAttackShadowCoordinator.HasReachedLegacyImpactTime(now, next.Due)) return false;
                if (next.Frame == frame) continue;
                _pending.RemoveAt(index);
                dispatch = next.Dispatch;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            _pending.Clear();
            _lastSerial = 0;
        }
    }
}
