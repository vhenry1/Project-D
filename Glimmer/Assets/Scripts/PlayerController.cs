using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        Vector3 movement = Vector3.zero;
        if (keyboard.aKey.isPressed) movement.x -= 1f;
        if (keyboard.dKey.isPressed) movement.x += 1f;
        if (keyboard.sKey.isPressed) movement.z -= 1f;
        if (keyboard.wKey.isPressed) movement.z += 1f;
        if (keyboard.spaceKey.isPressed) movement.y += 1f;

        transform.position += movement.normalized * moveSpeed * Time.deltaTime;
    }
}
