using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class RoomUI : MonoBehaviour
{
    private enum UIState { Menu, CreatingRoom, WaitingAsHost, JoiningRoom, JoinFailed, InLobby, GameStarted }

    private UIState state = UIState.Menu;
    private string roomCode = "";
    private string inputCode = "";
    private string errorMsg = "";

    private GUIStyle titleStyle, buttonStyle, labelStyle, inputStyle, codeStyle, errorStyle;
    private bool stylesInitialized = false;

    public static bool GameStarted = false;

    private void InitStyles()
    {
        if (stylesInitialized) return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.8f, 0.8f, 0.8f) }
        };
        inputStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        codeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 36,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.3f, 1f, 0.5f) }
        };
        errorStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.3f, 0.3f) }
        };

        stylesInitialized = true;
    }

    void OnGUI()
    {
        if (state == UIState.GameStarted) return;

        InitStyles();

        float panelW = 380f, panelH = 320f;
        float panelX = (Screen.width - panelW) / 2f;
        float panelY = (Screen.height - panelH) / 2f;

        GUI.color = new Color(0, 0, 0, 0.75f);
        GUI.DrawTexture(new Rect(panelX - 20, panelY - 20, panelW + 40, panelH + 40), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(panelX, panelY, panelW, panelH));

        switch (state)
        {
            case UIState.Menu: DrawMenu(); break;
            case UIState.CreatingRoom: DrawLoading("Creating room..."); break;
            case UIState.WaitingAsHost: DrawWaitingAsHost(); break;
            case UIState.JoiningRoom: DrawLoading($"Joining room {inputCode}..."); break;
            case UIState.JoinFailed: DrawJoinFailed(); break;
            case UIState.InLobby: DrawLobby(); break;
        }

        GUILayout.EndArea();
    }

    void DrawMenu()
    {
        GUILayout.Space(20);
        GUILayout.Label("MULTIPLAYER", titleStyle);
        GUILayout.Space(20);
        GUILayout.Label("Host a room or join a friend.", labelStyle);
        GUILayout.Space(20);

        if (GUILayout.Button("Host a Room", buttonStyle, GUILayout.Height(50)))
        {
            state = UIState.CreatingRoom;
            StartCoroutine(CreateRoomRoutine());
        }

        GUILayout.Space(10);
        GUILayout.Label("-- or enter a room code --", labelStyle);
        GUILayout.Space(6);

        inputCode = GUILayout.TextField(inputCode.ToUpper(), 6, inputStyle, GUILayout.Height(44));
        GUILayout.Space(8);

        GUI.enabled = inputCode.Length == 6;
        if (GUILayout.Button("Join Room", buttonStyle, GUILayout.Height(50)))
        {
            state = UIState.JoiningRoom;
            StartCoroutine(JoinRoomRoutine());
        }
        GUI.enabled = true;
    }

    void DrawLoading(string msg)
    {
        GUILayout.FlexibleSpace();
        GUILayout.Label(msg, labelStyle);
        GUILayout.FlexibleSpace();
    }

    void DrawWaitingAsHost()
    {
        GUILayout.Space(20);
        GUILayout.Label("ROOM CREATED!", titleStyle);
        GUILayout.Space(10);
        GUILayout.Label("Share this code with friends:", labelStyle);
        GUILayout.Space(10);
        GUILayout.Label(roomCode, codeStyle);
        GUILayout.Space(10);

        int playerCount = NetworkManager.Singleton != null ?
            NetworkManager.Singleton.ConnectedClients.Count : 1;
        GUILayout.Label($"Players in lobby: {playerCount}", labelStyle);
        GUILayout.Space(10);

        if (GUILayout.Button("Copy Code", buttonStyle, GUILayout.Height(36)))
            GUIUtility.systemCopyBuffer = roomCode;

        GUILayout.Space(10);

        GUIStyle startStyle = new GUIStyle(buttonStyle);
        startStyle.normal.textColor = new Color(0.2f, 1f, 0.4f);
        startStyle.fontSize = 20;

        if (GUILayout.Button("START GAME", startStyle, GUILayout.Height(56)))
            StartGame();

        GUILayout.Space(10);
    }

    void DrawLobby()
    {
        GUILayout.Space(20);
        GUILayout.Label("LOBBY", titleStyle);
        GUILayout.Space(20);
        GUILayout.Label($"Room: {inputCode.ToUpper()}", labelStyle);
        GUILayout.Space(10);

        int playerCount = NetworkManager.Singleton != null ?
            NetworkManager.Singleton.ConnectedClients.Count : 1;
        GUILayout.Label($"Players connected: {playerCount}", labelStyle);

        GUILayout.Space(20);
        GUILayout.Label("Waiting for host to start...", labelStyle);
        GUILayout.FlexibleSpace();
    }

    void DrawJoinFailed()
    {
        GUILayout.Space(30);
        GUILayout.Label("Failed to Join", titleStyle);
        GUILayout.Space(10);
        GUILayout.Label(errorMsg, errorStyle);
        GUILayout.Space(20);

        if (GUILayout.Button("Try Again", buttonStyle, GUILayout.Height(44)))
        {
            errorMsg = "";
            state = UIState.Menu;
        }
    }

    void StartGame()
    {
        if (NetworkManager.Singleton.IsHost)
            GameStartManager.Instance.StartGameServerRpc();
    }

    public void OnGameStarted()
    {
        state = UIState.GameStarted;
        GameStarted = true;
    }

    IEnumerator CreateRoomRoutine()
    {
        if (RoomManager.Instance == null)
        {
            errorMsg = "RoomManager missing from scene!";
            state = UIState.JoinFailed;
            yield break;
        }

        var task = RoomManager.Instance.CreateRoom();
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Result != null)
        {
            roomCode = task.Result;
            state = UIState.WaitingAsHost;
        }
        else
        {
            errorMsg = "Could not create room. Check your internet connection.";
            state = UIState.JoinFailed;
        }
    }

    IEnumerator JoinRoomRoutine()
    {
        if (RoomManager.Instance == null)
        {
            errorMsg = "RoomManager missing from scene!";
            state = UIState.JoinFailed;
            yield break;
        }

        var task = RoomManager.Instance.JoinRoom(inputCode);
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Result)
            state = UIState.InLobby;
        else
        {
            errorMsg = $"Room \"{inputCode}\" not found or is full.";
            state = UIState.JoinFailed;
        }
    }
}