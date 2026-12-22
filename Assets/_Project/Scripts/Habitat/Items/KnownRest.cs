using System;
using System.Collections.Generic;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // Hundreds of things take a fast machine seconds to fall into place, and they fall the same way on every visit. So it
    // is worked out once, in the editor, and written down with the place each of them falls from. By those places a tank
    // that has been built otherwise is told apart: its things fall anew.
    internal sealed class KnownRest : IKnownRest
    {
        // Another processor rounds a place differently in its last digit.
        private const float SamePlace = 0.05f;

        private readonly RestingPlaces _places;
        private Vector3[] _from = Array.Empty<Vector3>();

        public KnownRest(RestingPlaces places) => _places = places;

        public bool TryLay(IReadOnlyList<ILooseBody> things)
        {
            if (!Knows(things))
            {
                _from = new Vector3[things.Count];
                for (var i = 0; i < _from.Length; i++) _from[i] = things[i].Body.position;
                return false;
            }

            for (var i = 0; i < things.Count; i++) things[i].Body.transform.SetPositionAndRotation(_places.Lying[i].position, _places.Lying[i].rotation);
            Physics.SyncTransforms();
            return true;
        }

        public void Learn(IReadOnlyList<ILooseBody> things)
        {
#if UNITY_EDITOR
            if (_places == null || _from.Length != things.Count) return;
            var lying = new Pose[things.Count];
            for (var i = 0; i < lying.Length; i++) lying[i] = new Pose(things[i].Body.position, things[i].Body.rotation);
            _places.Write(_from, lying);
#endif
        }

        private bool Knows(IReadOnlyList<ILooseBody> things)
        {
            if (_places == null || _places.From.Count != things.Count || _places.Lying.Count != things.Count) return false;
            for (var i = 0; i < things.Count; i++)
                if ((things[i].Body.position - _places.From[i]).sqrMagnitude > SamePlace * SamePlace) return false;
            return true;
        }
    }
}
