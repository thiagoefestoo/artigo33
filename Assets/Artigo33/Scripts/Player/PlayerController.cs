using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        private CharacterController motor;
        private float fallingSpeed;

        private void Awake() => motor = GetComponent<CharacterController>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            var move = new Vector3(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                0, (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            fallingSpeed = motor.isGrounded ? -2f : fallingSpeed - 18f * Time.deltaTime;
            motor.Move((move.normalized * 5f + Vector3.up * fallingSpeed) * Time.deltaTime);
        }
    }
}
