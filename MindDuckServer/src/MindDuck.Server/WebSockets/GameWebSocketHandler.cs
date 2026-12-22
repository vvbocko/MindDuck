using MindDuck.Server.Models;
using MindDuck.Contracts;
using MindDuck.Server.Services;
using MindDuck.Persistence;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MindDuck.Rules.Interfaces;
using MindDuck.Rules;
using MindDuck.Rules.Models;
using MindDuck.Rules.Commands;
using Player = MindDuck.Rules.Models.Player;
using System.Collections;

namespace MindDuck.Server.WebSockets
{
    public class GameWebSocketHandler{
        private readonly RoomManager _roomManager;
        private readonly IGameService _gameService;
        private readonly MatchManager _matchManager;
        private readonly GameStateViewBuilder _viewBuilder;
        private readonly SocketMessageSender _messageSender;
        private readonly IPlayerRepository _playerRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ICardService _cardService;
        private readonly IGameEngine _gameEngine;
        private readonly RoomDisconnectService _disconnectService = new RoomDisconnectService();

        private static readonly CompletedMatchesStore MatchEndNotifications = new CompletedMatchesStore();

        public GameWebSocketHandler(
            RoomManager roomManager,
            IGameService gameService,
            MatchManager matchManager,
            GameStateViewBuilder viewBuilder,
            SocketMessageSender messageSender,
            IPlayerRepository playerRepository,
            IMatchRepository matchRepository,
            ICardService cardService,
            IGameEngine gameEngine)
        {
            _roomManager = roomManager;
            _gameService = gameService;
            _matchManager = matchManager;
            _viewBuilder = viewBuilder;
            _messageSender = messageSender;
            _playerRepository = playerRepository;
            _matchRepository = matchRepository;
            _cardService = cardService;
            _gameEngine = gameEngine;
        }

