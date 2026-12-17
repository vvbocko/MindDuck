using UnityEngine;
using System;

using MindDuck.Client.Networking;
using MindDuck.Client.Match;

namespace MindDuck.Client.Core
{
    public sealed class GameMessenger : MonoBehaviour
    {
        public static GameMessenger Instance;
        public MatchMessageCache MatchCache { get; private set; }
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
                string httpBaseUrl = "http://localhost:5000";
                string webSocketUrl = "ws://localhost:5000/ws";

                if (Application.platform == RuntimePlatform.WebGLPlayer
                    && Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var pageUri)
                    && (pageUri.Scheme == Uri.UriSchemeHttp || pageUri.Scheme == Uri.UriSchemeHttps))
                {
                    string webSocketScheme = pageUri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
                    httpBaseUrl = pageUri.GetLeftPart(UriPartial.Authority);
                    webSocketUrl = $"{webSocketScheme}://{pageUri.Authority}/ws";
                }

                connection = new WebSocketGameConnection();
                MatchCache = new MatchMessageCache(connection);
                Rest = new UnityRestApi(new UnityHttpClient(httpBaseUrl));

                connection.RoomJoined += (_) => Debug.Log("war is over");
                connection.Error += (_) => Debug.Log("Json");
            
                await connection.ConnectAsync(webSocketUrl);
            }
            catch (Exception exception)
            {
                // Without this, an error inside "async void" can be easy to miss.
                Debug.LogException(exception);
            }
        }
    }
}
