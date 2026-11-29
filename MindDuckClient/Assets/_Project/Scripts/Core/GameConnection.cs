using System;
using System.Net.Http;

using MindDuck.Client.Networking;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MindDuck.Client.Core
{
    public sealed class GameConnection : MonoBehaviour
    {
        public static GameConnection Instance;
        public IGameConnection connection;
        public string debugtestwillbedeleted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // "async void" is OK for Unity's Start: Unity calls it, and we can "await" inside.
        private async void Start()
        {
            try
            {


            connection = new WebSocketGameConnection();

            connection.RoomJoined += (_) => Debug.Log("war is over");
            connection.Error += (_) => Debug.Log("Json");
            
            await connection.ConnectAsync("ws://localhost:5000/ws");
            }
            catch (Exception exception)
            {
                // Without this, an error inside "async void" can be easy to miss.
                Debug.LogException(exception);
            }
        }
    }
}
