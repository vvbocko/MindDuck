using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;


using MindDuck.Client.Core;
using MindDuck.Client.Networking;
using MindDuck.Contracts;

public class LobbyHandlers : MonoBehaviour
{    
    public Button test;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GameMessenger.Instance.connection.MatchStarted += OnMatchStarted;
        test.onClick.AddListener(Test);
    }

    void OnDestroy()
    {
        GameMessenger.Instance.connection.MatchStarted -= OnMatchStarted;
        test.onClick.RemoveListener(Test);

    }

    void OnMatchStarted(MatchStarted _)
    {
        SceneManager.LoadSceneAsync("Match");
    }

    void Test() {
        GameMessenger.Instance.connection.JoinRoom(GameMessenger.Instance.debugtestwillbedeleted, "O_o");
    }
}
