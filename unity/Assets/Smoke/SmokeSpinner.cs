using UnityEngine;

namespace AshAndIron.Smoke
{
    public sealed class SmokeSpinner : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(23f * Time.deltaTime, 37f * Time.deltaTime, 11f * Time.deltaTime);
        }
    }
}