        public async Task HandleAsync(WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];
            Room? currentRoom = null;
            PlayerSeat? currentSeat = null;
            try
            {
                while (webSocket.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult receiveResult;
                    try
                    {
                        // odbieram wiadomość od klienta
                        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    }
                    catch (WebSocketException)
                    {
                        break;
                    }

                    if (receiveResult.MessageType == WebSocketMessageType.Close)
                    {
                        if (webSocket.State == WebSocketState.CloseReceived || webSocket.State == WebSocketState.Open)
                        {
                            await webSocket.CloseAsync(
                                WebSocketCloseStatus.NormalClosure, "Połączenie zakończone.", CancellationToken.None);
                        }
                        break;
                    }

                    if (receiveResult.MessageType != WebSocketMessageType.Text) continue;

                    // zamiana bytów na string w formacie json
                    string jsonString = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);

                    Envelope? envelope;
                    try
                    {
                        // rozpakowuję wiadomość 
                        envelope = JsonSerializer.Deserialize<Envelope>(jsonString, SocketMessageSender.JsonOptions);
                    }
                    catch (JsonException)
                    {
                        await _messageSender.SendAsync(webSocket, new Error
                        {
                            Code = ErrorCode.BadJson,
                            Message = "Niepoprawny format JSON."
                        });
                        continue;
                    }

                    if (envelope == null || string.IsNullOrWhiteSpace(envelope.Type))
                    {
                        await _messageSender.SendAsync(webSocket, new Error
                        {
                            Code = ErrorCode.UnknownMessage,
                            Message = "Brak typu wiadomości."
                        });
                        continue;
                    }

                    if (envelope.Type == nameof(JoinRoom))
                    {
                        var joined = await HandleJoinRoomAsync(webSocket, envelope.Payload);
                        if (joined.HasValue)
                        {
                            currentRoom = joined.Value.Room;
                            currentSeat = joined.Value.Seat;
                        }
                        continue;
                    }

                    if (envelope.Type == nameof(LeaveRoom))
                    {
                        if (currentRoom != null && currentSeat.HasValue)
                        {
                            await HandleLeaveRoomAsync(webSocket, currentRoom, currentSeat.Value);
                        }
                        break;
                    }

                    if (envelope.Type == nameof(Rejoin))
                    {
                        var rejoined = await HandleRejoinAsync(webSocket, envelope.Payload);
                        if (rejoined.HasValue)
                        {
                            currentRoom = rejoined.Value.Room;
                            currentSeat = rejoined.Value.Seat;
                        }
                        continue;
                    }

                    if (currentRoom == null || currentSeat == null || currentRoom.MatchId == null)
                    {
                        await _messageSender.SendAsync(webSocket, new Error
                        {
                            Code = ErrorCode.NotInRoom,
                            Message = "Najpierw dołącz do pokoju przez JoinRoom."
                        });
                        continue;
                    }

                    await HandleGameMessageAsync(webSocket, currentRoom, currentSeat.Value, envelope.Type, envelope.Payload);
                }
            }
            finally {
                if (currentRoom != null && currentSeat.HasValue)
                {
                    await HandlePlayerDisconnectedAsync(webSocket, currentRoom, currentSeat.Value);
                }
            }
        }

        private async Task<(Room Room, PlayerSeat Seat)?> HandleJoinRoomAsync(WebSocket webSocket, object? rawPayload)
        {
            if (rawPayload is not JsonElement payloadElement)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.BadJson,
                    Message = "Niepoprawny payload dla JoinRoom."
                });
                return null;
            }

            var joinData = payloadElement.Deserialize<JoinRoom>(SocketMessageSender.JsonOptions);
            if (joinData == null || string.IsNullOrWhiteSpace(joinData.RoomCode))
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.BadJson,
                    Message = "Brak kodu pokoju."
                });
                return null;
            }

            if (string.IsNullOrWhiteSpace(joinData.Nickname) || joinData.Nickname.Length > Protocol.MaxNicknameLength)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.InvalidNickname,
                    Message = "Niepoprawny nick gracza."
                });
                return null;
            }

            var targetRoom = _roomManager.GetRoom(joinData.RoomCode);
            if (targetRoom == null)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.RoomNotFound,
                    Message = "Brak pokoju o takim kodzie."
                });
                return null;
            }

            PlayerSeat assignedSeat;
            string generatedToken;

            await targetRoom.JoinLock.WaitAsync();
            try
            {
                if (targetRoom.IsRoomFull)
                {
                    await _messageSender.SendAsync(webSocket, new Error
                    {
                        Code = ErrorCode.RoomFull,
                        Message = "Room is full."
                    });
                    return null;
                }

                var player = await _playerRepository.CreatePlayerAsync(joinData.Nickname);
                assignedSeat = targetRoom.AddPlayer(player.Name, player.Id, out generatedToken);

                if (assignedSeat == PlayerSeat.P1)
                {
                    targetRoom.Player1Socket = webSocket;
                    targetRoom.Player1 = new Player(player.Id, player.Name);
                }
                else
                {
                    targetRoom.Player2Socket = webSocket;
                    targetRoom.Player2 = new Player(player.Id, player.Name);
                }
            }
            finally
            {
                targetRoom.JoinLock.Release();
            }

            await _messageSender.SendAsync(webSocket, new RoomJoined
            {
                RoomCode = targetRoom.RoomCode,
                Seat = assignedSeat,
                PlayerToken = generatedToken,
                OpponentNickname = assignedSeat == PlayerSeat.P2 ? targetRoom.Player1Nickname : null
            });

            if (targetRoom.IsRoomFull && targetRoom.Player1 != null && targetRoom.Player2 != null && targetRoom.MatchId == null)
            {
                await _cardService.PrepareDecksAsync(targetRoom.Player1, targetRoom.Player2);
                var match = await _gameService.StartMatchAsync(targetRoom.Player1, targetRoom.Player2);
                bool matchSaved = false;
                try
                {
                    await _matchRepository.CreateMatchAsync(
                        match.MatchId.ToString(),
                        targetRoom.Player1.Id,
                        targetRoom.Player2.Id);
                    matchSaved = true;
                }
                finally
                {
                    if (!matchSaved)
                    {
                        _matchManager.RemoveMatch(match.MatchId);
                    }
                }

                targetRoom.MatchId = match.MatchId;

                var matchStarted = new MatchStarted
                {
                    MatchId = match.MatchId.ToString(),
                    StartingSeat = PlayerSeat.P1
                };

                if (targetRoom.Player1Socket != null && targetRoom.Player1Socket.State == WebSocketState.Open)
                {
                    await _messageSender.SendAsync(targetRoom.Player1Socket, matchStarted);
                }

                if (targetRoom.Player2Socket != null && targetRoom.Player2Socket.State == WebSocketState.Open)
                {
                    await _messageSender.SendAsync(targetRoom.Player2Socket, matchStarted);
                }
                await SendGameStateAsync(targetRoom, match);
                await SendDecisionToDecidingPlayerAsync(targetRoom, match);
            }
            return (targetRoom, assignedSeat);
        }

        private async Task HandleGameMessageAsync(WebSocket webSocket, Room room, PlayerSeat seat, string messageType, object? rawPayload)
        {
            Player? actingPlayer = room.GetPlayer(seat);
            if (actingPlayer == null || room.MatchId == null || rawPayload is not JsonElement payloadElement) return;

            var currentMatch = _matchManager.GetMatch(room.MatchId.Value);
            if (currentMatch == null) return;

            GameCommand? command = null;
            switch (messageType)
            {
                case nameof(PlayCard):
                    PlayCard? play = payloadElement.Deserialize<PlayCard>(SocketMessageSender.JsonOptions);
                    if (play != null)
                    {
                        command = new PlayCardCommand(play.CardInstanceId);
                    }
                    break;

                case nameof(Attack):
                    Attack? attack = payloadElement.Deserialize<Attack>(SocketMessageSender.JsonOptions);
                    if (attack != null)
                    {
                        command = new AttackCommand(attack.CreatureInstanceId);
                    }
                    break;
                
                case nameof(SubmitDecision):
                    SubmitDecision? submitDecision = payloadElement.Deserialize<SubmitDecision>(SocketMessageSender.JsonOptions);
                    if (submitDecision != null && !string.IsNullOrWhiteSpace(submitDecision.OptionId))
                    {
                        command = CreateSubmitDecisionCommand(currentMatch, actingPlayer, submitDecision);
                    }
                    break;

                default:
                    command = null;
                    break;
            }

            if (command == null && messageType != nameof(PlayCard) && messageType != nameof(Attack) && messageType != nameof(SubmitDecision))
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.UnknownMessage,
                    Message = $"Nieznany typ wiadomości: {messageType}"
                });
                return;
            }

            if (command == null)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.BadJson,
                    Message = $"Niepoprawny payload dla {messageType}."
                });
                return;
            }

            await room.RoomLock.WaitAsync();
            try
            {
                Match? activeMatch = _matchManager.GetMatch(room.MatchId.Value);
                if (activeMatch == null)
                {
                    return;
                }

                if ((activeMatch.GameState.Phase == MindDuck.Rules.Models.GamePhase.AwaitingDecision || activeMatch.GameState.Phase == MindDuck.Rules.Models.GamePhase.AwaitingBlock) && command is not SubmitDecisionCommand)
                {
                    string decisionMessage;
                    switch (activeMatch.GameState.PendingDecision?.Type)
                    {
                        case DecisionType.Block:
                            decisionMessage = "blokowanie ataku";
                            break;

                        case DecisionType.MindDuck:
                            decisionMessage = "użycie Mindbuga";
                            break;

                        default:
                            decisionMessage = "decyzja w toku";
                            break;
                    }
                    
                    await _messageSender.SendAsync(webSocket, new ActionRejected
                    {
                        Code = ErrorCode.IllegalMove,
                        Message = $"Oczekiwanie na decyzję {decisionMessage}" 
                    });
                    return;
                }

                var result = _gameService.ExecuteCommand(room.MatchId.Value, actingPlayer, command);
                if (!result.IsSuccess)
                {
                    await _messageSender.SendAsync(webSocket, new ActionRejected
                    {
                        Code = ErrorCode.IllegalMove,
                        Message = result.ErrorMessage ?? "Niepoprawny ruch."
                    });
                    return;
                }

                JsonElement commandPayload = JsonSerializer.SerializeToElement(
                command,
                command.GetType(),
                SocketMessageSender.JsonOptions);
                string matchEvent = JsonSerializer.Serialize(new
                {
                    type = command.GetType().Name,
                    payload = commandPayload
                }, SocketMessageSender.JsonOptions);
                await _matchRepository.AppendEventsAsync(room.MatchId.Value.ToString(), actingPlayer.Id, new List<string> { matchEvent });

                Match? updatedMatch = _matchManager.GetMatch(room.MatchId.Value);
                if (updatedMatch != null)
                {
                    await SendGameStateAsync(room, updatedMatch);
                    await SendDecisionToDecidingPlayerAsync(room, updatedMatch);
                    await HandleMatchFinishedAsync(room, updatedMatch, room.MatchId.Value);
                }
            }
            finally
            {
                room.RoomLock.Release();
            }
        }

        private SubmitDecisionCommand? CreateSubmitDecisionCommand(Match match, Player actingPlayer, SubmitDecision submitDecision)
        {
            IReadOnlyList<GameCommand> legalActions = _gameEngine.GetLegalActions(match.GameState, actingPlayer);
            for (int i = 0; i < legalActions.Count; i++)
            {
                if (legalActions[i] is SubmitDecisionCommand)
                {
                    SubmitDecisionCommand legalDecision = (SubmitDecisionCommand)legalActions[i];
                    string legalOptionId = FormatOptionId(legalDecision);
                    if (legalDecision.DecisionId == submitDecision.DecisionId && legalOptionId == submitDecision.OptionId)
                    {
                        return new SubmitDecisionCommand(
                            submitDecision.DecisionId,
                            legalDecision.DecisionType,
                            legalDecision.Accepted,
                            legalDecision.DefenderCardId);
                    }
                }
            }

            return null;
        }

        private async Task SendDecisionToDecidingPlayerAsync(Room room, Match match)
        {
            GameState state = match.GameState;
            if ((state.Phase != MindDuck.Rules.Models.GamePhase.AwaitingDecision && state.Phase != MindDuck.Rules.Models.GamePhase.AwaitingBlock) || state.PendingDecision == null)
            {
                return;
            }

            PendingDecision pendingDecision = state.PendingDecision;
            Player decidingPlayer = pendingDecision.RespondingPlayer;

            WebSocket? targetSocket = null;

            if (room.Player1 != null && room.Player1.Id == decidingPlayer.Id)
            {
                targetSocket = room.Player1Socket;
            }
            else if (room.Player2 != null && room.Player2.Id == decidingPlayer.Id)
            {
                targetSocket = room.Player2Socket;
            }

            if (targetSocket == null || targetSocket.State != WebSocketState.Open)
            {
                return;
            }

            DecisionKind kind;
            switch (pendingDecision.Type)
            {
                case DecisionType.Block:
                    kind = DecisionKind.Block;
                    break;

                case DecisionType.MindDuck:
                default:
                    kind = DecisionKind.UseMindbug;
                    break;
            }

            List<DecisionOptionDto> options = new List<DecisionOptionDto>();
            IReadOnlyList<GameCommand> legalActions = _gameEngine.GetLegalActions(state, decidingPlayer);
            for (int i = 0; i < legalActions.Count; i++)
            {
                if (legalActions[i] is SubmitDecisionCommand legalDecision && legalDecision.DecisionId == pendingDecision.DecisionId)
                {
                    string optionId = FormatOptionId(legalDecision);
                    options.Add(new DecisionOptionDto
                    {
                        OptionId = optionId,
                        TargetInstanceId = legalDecision.DefenderCardId,
                        Label = optionId
                    });
                }
            }

            DecisionRequired message = new DecisionRequired
            {
                DecisionId = pendingDecision.DecisionId,
                Kind = kind,
                SubjectCardInstanceId = pendingDecision.Card.InstanceId,
                Prompt = string.Empty,
                Options = options
            };

            await _messageSender.SendAsync(targetSocket, message);
        }

        private static string FormatOptionId(SubmitDecisionCommand command)
        {
            if (!command.Accepted)
            {
                return "decline";
            }

            if (command.DefenderCardId.HasValue)
            {
                return $"block:{command.DefenderCardId.Value}";
            }

            return "accept";
        }

        private async Task SendGameStateAsync(Room room, Match match)
        {
            int sequence = room.NextSequence();
            GameState state = match.GameState;

            if (room.Player1 != null && room.Player1Socket != null && room.Player1Socket.State == WebSocketState.Open)
            {
                await _messageSender.SendAsync(room.Player1Socket, new StateUpdate
                {
                    Sequence = sequence,
                    State = _viewBuilder.Build(match.MatchId, state, room.Player1, PlayerSeat.P1)
                });
            }

            if (room.Player2 != null && room.Player2Socket != null && room.Player2Socket.State == WebSocketState.Open)
            {
                await _messageSender.SendAsync(room.Player2Socket, new StateUpdate
                {
                    Sequence = sequence,
                    State = _viewBuilder.Build(match.MatchId, state, room.Player2, PlayerSeat.P2)
                });
            }
        }

        private async Task HandleMatchFinishedAsync(Room room, Match match, Guid matchId)
        {
            GameState state = match.GameState;
            if (state.Phase != MindDuck.Rules.Models.GamePhase.Finished)
            {
                return;
            }

            string matchIdText = matchId.ToString();

            PlayerSeat? winnerSeat = null;
            string winnerForDb = "DRAW";

            if (state.WinnerPlayerId.HasValue)
            {
                if (room.Player1 != null && room.Player1.Id == state.WinnerPlayerId.Value)
                {
                    winnerSeat = PlayerSeat.P1;
                    winnerForDb = PlayerSeat.P1.ToString();
                }
                else if (room.Player2 != null && room.Player2.Id == state.WinnerPlayerId.Value)
                {
                    winnerSeat = PlayerSeat.P2;
                    winnerForDb = PlayerSeat.P2.ToString();
                }
            }

            MatchEndReason reason = GetMatchEndReason(room, state);
            DateTimeOffset finishedAt = DateTimeOffset.UtcNow;

            await _matchRepository.FinishMatchAsync(matchIdText, winnerForDb, reason.ToString(), finishedAt);

            if (room.Player1 != null)
            {
                await _playerRepository.UpdateStatsAsync(room.Player1.Id, win: winnerSeat == PlayerSeat.P1);
            }

            if (room.Player2 != null)
            {
                await _playerRepository.UpdateStatsAsync(room.Player2.Id, win: winnerSeat == PlayerSeat.P2);
            }

            if (!MatchEndNotifications.RegisterFinishedMatch(matchIdText))
            {
                return;
            }

            MatchEnded matchEnded = new MatchEnded
            {
                Winner = winnerSeat,
                Reason = reason
            };

            await SendMatchEndedAsync(room, matchEnded);
        }

        private MatchEndReason GetMatchEndReason(Room room, GameState state)
        {
            bool player1ZeroLife = room.Player1 != null && room.Player1.Life <= 0;
            bool player2ZeroLife = room.Player2 != null && room.Player2.Life <= 0;

            if (player1ZeroLife || player2ZeroLife)
            {
                return MatchEndReason.LifeZero;
            }

            if (state.ActivePlayerId.HasValue)
            {
                Player? activePlayer = null;
                foreach (Player player in state.Players)
                {
                    if (player.Id == state.ActivePlayerId.Value)
                    {
                        activePlayer = player;
                        break;
                    }
                }

                if (activePlayer != null)
                {
                    IReadOnlyList<GameCommand> legalActions = _gameEngine.GetLegalActions(state, activePlayer);
                    if (legalActions.Count == 0)
                    {
                        return MatchEndReason.CannotAct;
                    }
                }
            }
            return MatchEndReason.CannotAct;
        }

        private async Task HandleLeaveRoomAsync(WebSocket webSocket, Room room, PlayerSeat leavingSeat)
        {
            if (room.MatchId == null)
            {
                return;
            }

            Guid matchId = room.MatchId.Value;
            string matchIdText = matchId.ToString();
            PlayerSeat opponentSeat = room.GetOpponentSeat(leavingSeat);
            string databaseWinner = opponentSeat.ToString();

            await room.RoomLock.WaitAsync();
            try
            {
                room.ClearPlayerSocket(leavingSeat);
                _disconnectService.CancelDisconnectTimer($"{matchIdText}:{PlayerSeat.P1}");
                _disconnectService.CancelDisconnectTimer($"{matchIdText}:{PlayerSeat.P2}");

                if (!MatchEndNotifications.RegisterFinishedMatch(matchIdText))
                {
                    return;
                }

                await _matchRepository.FinishMatchAsync(matchIdText, databaseWinner, MatchEndReason.OpponentLeft.ToString(), DateTimeOffset.UtcNow);

                MatchEnded matchEnded = new MatchEnded
                {
                    Winner = opponentSeat,
                    Reason = MatchEndReason.OpponentLeft
                };

                await SendMatchEndedAsync(room, matchEnded);
            }
            finally
            {
                room.RoomLock.Release();
            }

            if (webSocket.State == WebSocketState.Open || webSocket.State == WebSocketState.CloseReceived)
            {
                await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Opuszczono pokój.", CancellationToken.None);
            }
        }

        private async Task HandlePlayerDisconnectedAsync(WebSocket webSocket, Room room, PlayerSeat disconnectedSeat)
        {
            if (room.MatchId == null)
            {
                return;
            }

            Guid matchId = room.MatchId.Value;
            string matchIdText = matchId.ToString();
            PlayerSeat opponentSeat = room.GetOpponentSeat(disconnectedSeat);
            string databaseWinner = opponentSeat.ToString();

            WebSocket? opponentSocket = null;
            bool startReconnectTimer = false;

            await room.RoomLock.WaitAsync();
            try
            {
                WebSocket? currentSocket = room.GetSocket(disconnectedSeat);
                if (currentSocket == webSocket)
                {
                    room.ClearPlayerSocket(disconnectedSeat);
                }

                Match? match = _matchManager.GetMatch(matchId);
                if (match == null || match.GameState.Phase == MindDuck.Rules.Models.GamePhase.Finished)
                {
                    return;
                }

                opponentSocket = room.GetOpponentSocket(disconnectedSeat);
                startReconnectTimer = true;
            }
            finally
            {
                room.RoomLock.Release();
            }

            if (opponentSocket != null && opponentSocket.State == WebSocketState.Open)
            {
                OpponentDisconnected disconnectedMessage = new OpponentDisconnected
                {
                    SecondsToReconnect = Protocol.ReconnectSeconds
                };
                await _messageSender.SendAsync(opponentSocket, disconnectedMessage);
            }

            if (startReconnectTimer)
            {
                string disconnectKey = $"{matchIdText}:{disconnectedSeat}";
                TimeSpan timeout = TimeSpan.FromSeconds(Protocol.ReconnectSeconds);

                _disconnectService.StartDisconnectTimer(disconnectKey, timeout, async () =>
                {
                    await FinishMatchAfterDisconnectTimeoutAsync(room, matchId, opponentSeat, databaseWinner);
                });
            }
        }

        private async Task FinishMatchAfterDisconnectTimeoutAsync(Room room, Guid matchId, PlayerSeat winnerSeat, string databaseWinner)
        {
            string matchIdText = matchId.ToString();

            await room.RoomLock.WaitAsync();
            try
            {
                Match? match = _matchManager.GetMatch(matchId);
                if (match == null || match.GameState.Phase == MindDuck.Rules.Models.GamePhase.Finished)
                {
                    return;
                }

                if (!MatchEndNotifications.RegisterFinishedMatch(matchIdText))
                {
                    return;
                }
                
                try
                {
                    await _matchRepository.FinishMatchAsync(matchIdText, databaseWinner, MatchEndReason.OpponentDisconnected.ToString(), DateTimeOffset.UtcNow);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Błąd FinishMatchAsync po rozłączeniu ({matchIdText}): {ex}");
                }

                MatchEnded matchEnded = new MatchEnded
                {
                    Winner = winnerSeat,
                    Reason = MatchEndReason.OpponentDisconnected
                };

                try
                {
                    await SendMatchEndedAsync(room, matchEnded);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Błąd SendMatchEndedAsync po rozłączeniu ({matchIdText}): {ex}");
                }
            }
            finally
            {
                room.RoomLock.Release();   
            }
        }

        private async Task SendMatchEndedAsync(Room room, MatchEnded matchEnded)
        {
            if (room.Player1Socket != null && room.Player1Socket.State == WebSocketState.Open)
            {
                await _messageSender.SendAsync(room.Player1Socket, matchEnded);
            }

            if (room.Player2Socket != null && room.Player2Socket.State == WebSocketState.Open)
            {
                await _messageSender.SendAsync(room.Player2Socket, matchEnded);
            }
        }

        private async Task<(Room Room, PlayerSeat Seat)?> HandleRejoinAsync(WebSocket webSocket, object? rawPayload)
        {
            if (rawPayload is not JsonElement payloadElement)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.BadJson,
                    Message = "Niepoprawny payload dla Rejoin."
                });
                return null;
            }

            var rejoinData = payloadElement.Deserialize<Rejoin>(SocketMessageSender.JsonOptions);
            if (rejoinData == null || string.IsNullOrWhiteSpace(rejoinData.RoomCode) || string.IsNullOrWhiteSpace(rejoinData.PlayerToken))
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.InvalidToken,
                    Message = "Brak kodu pokoju lub tokenu gracza."
                });
                return null;
            }

            var targetRoom = _roomManager.GetRoom(rejoinData.RoomCode);
            if (targetRoom == null || targetRoom.MatchId == null)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.InvalidToken,
                    Message = "Niepoprawny kod pokoju lub token gracza."
                });
                return null;
            }

            PlayerSeat? matchedSeat = null;
            if (targetRoom.Player1Token == rejoinData.PlayerToken)
            {
                matchedSeat = PlayerSeat.P1;
            }
            else if (targetRoom.Player2Token == rejoinData.PlayerToken)
            {
                matchedSeat = PlayerSeat.P2;
            }

            if (!matchedSeat.HasValue)
            {
                await _messageSender.SendAsync(webSocket, new Error
                {
                    Code = ErrorCode.InvalidToken,
                    Message = "Niepoprawny token gracza."
                });
                return null;
            }

            PlayerSeat seat = matchedSeat.Value;
            Guid matchId = targetRoom.MatchId.Value;
            string matchIdText = matchId.ToString();

            Match? match = null;
            WebSocket? opponentSocket = null;

            await targetRoom.RoomLock.WaitAsync();
            try
            {
                match = _matchManager.GetMatch(matchId);
                if (match == null || match.GameState.Phase == MindDuck.Rules.Models.GamePhase.Finished || !MatchEndNotifications.IsMatchActive(matchIdText))
                {
                    await _messageSender.SendAsync(webSocket, new Error
                    {
                        Code = ErrorCode.InvalidToken,
                        Message = "Mecz już się zakończył lub token wygasł."
                    });
                    return null;
                }

                targetRoom.SetPlayerSocket(seat, webSocket);
                _disconnectService.CancelDisconnectTimer($"{matchIdText}:{seat}");
                opponentSocket = targetRoom.GetOpponentSocket(seat);

                Player? rejoiningPlayer = targetRoom.GetPlayer(seat);
                if (rejoiningPlayer != null)
                {
                    await _messageSender.SendAsync(webSocket, new StateUpdate
                    {
                        Sequence = targetRoom.NextSequence(),
                        State = _viewBuilder.Build(match.MatchId, match.GameState, rejoiningPlayer, seat)
                    });
                }

                await SendDecisionToDecidingPlayerAsync(targetRoom, match);

                if (opponentSocket != null && opponentSocket.State == WebSocketState.Open)
                {
                    await _messageSender.SendAsync(opponentSocket, new OpponentReconnected());
                }
            }
            finally
            {
                targetRoom.RoomLock.Release();
            }

            return (targetRoom, seat);
        }
    }
}