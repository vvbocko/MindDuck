using System;
using MindDuck.Client.Cards;
using MindDuck.Client.Match;
using MindDuck.Client.Networking;
using UnityEngine;

namespace MindDuck.Client.Core
{
    // Starts the Match screen.
    // Normal game: the menu (GameMessenger) already connects and joins a room so that connection has to be reused
    // Match tests: (starting on Match scene) there is no GameMessenger so the connection has to be created
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Test mode only (Play pressed directly in the Match scene)")]
        [SerializeField] private bool useFakeServer = true;
        [SerializeField] private string serverUrl = "ws://localhost:5000/ws";
        [SerializeField] private string roomCode = "TEST";
        [SerializeField] private string nickname = "Player";

        [Header("Scene objects")]
        [SerializeField] private MatchController matchController;

        // "async void" is OK for Unity's Start: Unity calls it, and we can "await" inside.
        private async void Start()
        {
            try
            {
                ICardCatalog catalog = new LocalCardCatalog();

                GameMessenger messenger = GameMessenger.Instance;
                if (messenger != null && messenger.connection != null)
                {
                    matchController.Initialize(messenger.connection, catalog);
                    matchController.CatchUp(messenger.MatchCache);
                    return;

                }

                IGameConnection connection = useFakeServer
                    ? new FakeGameConnection()
                    : new WebSocketGameConnection();

                matchController.Initialize(connection, catalog);
                await connection.ConnectAsync(serverUrl);
                connection.JoinRoom(roomCode, nickname);
            }
            catch (Exception exception)
            {
                // Without this, an error inside "async void" can be easy to miss.
                Debug.LogException(exception);
            }
        }
    }
}
