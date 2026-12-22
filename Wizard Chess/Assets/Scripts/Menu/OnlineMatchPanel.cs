using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

/// <summary>
/// Menu panel for online matchmaking. Handles deck selection, room creation/joining,
/// random matchmaking, and lobby waiting. Built with UIKit.
/// </summary>
public class OnlineMatchPanel : MonoBehaviour
{
    private MainMenuUI menuUI;
    private DeckSaveData deckData;
    private PhotonConnectionManager connectionManager;

    // State
    private int selectedSlot = -1;
    private bool isWaiting = false;
    private string currentRoomCode = null;

    // UI elements
    private GameObject page;
    private DeckGrid grid;
    private Text statusText;
    private GameObject waitingOverlay;
    private Text waitingText;
    private InputField codeInput;
    private Button findMatchBtn, createRoomBtn, joinRoomBtn;

    // Room code characters (excludes confusing I/O/0/1)
    private static readonly string CODE_CHARS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public void Init(MainMenuUI menu)
    {
        menuUI = menu;
    }

    public void Open(DeckSaveData data)
    {
        deckData = data;
        selectedSlot = -1;
        isWaiting = false;
        currentRoomCode = null;

        EnsureConnectionManager();
        BuildUI();
        SubscribeEvents();

        connectionManager.ConnectToPhoton();
        UpdateStatus("Connecting to server...");
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void EnsureConnectionManager()
    {
        if (PhotonConnectionManager.Instance == null)
        {
            GameObject go = new GameObject("PhotonConnectionManager");
            go.AddComponent<PhotonConnectionManager>();
        }
        connectionManager = PhotonConnectionManager.Instance;
    }

    private void SubscribeEvents()
    {
        if (connectionManager == null) return;
        connectionManager.OnConnectedToMasterEvent += OnConnected;
        connectionManager.OnJoinedRoomEvent += OnJoinedRoom;
        connectionManager.OnOpponentJoinedEvent += OnOpponentJoined;
        connectionManager.OnConnectionErrorEvent += OnError;
        connectionManager.OnOpponentLeftEvent += OnOpponentLeft;
    }

    private void UnsubscribeEvents()
    {
        if (connectionManager == null) return;
        connectionManager.OnConnectedToMasterEvent -= OnConnected;
        connectionManager.OnJoinedRoomEvent -= OnJoinedRoom;
        connectionManager.OnOpponentJoinedEvent -= OnOpponentJoined;
        connectionManager.OnConnectionErrorEvent -= OnError;
        connectionManager.OnOpponentLeftEvent -= OnOpponentLeft;
    }

    // ========== UI Construction ==========

    private void BuildUI()
    {
        if (page != null) Destroy(page);
        if (waitingOverlay != null) Destroy(waitingOverlay);
        RectTransform c = MainMenuUI.Page(transform, "Play online", OnBackClicked); page = UIKit.PageRoot(c);
        UIKit.Column(c, 20);
        statusText = UIKit.Label(c, "Status", "", 28, UIKit.IceEdge); UIKit.Size(statusText, 38);
        UIKit.Label(c, "DeckLabel", "Your deck", 30, UIKit.Muted);
        grid = new DeckGrid(c, deckData, i => { selectedSlot = i; grid.Select(i); }, i => UpdateStatus("Slot " + (i + 1) + " is empty. Build a deck in Manage decks first."));
        UIKit.Item(c, "Gap", 8);
        RectTransform a = UIKit.Item(c, "Open", 76); UIKit.Row(a, 16).childForceExpandWidth = true;
        findMatchBtn = UIKit.Button(a, "FindMatchBtn", "Find an opponent", ButtonStyle.Primary, OnFindMatchClicked, 0, 32, 76); UIKit.Size(findMatchBtn, 76, -1, 1);
        createRoomBtn = UIKit.Button(a, "CreateRoomBtn", "Create a private room", ButtonStyle.Cool, OnCreateRoomClicked, 0, 32, 76); UIKit.Size(createRoomBtn, 76, -1, 1);
        RectTransform b = UIKit.Item(c, "Join", 76); UIKit.Row(b, 16).childForceExpandWidth = true;
        codeInput = UIKit.Input(b, "CodeInput", "Room code", 5, 32); UIKit.Size(codeInput, 76, -1, 1);
        joinRoomBtn = UIKit.Button(b, "JoinRoomBtn", "Join room", ButtonStyle.Plain, OnJoinRoomClicked, 0, 32, 76); UIKit.Size(joinRoomBtn, 76, -1, 1);
        SetMatchmakingInteractable(false);

        RectTransform d = UIKit.Dialog(transform, "WaitingOverlay", null, 760, UIKit.IceEdge); waitingOverlay = d.parent.gameObject;
        waitingText = UIKit.Label(d, "WaitingText", "", 36, UIKit.Ink, TextAnchor.MiddleCenter, true);
        UIKit.Button(d, "CancelBtn", "Cancel", ButtonStyle.Danger, OnCancelWaiting);
        waitingOverlay.SetActive(false);
    }

    // ========== Event Handlers ==========

    private void OnConnected()
    {
        UpdateStatus("Connected! Select a deck and choose matchmaking.");
        SetMatchmakingInteractable(true);
    }

    private void OnJoinedRoom(string roomName)
    {
        currentRoomCode = roomName;

        // Set deck as Photon custom property
        SetDeckProperty();

        // Check if room already has 2 players
        if (PhotonNetwork.CurrentRoom.PlayerCount >= 2)
        {
            UpdateWaitingText("Opponent found! Starting match...");

            // Both clients must enable scene sync and set MatchConfig
            PhotonNetwork.AutomaticallySyncScene = true;
            MatchConfig.isOnlineMatch = true;
            MatchConfig.useDeckSystem = true;

            if (PhotonNetwork.IsMasterClient)
            {
                Invoke("StartOnlineGame", 1.5f);
            }
        }
        else
        {
            ShowWaiting("Waiting for opponent...\nRoom Code: " + currentRoomCode);
        }
    }

    private void OnOpponentJoined()
    {
        if (PhotonNetwork.CurrentRoom.PlayerCount >= 2)
        {
            UpdateWaitingText("Opponent found! Starting match...");

            // Both clients must enable scene sync and set MatchConfig
            PhotonNetwork.AutomaticallySyncScene = true;
            MatchConfig.isOnlineMatch = true;
            MatchConfig.useDeckSystem = true;

            if (PhotonNetwork.IsMasterClient)
            {
                Invoke("StartOnlineGame", 1.5f);
            }
        }
    }

    private void OnError(string msg)
    {
        UpdateStatus("<color=#FF8F80>" + msg + "</color>");
        HideWaiting();
        SetMatchmakingInteractable(true);
    }

    private void OnOpponentLeft()
    {
        if (isWaiting)
        {
            UpdateStatus("Opponent left the lobby.");
            HideWaiting();
            SetMatchmakingInteractable(true);
        }
    }

    // ========== Button Callbacks ==========

    private void OnBackClicked()
    {
        UnsubscribeEvents();
        if (connectionManager != null)
        {
            connectionManager.Disconnect();
        }
        menuUI.ReturnFromOnlineMatch();
    }

    private void OnFindMatchClicked()
    {
        if (!ValidateReadyToMatch()) return;
        SetMatchmakingInteractable(false);
        connectionManager.JoinRandomRoom();
        ShowWaiting("Searching for opponent...");
    }

    private void OnCreateRoomClicked()
    {
        if (!ValidateReadyToMatch()) return;
        string code = GenerateRoomCode();
        SetMatchmakingInteractable(false);
        connectionManager.CreateRoom(code);
    }

    private void OnJoinRoomClicked()
    {
        if (!ValidateReadyToMatch()) return;
        string code = codeInput.text.Trim().ToUpper();
        if (code.Length < 3)
        {
            UpdateStatus("<color=#FF8F80>Enter a valid room code.</color>");
            return;
        }
        SetMatchmakingInteractable(false);
        connectionManager.JoinRoom(code);
        ShowWaiting("Joining room: " + code + "...");
    }

    private void OnCancelWaiting()
    {
        isWaiting = false;
        HideWaiting();

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }

        SetMatchmakingInteractable(true);
        UpdateStatus("Matchmaking cancelled.");
    }

