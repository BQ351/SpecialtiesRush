using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Player
{
    /// <summary>
    /// Si el jugador cae por el precipicio del borde del mapa (por debajo de killY),
    /// reaparece en el punto de inicio del campamento. Sin daño: solo se pierde el tiempo de la caída.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class FallRespawn : MonoBehaviour
    {
        [SerializeField] float killY = -25f;
        [SerializeField] string message = "Te caíste por el precipicio. ¡De vuelta al campamento!";

        PlayerController player;
        Vector3 spawnPosition;
        Quaternion spawnRotation;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            spawnPosition = transform.position + Vector3.up * 0.1f;
            spawnRotation = transform.rotation;
        }

        void LateUpdate()
        {
            if (transform.position.y >= killY) return;
            player.Teleport(spawnPosition, spawnRotation);
            if (Hud.Instance != null) Hud.Instance.Toast(message, 3f);
        }
    }
}
