using System.Collections.Generic;
using UnityEngine;

namespace Movo.Gameplay
{
    // Put on a trigger BoxCollider inside the basket (not on the basket walls).
    [RequireComponent(typeof(Collider))]
    public class BasketTarget : MonoBehaviour
    {
        private readonly HashSet<Rigidbody> _inside = new HashSet<Rigidbody>();

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody != null) _inside.Add(other.attachedRigidbody);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.attachedRigidbody != null) _inside.Remove(other.attachedRigidbody);
        }

        public bool Contains(Rigidbody rb) => rb != null && _inside.Contains(rb);
    }
}
