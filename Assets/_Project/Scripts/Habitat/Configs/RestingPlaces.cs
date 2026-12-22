using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat.Configs
{
    // Where each loose thing of the tank falls from and how it lies afterwards, in the order in which they are strewn.
    [CreateAssetMenu(menuName = "SynapseWorld/Resting Places", fileName = "RestingPlaces")]
    public sealed class RestingPlaces : ScriptableObject
    {
        [SerializeField, HideInInspector] private Vector3[] _from = Array.Empty<Vector3>();
        [SerializeField, HideInInspector] private Pose[] _lying = Array.Empty<Pose>();

        public IReadOnlyList<Vector3> From => _from;

        public IReadOnlyList<Pose> Lying => _lying;

#if UNITY_EDITOR
        public void Write(Vector3[] from, Pose[] lying)
        {
            _from = from;
            _lying = lying;
            if (!UnityEditor.EditorUtility.IsPersistent(this)) return;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
        }
#endif
    }
}
