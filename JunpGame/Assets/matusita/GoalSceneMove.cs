using UnityEngine;
using UnityEngine.SceneManagement;

public class GoalSceneMove : MonoBehaviour
{
    // 移動先のシーン名
    [SerializeField] private string nextSceneName = "goal";

    // Playerがゴールに触れたとき
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Playerタグが付いているか確認
        if (other.CompareTag("Player"))
        {
            // 指定したシーンに移動
            SceneManager.LoadScene(nextSceneName);
        }
    }
}