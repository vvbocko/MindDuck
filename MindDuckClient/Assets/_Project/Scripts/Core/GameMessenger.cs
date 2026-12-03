using UnityEngine;
using System;

using MindDuck.Client.Networking;
using MindDuck.Client.Match;

namespace MindDuck.Client.Core
{
    public sealed class GameMessenger : MonoBehaviour
    {
        public static GameMessenger Instance;
        public MatchMessageCache MatchCache;
        public IGameConnection connection;
        public IRestApi Rest;
        public string debugtestwillbedeleted;

        async void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            try
            {
                connection = new WebSocketGameConnection();
                MatchCache = new MatchMessageCache(connection);
                Rest = new UnityRestApi(new UnityHttpClient("http://localhost:5000"));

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
