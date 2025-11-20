using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

public class GameManager : MonoBehaviour
{
    [SerializeField]
    private GameObject playerPrefab;

    [SerializeField]
    private GameObject player1;

    [SerializeField]
    private GameObject player2;

    [SerializeField]
    private bool canRemoveRope = true;

    [SerializeField]
    private GameObject respawnPoint;

    [SerializeField]
    private float minDistanceToConnectRope = 1f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var gamepadCount = Gamepad.all.Count;

        // Force remapping on keyboard for both players as it seems that Unity is not able to affect for both
        if (gamepadCount == 0)
        {
            var player1 = PlayerInput.all[0].name == "Player1" ? PlayerInput.all[0] : PlayerInput.all[1];
            var player2 = PlayerInput.all[1].name == "Player2" ? PlayerInput.all[1] : PlayerInput.all[0];

            InputUser.PerformPairingWithDevice(Keyboard.current, user: player1.user);
            InputUser.PerformPairingWithDevice(Keyboard.current, user: player2.user);

            player1.user.ActivateControlScheme("Keyboard");
            player2.user.ActivateControlScheme("Keyboard2");
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    [ContextMenu("CreatePlayers")]
    void CreatePlayers()
    {
        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Debug.Log("Gamepad " + i + ": " + Gamepad.all[i].name);
        }
        
        player1 = Instantiate(playerPrefab).gameObject;
        player1.name = "Player1";
        player2 = Instantiate(playerPrefab).gameObject;
        player2.name = "Player2";
    }

    [ContextMenu("DestroyPlayers")]
    void DestroyPlayers()
    {
        if (player1 != null)
        {
            DestroyImmediate(player1);
            player1 = null;
        }

        if (player2 != null)
        {
            DestroyImmediate(player2);
            player2 = null;
        }
    }

    public void AllowRopeRemoval(bool allow)
    {
        canRemoveRope = allow;
    }

    public bool CanRemoveRope()
    {
        return canRemoveRope;
    }

    public float GetDistanceBetweenClimbers()
    {
        if (player1 != null && player2 != null)
        {
            return Vector3.Distance(player1.transform.position, player2.transform.position);
        }
        return 0f;
    }

    public GameObject GetPlayer1()
    {
        return player1;
    }

    public GameObject GetPlayer2()
    {
        return player2;
    }

    public void RespawnPlayer(GameObject player)
    {
        player.GetComponent<ClimberMovement>().RespawnAt(respawnPoint.transform.position);
    }

    public bool CanAttachRope(GameObject object1, GameObject object2)
    {
        // Rope length should be enough to reach between both connectors
        float distance = Vector2.Distance(object1.transform.position, object2.transform.position);
        return distance <= minDistanceToConnectRope;
    }
}