    // ========== Match Start ==========

    private void StartOnlineGame()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < 2) return;

        // Close the room
        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        // Load the Board scene (AutomaticallySyncScene already enabled on both clients)
        PhotonNetwork.LoadLevel("Board");

        Debug.Log("[Online] Starting online match!");
    }

    // ========== Helpers ==========

    private bool ValidateReadyToMatch()
    {
        if (selectedSlot < 0)
        {
            UpdateStatus("<color=#FF8F80>Please select a deck first.</color>");
            return false;
        }

        if (connectionManager.State != PhotonConnectionManager.ConnectionState.ConnectedToMaster &&
            connectionManager.State != PhotonConnectionManager.ConnectionState.InRoom)
        {
            UpdateStatus("<color=#FF8F80>Not connected to server.</color>");
            return false;
        }

        return true;
    }

    private void SetDeckProperty()
    {
        if (selectedSlot < 0) return;
        DeckSlot slot = deckData.slots[selectedSlot];

        // Serialize elements as comma-separated string
        string deckStr = "";
        for (int i = 0; i < 16; i++)
        {
            if (i > 0) deckStr += ",";
            deckStr += slot.elements[i].ToString();
        }

        Hashtable props = new Hashtable { { "deck", deckStr } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        Debug.Log("[Online] Set deck property: " + deckStr);
    }

    private string GenerateRoomCode()
    {
        char[] code = new char[5];
        for (int i = 0; i < 5; i++)
        {
            code[i] = CODE_CHARS[Random.Range(0, CODE_CHARS.Length)];
        }
        return new string(code);
    }

    private void SetMatchmakingInteractable(bool interactable)
    {
        if (findMatchBtn != null) findMatchBtn.interactable = interactable;
        if (createRoomBtn != null) createRoomBtn.interactable = interactable;
        if (joinRoomBtn != null) joinRoomBtn.interactable = interactable;
    }

    private void UpdateStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
    }

    private void ShowWaiting(string msg)
    {
        isWaiting = true;
        if (waitingOverlay != null)
        {
            waitingOverlay.SetActive(true);
            if (waitingText != null) waitingText.text = msg;
        }
    }

    private void HideWaiting()
    {
        isWaiting = false;
        if (waitingOverlay != null) waitingOverlay.SetActive(false);
    }

    private void UpdateWaitingText(string msg)
    {
        if (waitingText != null) waitingText.text = msg;
    }
}
