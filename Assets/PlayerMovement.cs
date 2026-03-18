using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerMovement : NetworkBehaviour
{
    public float speed = 5f;

    private NetworkVariable<Vector3> netPosition = new NetworkVariable<Vector3>(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            GetComponent<Renderer>().material.color = Color.red;
    }

    void Update()
    {
        // Block movement until game starts
        if (!RoomUI.GameStarted) return;

        if (IsOwner)
        {
            Vector2 input = Vector2.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1;
            }

            Vector3 direction = new Vector3(input.x, 0f, input.y).normalized;
            Vector3 newPos = transform.position + direction * speed * Time.deltaTime;
            transform.position = newPos;
            netPosition.Value = newPos;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, netPosition.Value, Time.deltaTime * 15f);
        }
    }
}