using UnityEngine;

public class MazeExit : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        MinigameLink minigameLink = FindAnyObjectByType<MinigameLink>();
        if (minigameLink != null) minigameLink.WinExploration();
    }
}
