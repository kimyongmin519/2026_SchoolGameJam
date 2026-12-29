using System;
using UnityEngine;

namespace Member.Member.KYM.Scripts.CoreSystem
{
    public class Rotator : MonoBehaviour
    {
        [SerializeField] private Vector3 rotateSpeed;

        private void Update()
        {
            transform.Rotate(rotateSpeed * Time.deltaTime);
        }
    }
}