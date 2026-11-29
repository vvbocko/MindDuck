using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

using System.Net.Http;
using Newtonsoft.Json.Linq;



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

        GameConnection.Instance.connection.RoomJoined += ChangeToLobby;
    }

    void OnDestroy() {
        joinButton.onClick.RemoveListener(OnJoinButtonClick);
        newRoomButton.onClick.RemoveListener(OnNewRoomButtonClick);

        GameConnection.Instance.connection.RoomJoined -= ChangeToLobby;
    }

    void OnJoinButtonClick() {
        Debug.Log($"Próba połączenia na: {roomcode.text}");
        GameConnection.Instance.debugtestwillbedeleted = roomcode.text;
        GameConnection.Instance.connection.JoinRoom(roomcode.text, username.text);
    }

    async void OnNewRoomButtonClick() {
        using HttpClient httpClient = new HttpClient();

        HttpResponseMessage response = await httpClient.PostAsync("http://localhost:5000/api/rooms", null);
        if (!response.IsSuccessStatusCode)
        {
            Debug.Log($"Błąd: {response.StatusCode}");
            return;
        }

        string jsonResponse = await response.Content.ReadAsStringAsync();
        Debug.Log($"Odpowiedź z serwera: {jsonResponse}");

        JObject json = JObject.Parse(jsonResponse);
        string roomCode = (string)json["roomCode"];
        Debug.Log($"Utworzono pokój: {roomCode}\n");
        GameConnection.Instance.debugtestwillbedeleted = roomCode;
        GameConnection.Instance.connection.JoinRoom(roomCode, username.text);
    }

    void ChangeToLobby(RoomJoined _) {
        
        SceneManager.LoadSceneAsync("Lobby");
    }
}
