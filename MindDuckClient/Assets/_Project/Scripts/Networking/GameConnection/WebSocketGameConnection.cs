using System;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using MindDuck.Contracts;
using UnityEngine;
using NativeWebSocket;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MindDuck.Client.Networking
{
    public sealed class WebSocketGameConnection : IGameConnection
    {
        public event Action<RoomJoined> RoomJoined;
        public event Action<MatchStarted> MatchStarted;
        public event Action<StateUpdate> StateUpdated;
        public event Action<DecisionRequired> DecisionRequired;
        public event Action<ActionRejected> ActionRejected;
        public event Action<bool, int> OpponentConnectionChanged;
        public event Action<MatchEnded> MatchEnded;
        public event Action ConnectionLost;
        public event Action<Error> Error;

        private WebSocket websocket;

        public Task ConnectAsync(string url)
        {
            var tcs = new TaskCompletionSource<bool>();

            websocket = new WebSocket($"{url}");

            websocket.OnOpen += () => {
                Debug.Log("Connection open!");
                tcs.TrySetResult(true);
            };
            websocket.OnError += (e) => {
                Debug.Log("Error! " + e);
                tcs.TrySetException(new Exception(e));
                };
            websocket.OnClose += (code) => {
                Debug.Log("Connection closed!");
                ConnectionLost?.Invoke();
            };

            websocket.OnMessage += (bytes) =>
            {
                var message = System.Text.Encoding.UTF8.GetString(bytes);
                Debug.Log("Received: " + message);
                var root = JObject.Parse(message);

                string typeName = root["type"]!.Value<string>()!;

                object payload;
                switch (typeName)
                {
                    case nameof(RoomJoined):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.RoomJoined))!;
                        RoomJoined?.Invoke((MindDuck.Contracts.RoomJoined)payload);
                        break;
                    case nameof(MatchStarted):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.MatchStarted))!;
                        MatchStarted?.Invoke((MindDuck.Contracts.MatchStarted)payload);
                        break;
                    case nameof(StateUpdate):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.StateUpdate))!;
                        StateUpdated?.Invoke((MindDuck.Contracts.StateUpdate)payload);
                        break;
                    case nameof(DecisionRequired):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.DecisionRequired))!;
                        DecisionRequired?.Invoke((MindDuck.Contracts.DecisionRequired)payload);
                        break;
                    case nameof(ActionRejected):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.ActionRejected))!;
                        ActionRejected?.Invoke((MindDuck.Contracts.ActionRejected)payload);
                        break;
                    case nameof(OpponentDisconnected):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.OpponentDisconnected))!;
                        OpponentConnectionChanged?.Invoke(false, ((OpponentDisconnected)payload).SecondsToReconnect);
                        break;
                    case nameof(OpponentReconnected):
                        OpponentConnectionChanged?.Invoke(true, 0);
                        break;
                    case nameof(MatchEnded):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.MatchEnded))!;
                        MatchEnded?.Invoke((MindDuck.Contracts.MatchEnded)payload);
                        break;
                    case nameof(Error):
                        payload = root["payload"]!.ToObject(typeof(MindDuck.Contracts.Error))!;
                        Error?.Invoke((MindDuck.Contracts.Error)payload);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown type: {typeName}");
                }
            }; 

            _ = websocket.Connect();

            return tcs.Task;
        }

        public async void JoinRoom(string roomCode, string nickname)
        {
            JoinRoom message = new JoinRoom
            {
                RoomCode = roomCode,
                Nickname = nickname
            };
            string json = Envelop(message);
            await websocket.SendText(json);
        }

        public async void Rejoin(string roomCode, string playerToken)
        {
            Rejoin message = new Rejoin
            {
                RoomCode = roomCode,
                PlayerToken = playerToken
                
            };
            string json = Envelop(message);
            await websocket.SendText(json);
        }
        
        public async void PlayCard(int cardInstanceId)
        {
            PlayCard message = new PlayCard
            {
                CardInstanceId = cardInstanceId
            };
            string json = Envelop(message);
            await websocket.SendText(json);
        }

        public async void Attack(int creatureInstanceId)
        {
            Attack message = new Attack
            {
                CreatureInstanceId = creatureInstanceId
            };
            string json = Envelop(message);
            await websocket.SendText(json);
        }

        public async void SubmitDecision(int decisionId, string optionId)
        {
            SubmitDecision message = new SubmitDecision
            {
                DecisionId = decisionId,
                OptionId = optionId
            };
            string json = Envelop(message);
            await websocket.SendText(json);
        }

        public async void LeaveRoom()
        {
            LeaveRoom message = new LeaveRoom{};
            string json = Envelop(message);
            await websocket.SendText(json);
        }

        private static string Envelop(object obj) {
            JObject envelope = new JObject(new JProperty("type", obj.GetType().Name));
            envelope.Add("payload", JObject.FromObject(obj));
            return JsonConvert.SerializeObject(envelope);
        }
    }
}