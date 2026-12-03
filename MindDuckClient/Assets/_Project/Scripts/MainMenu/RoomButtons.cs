using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

using MindDuck.Client.Core;
using MindDuck.Client.Networking;
using MindDuck.Contracts;

public class RoomButtons : MonoBehaviour
{
    [SerializeField] private TMP_InputField username;
    [SerializeField] private TMP_InputField roomcode;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button newRoomButton;


    void Start()
    {
        joinButton.onClick.AddListener(OnJoinButtonClick);
        newRoomButton.onClick.AddListener(OnNewRoomButtonClick);

        GameMessenger.Instance.connection.RoomJoined += ChangeToLobby;
    }

    void OnDestroy() {
        joinButton.onClick.RemoveListener(OnJoinButtonClick);
        newRoomButton.onClick.RemoveListener(OnNewRoomButtonClick);

        GameMessenger.Instance.connection.RoomJoined -= ChangeToLobby;
    }

    void OnJoinButtonClick() {
        Debug.Log($"Próba połączenia na: {roomcode.text}");
        GameMessenger.Instance.debugtestwillbedeleted = roomcode.text;
        GameMessenger.Instance.connection.JoinRoom(roomcode.text, username.text);
    }

    async void OnNewRoomButtonClick() {
        CreateRoomResponse crr = await GameMessenger.Instance.Rest.CreateRoom();
        GameMessenger.Instance.connection.JoinRoom(crr.RoomCode, username.text);
    }

    void ChangeToLobby(RoomJoined _) {
        SceneManager.LoadSceneAsync("Lobby");
    }
}
