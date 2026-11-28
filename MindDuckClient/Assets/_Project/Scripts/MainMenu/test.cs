//   Creates the objects the game screen needs: connection and the card catalog and hands those to MatchController so it can work wit any IGameConnection
//   The room code and nickname will come from the main menu / lobby (networking/menus owner). For now they are typed into the Inspector for testing

using System;
using System.Net.Http;

using MindDuck.Client.Networking;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MindDuck.Client.Core
{
    public sealed class Test : MonoBehaviour
    {

        private IGameConnection connection;

        // "async void" is OK for Unity's Start: Unity calls it, and we can "await" inside.
        private async void Start()
        {

            try
            {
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


            connection = new WebSocketGameConnection();

            connection.RoomJoined += (_) => Debug.Log("war is over");
            connection.Error += (_) => Debug.Log("Json");
            
            await connection.ConnectAsync("ws://localhost:5000/ws");
            connection.JoinRoom(roomCode, "test");
            connection.JoinRoom("O_o", "test");
            }
            catch (Exception exception)
            {
                // Without this, an error inside "async void" can be easy to miss.
                Debug.LogException(exception);
            }
        }
    }
}
